using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class VoiceSessionChecks
{
    private sealed class FakeVoice : IVoiceService
    {
        public Task Initialization = Task.CompletedTask;
        public Task Connection = Task.CompletedTask;
        public int Attempts, Failures, Leaves, AudioChanges;
        public string Active;
        public bool MicMuted, SpeakersMuted;
        public bool Stuck;

        public Task InitializeAsync() => Initialization;
        public bool Contains(string channel) => Active == channel;

        public async Task JoinAsync(string channel)
        {
            Attempts++;
            await Connection;
            if (Attempts <= Failures) throw new InvalidOperationException("Offline");
            Active = channel;
        }

        public Task LeaveAsync(string channel)
        {
            Leaves++;
            if (!Stuck) Active = null;
            return Task.CompletedTask;
        }

        public void SetAudio(bool mic, bool speakers)
        {
            AudioChanges++;
            MicMuted = mic;
            SpeakersMuted = speakers;
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    [MenuItem("SenseAndServe/Verify Voice Session")]
    public static async void Run()
    {
        var init = new TaskCompletionSource<bool>();
        var fake = new FakeVoice { Initialization = init.Task };
        int warnings = 0;
        var voice = new VoiceSession(fake, _ => warnings++);
        var startup = voice.InitializeAsync();
        var join = voice.JoinAsync("test");
        var leave = voice.LeaveAsync();
        init.SetResult(true);
        await Task.WhenAll(startup, join, leave);
        Check(voice.Initialized && !voice.Joined && fake.Attempts == 0, "Joined after leaving during startup");

        var connection = new TaskCompletionSource<bool>();
        fake.Connection = connection.Task;
        join = voice.JoinAsync("test");
        voice.SetAudio(true, false);
        Check(!voice.Joined && fake.AudioChanges == 0, "Used voice before join completed");
        leave = voice.LeaveAsync();
        connection.SetResult(true);
        await Task.WhenAll(join, leave);
        Check(!voice.Joined && fake.Leaves == 1 && fake.Active == null, "Late join survived leave");

        fake.Failures = fake.Attempts + 1;
        voice.SetAudio(false, true);
        await Task.WhenAll(voice.JoinAsync("test"), voice.JoinAsync("test"));
        Check(voice.Joined && fake.Attempts == 3 && warnings == 0, "Retry or duplicate join failed");
        Check(!fake.MicMuted && fake.SpeakersMuted, "Lost pending role settings");
        fake.Active = "other";
        Check(!voice.Joined, "Accepted membership in a different channel");
        fake.Failures = int.MaxValue;
        await voice.JoinAsync("test");
        Check(voice.State == VoiceState.Failed && fake.Attempts == 5 && warnings == 1, "Unbounded retry");

        fake.Initialization = Task.FromException(new InvalidOperationException("Unavailable"));
        voice = new VoiceSession(fake, _ => warnings++);
        await voice.JoinAsync("test");
        Check(!voice.Initialized && !voice.Joined && warnings == 2, "Initialization failure ignored");
        var rooms = new FakeVoice();
        var travel = new VoiceSession(rooms, _ => warnings++);
        await travel.JoinAsync("first");
        rooms.Stuck = true;
        await travel.LeaveAsync();
        await travel.JoinAsync("second");
        Check(!travel.Joined && rooms.Active == "first" && rooms.Attempts == 1 &&
            rooms.MicMuted && rooms.SpeakersMuted, "Reopened stale voice membership");
        rooms.Stuck = false;
        await travel.JoinAsync("second");
        Check(travel.Joined && rooms.Active == "second", "Could not recover after a failed leave");
        Debug.Log("[PASS] Vivox session checks completed");
    }
}
