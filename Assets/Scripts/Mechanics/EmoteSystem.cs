using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class EmoteSystem : NetworkBehaviour
{
    private NetworkPlayerController playerController;
    private void Awake()
    {
        playerController = GetComponent<NetworkPlayerController>();
    }

    private bool choosing;

    private void Update()
    {
        if (!HasInputAuthority) return;
        var mouse = Mouse.current;
        if (!GameManager.ActionsAllowed || PauseMenuUI.IsPaused || ManagerMonitorUI.BlocksWorld ||
            !playerController || playerController.Role != PlayerRole.Mute || mouse == null || !Application.isFocused)
        {
            if (choosing && EmoteWheelUI.Instance) EmoteWheelUI.Instance.HideWheel();
            choosing = false;
            return;
        }
        if (mouse.rightButton.wasPressedThisFrame)
        {
            choosing = true;
            OpenWheel();
        }
        if (choosing && mouse.rightButton.wasReleasedThisFrame)
        {
            choosing = false;
            CloseWheel();
        }
    }

    private void OpenWheel()
    {
        if (EmoteWheelUI.Instance != null)
        {
            EmoteWheelUI.Instance.ShowWheel();
        }
    }

    private void CloseWheel()
    {
        int selectedEmote = -1;
        
        if (EmoteWheelUI.Instance != null)
        {
            selectedEmote = EmoteWheelUI.Instance.GetSelectedEmoteIndex();
            EmoteWheelUI.Instance.HideWheel();
        }

        // If they didn't let go inside the deadzone, trigger the animation!
        if (selectedEmote != -1)
        {
            GetComponent<PlayerInteract>().Send(this, PlayerInteract.Command.Emote, emote: selectedEmote);
        }
    }

    internal void ApplyEmote(int emoteIndex)
    {
        if (emoteIndex >= 0 && emoteIndex < 5) RPC_TriggerEmoteClient(emoteIndex);
    }

    // MIGRATION NOTE: Unified RPC attribute targets all clients
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_TriggerEmoteClient(int emoteIndex)
    {
        string[] triggers = { "Emote_Point", "Emote_HurryUp", "Emote_ComeHere", "Emote_Yes", "Emote_No" };
        string[] displayTexts = { "Point!", "Hurry Up!", "Come Here!", "Yes", "No" };
        
        if (emoteIndex >= 0 && emoteIndex < triggers.Length)
        {
            if (playerController != null && playerController.CurrentAnimator != null)
            {
                playerController.CurrentAnimator.SetTrigger(triggers[emoteIndex]);
            }

            PlayerRole localRole = PlayerRole.Mute;
            foreach (var pc in UnityEngine.Object.FindObjectsByType<NetworkPlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (pc.HasInputAuthority)
                {
                    localRole = pc.Role;
                    break;
                }
            }

            if (localRole == PlayerRole.Deaf)
            {
                SpawnChatBubble(displayTexts[emoteIndex]);
            }
        }
    }

    private void SpawnChatBubble(string text)
    {
        GameObject bubbleGo = new GameObject("EmoteChatBubble");
        bubbleGo.transform.position = transform.position + Vector3.up * 2.5f; 
        bubbleGo.AddComponent<EmoteChatBubble>();

        Canvas canvas = bubbleGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        RectTransform rect = bubbleGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(320, 120);
        rect.localScale = new Vector3(0.01f, 0.01f, 0.01f); 

        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(bubbleGo.transform, false);
        UnityEngine.UI.Image bgImage = bgGo.AddComponent<UnityEngine.UI.Image>();
        Sprite bubbleSprite = Resources.Load<Sprite>("CustomUI/Bubble_Customer_Speech");
        if (bubbleSprite != null)
        {
            bgImage.sprite = bubbleSprite;
            bgImage.type = UnityEngine.UI.Image.Type.Sliced;
            bgImage.color = Color.white;
        }
        else
        {
            bgImage.color = new Color(0.96f, 0.92f, 0.85f, 0.95f);
        }
        
        RectTransform bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(bubbleGo.transform, false);
        TMPro.TextMeshProUGUI tmpText = textGo.AddComponent<TMPro.TextMeshProUGUI>();
        tmpText.text = text;
        tmpText.alignment = TMPro.TextAlignmentOptions.Center;
        tmpText.color = new Color(0.22f, 0.12f, 0.05f, 1f); // Dark carved teak lettering
        tmpText.fontStyle = TMPro.FontStyles.Bold;
        tmpText.fontSize = 32;
        
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16, 24); // Clearance above tail
        textRect.offsetMax = new Vector2(-16, -10);
    }
}

