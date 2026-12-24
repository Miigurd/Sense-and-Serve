using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using UnityEngine.SceneManagement;

public class VivoxManager : MonoBehaviour, IVoiceService
{
    public static VivoxManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoCreate()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("VivoxManager");
            Instance = go.AddComponent<VivoxManager>();
            DontDestroyOnLoad(go);
        }
    }
    
    private VoiceSession session;
    public bool IsInitialized => session?.Initialized == true;
    public bool IsJoined => session?.Joined == true;
    public bool IsMuted => session?.MicMuted == true;
    public bool SpeakersMuted => session?.SpeakersMuted == true;
    public bool IsMicActive => IsJoined && !IsMuted;
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.buildIndex == 0)
        {
            LeavePositionalChannel();
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            session = new VoiceSession(this, message => Debug.LogWarning(message));
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    private void Start()
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (ServiceBaseline.Automated) return;
#endif
        if (!Application.isBatchMode) _ = session.InitializeAsync();
    }

    public void JoinPositionalChannel(string channelName)
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (ServiceBaseline.Automated) return;
#endif
        _ = session.JoinAsync(channelName);
    }
    public void LeavePositionalChannel() => _ = session.LeaveAsync();
    public void MuteMicrophone(bool mute) => session.SetAudio(mute, session.SpeakersMuted);
    public void MuteSpeakers(bool mute) => session.SetAudio(session.MicMuted, mute);

    private float nextPositionUpdate;

    public void Update3DPosition(Vector3 position, Vector3 forward, Vector3 up)
    {
        // ActiveChannels creates a snapshot, so limit membership checks on this hot path.
        if (Time.unscaledTime < nextPositionUpdate || session.State != VoiceState.Joined) return;
        nextPositionUpdate = Time.unscaledTime + 0.1f;
        if (IsJoined)
            VivoxService.Instance.Set3DPosition(position, position, forward, up, session.Channel);
    }

    async Task IVoiceService.InitializeAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            var options = new InitializationOptions();
            options.SetProfile(Guid.NewGuid().ToString().Substring(0, 8));
            await UnityServices.InitializeAsync(options);
        }
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        await VivoxService.Instance.InitializeAsync();
    }

    bool IVoiceService.Contains(string channel) =>
        VivoxService.Instance.IsLoggedIn && VivoxService.Instance.ActiveChannels.ContainsKey(channel);

    Task IVoiceService.JoinAsync(string channel)
    {
        var properties = new Channel3DProperties(32, 5, 1f, AudioFadeModel.InverseByDistance);
        return VivoxService.Instance.JoinPositionalChannelAsync(channel, ChatCapability.AudioOnly, properties);
    }

    Task IVoiceService.LeaveAsync(string channel) => VivoxService.Instance.LeaveChannelAsync(channel);

    void IVoiceService.SetAudio(bool micMuted, bool speakersMuted)
    {
        if (micMuted) VivoxService.Instance.MuteInputDevice();
        else VivoxService.Instance.UnmuteInputDevice();
        if (speakersMuted) VivoxService.Instance.MuteOutputDevice();
        else VivoxService.Instance.UnmuteOutputDevice();
    }
}
