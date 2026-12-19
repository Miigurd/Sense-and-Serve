using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using UnityEngine.SceneManagement;

public class VivoxManager : MonoBehaviour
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
    
    [Header("Voice Settings")]
    public string channelName = "KitchenChannel";
    public bool IsMicActive => isJoined && !isMuted;

    public bool IsInitialized => isInitialized; private bool isInitialized = false;
    public bool IsJoined => isJoined; private bool isJoined = false;
    public bool IsMuted => isMuted; private bool isMuted = false;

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
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    private async void Start()
    {
        await InitializeVivoxAsync();
    }

    private async Task InitializeVivoxAsync()
    {
        try
        {
            var options = new InitializationOptions();
            options.SetProfile(Guid.NewGuid().ToString().Substring(0, 8));
            await UnityServices.InitializeAsync(options);
            
            // Log in anonymously
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            // Initialize Vivox using the modern VivoxService API
            await VivoxService.Instance.InitializeAsync();
            

            isInitialized = true;
            Debug.Log("Vivox initialized and logged in as: " + AuthenticationService.Instance.PlayerId);
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to initialize Vivox: " + e.Message);
        }
    }

    

    public async void JoinPositionalChannel()
    {
        // Wait for Vivox to initialize completely before joining
        while (!isInitialized)
        {
            await Task.Delay(100);
        }
        
        if (isJoined) return;
        isJoined = true;

        try
        {
            // Join a 3D Positional Channel
            // In the modern Vivox package, we use Channel3DProperties to define how far voices carry!
            // 32 units max distance, 5 units conversational distance
            var channelProperties = new Channel3DProperties(32, 5, 1.0f, AudioFadeModel.InverseByDistance);
            
            // Connect to the specific 3D channel
            await VivoxService.Instance.JoinPositionalChannelAsync(channelName, ChatCapability.AudioOnly, channelProperties);
            
            Debug.Log($"Successfully joined 3D Proximity Channel: {channelName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to join channel {channelName}: {e.Message}");
        }
    }

    public async void LeavePositionalChannel()
    {
        if (!isInitialized || !isJoined) return;
        try
        {
            await VivoxService.Instance.LeaveChannelAsync(channelName);
            isJoined = false;
            Debug.Log($"Left channel {channelName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to leave channel {channelName}: {e.Message}");
        }
    }

    // Call this from NetworkPlayerController's Update loop
    public void Update3DPosition(Vector3 position, Vector3 forward, Vector3 up)
    {
        if (isInitialized)
        {
            // Updates Vivox's internal 3D listener to match the player's physical location
            // Signature: speakerPosition, listenerPosition, listenerForward, listenerUp, channelName
            VivoxService.Instance.Set3DPosition(position, position, forward, up, channelName);
        }
    }

    // Role Mechanic: MUTE Player
    public void MuteMicrophone(bool mute)
    {
        isMuted = mute;
        if (isInitialized)
        {
            if (mute) VivoxService.Instance.MuteInputDevice(); 
            else VivoxService.Instance.UnmuteInputDevice();
            Debug.Log($"Vivox Microphone Muted: {mute}");
        }
    }

    // Role Mechanic: DEAF Player
    public void MuteSpeakers(bool mute)
    {
        if (isInitialized)
        {
            if (mute) VivoxService.Instance.MuteOutputDevice();
            else VivoxService.Instance.UnmuteOutputDevice();
            Debug.Log($"Vivox Speakers Muted: {mute}");
        }
    }
}










