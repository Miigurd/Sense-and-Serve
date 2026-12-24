using System;
using System.Text.RegularExpressions;
using System.Threading;
using Fusion;
using Fusion.Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkManagerUI : MonoBehaviour
{
    [SerializeField] private GameObject connectionPanel;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    private TMP_InputField invite;
    private TextMeshProUGUI status;
    private CancellationTokenSource attempt;
    private bool cancelled;
    private const string Prompt = "Host a private kitchen or enter an invite to join.";

    public static bool TryParseInvite(string input, out string region, out string room)
    {
        var parts = (input ?? "").Trim().ToUpperInvariant().Split('-');
        region = room = null;
        if (parts.Length != 2 || !Regex.IsMatch(parts[0], "^[A-Z0-9]{2,12}$") ||
            !Regex.IsMatch(parts[1], "^[A-F0-9]{12}$")) return false;
        region = parts[0].ToLowerInvariant();
        room = parts[1];
        return true;
    }

    private void Awake()
    {
        var board = hostButton.transform.parent;
        var font = hostButton.GetComponentInChildren<TextMeshProUGUI>(true).font;
        TextMeshProUGUI Label(string label, Transform parent, float y, float width)
        {
            var text = new GameObject(label, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(width, 58);
            text.rectTransform.anchoredPosition = new Vector2(0, y);
            text.font = font;
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.25f, 0.13f, 0.07f);
            text.raycastTarget = false;
            return text;
        }

        var box = new GameObject("InviteCode", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(board, false);
        var rect = (RectTransform)box.transform;
        rect.sizeDelta = new Vector2(470, 56);
        rect.anchoredPosition = new Vector2(0, 54);
        var image = box.GetComponent<Image>();
        image.color = new Color(1f, 0.97f, 0.88f);
        var value = Label("Code", rect, 0, 440);
        var hint = Label("Hint", rect, 0, 440);
        hint.text = "Paste invite code";
        hint.color = new Color(0.5f, 0.39f, 0.30f);
        invite = box.AddComponent<TMP_InputField>();
        invite.targetGraphic = image;
        invite.textViewport = rect;
        invite.textComponent = value;
        invite.placeholder = hint;
        invite.characterLimit = 32;
        invite.lineType = TMP_InputField.LineType.SingleLine;
        invite.onSubmit.AddListener(_ => Connect(false));
        status = Label("ConnectionStatus", board, -118, 540);
        status.text = Prompt;
        hostButton.onClick.AddListener(() => Connect(true));
        clientButton.onClick.AddListener(() => Connect(false));
        board.Find("CloseButton").GetComponent<Button>().onClick.AddListener(Cancel);
    }

    private void Cancel()
    {
        if (attempt == null) return;
        cancelled = true;
        // Interrupting Photon's WebSocket handshake can leave its receive task
        // running on a disposed socket. Drain startup, then shut down the runner.
        // The 35-second token still bounds an unresponsive connection.
        status.text = "Cancelling...";
    }

    private void SetBusy(bool busy, string message)
    {
        hostButton.interactable = clientButton.interactable = invite.interactable = !busy;
        status.text = message;
    }

    private async void Connect(bool host)
    {
        if (attempt != null || AutoKicker.Active) return;
        string region = null;
        string room = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
        if (!host && !TryParseInvite(invite.text, out region, out room))
        {
            status.text = "Invalid invite. Paste the entire code from your host.";
            return;
        }
        cancelled = false;
        SetBusy(true, host ? "Creating kitchen... Close to cancel." : "Joining kitchen... Close to cancel.");
        attempt = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        var go = new GameObject("Kitchen session");
        DontDestroyOnLoad(go);
        var runner = go.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        var session = go.AddComponent<AutoKicker>();
        runner.AddCallbacks(session);
        string failure = "Connection failed. Check your network and retry.";
        bool connected = false;
        try
        {
            var app = PhotonAppSettings.Global.AppSettings.GetCopy();
            app.FixedRegion = region ?? "";
            var args = new StartGameArgs
            {
                CustomPhotonAppSettings = app,
                GameMode = host ? GameMode.Host : GameMode.Client,
                SessionName = room,
                PlayerCount = RoleManager.Crew.Capacity,
                IsVisible = false,
                EnableClientSessionCreation = false,
                StartGameCancellationToken = attempt.Token,
                SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
            };
            if (host) args.Scene = SceneRef.FromIndex(1);
            var result = await runner.StartGame(args);
            if (!result.Ok)
            {
                failure = FailureMessage(result.ShutdownReason);
                return;
            }
            if (cancelled || attempt.IsCancellationRequested || !runner || !runner.IsRunning) return;
            var selected = runner.SessionInfo.Region;
            if (string.IsNullOrEmpty(selected)) return;
            session.Connected(runner, selected.ToUpperInvariant() + "-" + room);
            connected = true;
            if (MainMenuBGM.Instance) MainMenuBGM.Instance.StopMusic();
            var menu = SceneManager.GetSceneByBuildIndex(0);
            if (menu.isLoaded && SceneManager.sceneCount > 1) await SceneManager.UnloadSceneAsync(menu);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Session startup failed: " + error.GetType().Name);
        }
        finally
        {
            bool timedOut = attempt.IsCancellationRequested;
            if (!connected)
            {
                if (runner && runner.IsRunning) await runner.Shutdown();
                if (go) Destroy(go);
                if (this && status)
                    SetBusy(false, cancelled ? Prompt : timedOut ? "Connection timed out. Please retry." : failure);
                else SceneManager.LoadScene(0);
            }
            attempt.Dispose();
            attempt = null;
        }
    }

    public static string FailureMessage(ShutdownReason reason) => reason switch
    {
        ShutdownReason.GameIsFull => "Kitchen full. All three places are taken.",
        ShutdownReason.GameClosed => "Shift in progress. Join when the crew returns to the lobby.",
        ShutdownReason.GameNotFound => "Kitchen not found. Check the invite or ask for a new one.",
        ShutdownReason.InvalidRegion => "Invalid region. Check the invite code.",
        _ => "Could not connect. Check your network and retry."
    };
}
