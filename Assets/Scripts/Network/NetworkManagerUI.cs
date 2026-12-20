using Fusion;
using Fusion.Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class NetworkManagerUI : MonoBehaviour
{
    [Header("Connection UI")]
    [SerializeField] private GameObject connectionPanel;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;

    private NetworkRunner runner;

    private void Awake()
    {
        if (hostButton != null)
        {
            hostButton.onClick.AddListener(() => StartGame(GameMode.Host));
        }
        
        if (clientButton != null)
        {
            clientButton.onClick.AddListener(() => StartGame(GameMode.Client));
        }
    }

    private async void StartGame(GameMode mode)
    {
        if (connectionPanel != null)
        {
            connectionPanel.SetActive(false);
        }

        // Stop MainMenu BGM immediately when connecting
        if (MainMenuBGM.Instance != null)
        {
            MainMenuBGM.Instance.StopMusic();
        }

        var mmCanvas = GameObject.Find("MainMenuCanvas_Gen");
        if (mmCanvas != null)
        {
            mmCanvas.SetActive(false);
        }
        
        runner = gameObject.GetComponent<NetworkRunner>();
        if (runner == null)
            runner = gameObject.AddComponent<NetworkRunner>();
            
        runner.ProvideInput = true; var kicker = gameObject.AddComponent<AutoKicker>(); runner.AddCallbacks(kicker);

        // Clear UI references before enabling DontDestroyOnLoad to avoid cross-scene reference warnings
        connectionPanel = null;
        hostButton = null;
        clientButton = null;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        // Build index 1 is Lobby scene
        var sceneRef = SceneRef.FromIndex(1);

        var appSettings = PhotonAppSettings.Global.AppSettings.GetCopy();
        appSettings.FixedRegion = "us";

        var result = await runner.StartGame(new StartGameArgs()
        {
            CustomPhotonAppSettings = appSettings,
            GameMode = mode == GameMode.Host ? GameMode.AutoHostOrClient : mode,
            SessionName = "RestaurantRoom",
            Scene = sceneRef,
            SceneManager = gameObject.GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>()
        });

        if (result.Ok)
        {
            Debug.Log("Connected to Fusion! Loaded Lobby scene.");

            // Unload MainMenu scene cleanly
            var mainMenuScene = SceneManager.GetSceneByName("MainMenu");
            if (mainMenuScene.IsValid() && mainMenuScene.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(mainMenuScene);
                if (unload != null)
                {
                    await unload;
                }
            }
            
            // Join voice chat immediately upon connecting to the lobby!
            if (VivoxManager.Instance != null)
            {
                VivoxManager.Instance.JoinPositionalChannel();
            }
        }
        else
        {
            Debug.LogError($"Failed to start: {result.ShutdownReason}");
        }
    }
}






