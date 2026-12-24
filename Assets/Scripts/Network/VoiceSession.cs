using System;
using System.Threading;
using System.Threading.Tasks;

public interface IVoiceService
{
    Task InitializeAsync();
    Task JoinAsync(string channel);
    Task LeaveAsync(string channel);
    bool Contains(string channel);
    void SetAudio(bool micMuted, bool speakersMuted);
}

public enum VoiceState { Idle, Initializing, Ready, Joining, Joined, Leaving, Failed }

public sealed class VoiceSession
{
    private readonly IVoiceService service;
    private readonly Action<string> warn;
    private readonly SemaphoreSlim operations = new SemaphoreSlim(1, 1);
    private int generation;

    public VoiceState State { get; private set; }
    public string Channel { get; private set; }
    public bool Initialized { get; private set; }
    public bool Joined => State == VoiceState.Joined && service.Contains(Channel);
    public bool MicMuted { get; private set; }
    public bool SpeakersMuted { get; private set; }

    public VoiceSession(IVoiceService service, Action<string> warn)
    {
        this.service = service;
        this.warn = warn;
    }

    public void SetAudio(bool micMuted, bool speakersMuted)
    {
        MicMuted = micMuted;
        SpeakersMuted = speakersMuted;
        if (Joined) service.SetAudio(micMuted, speakersMuted);
    }

    public Task InitializeAsync() => ConnectAsync(null, generation);
    public Task JoinAsync(string channel) => ConnectAsync(channel, generation);

    private async Task ConnectAsync(string channel, int request)
    {
        await operations.WaitAsync();
        try
        {
            if (request != generation) return;
            if (!Initialized)
            {
                State = VoiceState.Initializing;
                await service.InitializeAsync();
                Initialized = true;
                State = VoiceState.Ready;
            }
            if (channel == null || request != generation || (Joined && channel == Channel)) return;

            // A failed leave must never let unmuting a new room reopen the old one.
            if (Channel != null && Channel != channel)
            {
                State = VoiceState.Leaving;
                await DisconnectAsync();
                if (request != generation) return;
            }

            Channel = channel;
            State = VoiceState.Joining;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    if (!service.Contains(channel)) await service.JoinAsync(channel);
                    if (request != generation) return;
                    if (!service.Contains(channel))
                        throw new InvalidOperationException("Channel membership was not confirmed.");
                    break;
                }
                catch (Exception) when (attempt == 0)
                {
                    if (request != generation) return;
                    await Task.Delay(500);
                    if (request != generation) return;
                }
            }
            service.SetAudio(MicMuted, SpeakersMuted);
            State = VoiceState.Joined;
        }
        catch (Exception error)
        {
            if (request == generation) Fail(error);
        }
        finally { operations.Release(); }
    }

    public async Task LeaveAsync()
    {
        // Vivox cannot cancel a pending join. Invalidate it immediately, then
        // remove any late membership before another session can start.
        generation++;
        State = VoiceState.Leaving;
        await operations.WaitAsync();
        try
        {
            await DisconnectAsync();
            State = Initialized ? VoiceState.Ready : VoiceState.Idle;
        }
        catch (Exception error) { Fail(error); }
        finally { operations.Release(); }
    }

    private async Task DisconnectAsync()
    {
        if (Channel != null && service.Contains(Channel))
        {
            service.SetAudio(true, true);
            await service.LeaveAsync(Channel);
            if (service.Contains(Channel))
                throw new InvalidOperationException("Previous voice channel still connected.");
        }
        Channel = null;
    }

    private void Fail(Exception error)
    {
        warn($"Vivox failed while {State}: {error.Message}");
        State = VoiceState.Failed;
    }
}
