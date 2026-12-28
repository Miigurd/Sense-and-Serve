using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [Tooltip("Text element to display the remaining time")]
    public TextMeshProUGUI timerText;
    
    [Tooltip("Text element to display the current team score")]
    public TextMeshProUGUI scoreText;

    [Tooltip("The giant Game Over panel that appears in the center of the screen")]
    public GameObject gameOverPanel;
    
    [Tooltip("The text inside the panel to show the final score")]
    public TextMeshProUGUI finalScoreText;

    [Tooltip("The iron title banner text inside the end of day/game over panel")]
    public TextMeshProUGUI panelTitleText;

    private TextMeshProUGUI restartButtonText;
    private UnityEngine.UI.Button restartButton;

    private Button portionButton, bufferButton;
    private int displayedShift;

    private Button PrepButton(PrepChoice option, float x)
    {
        var go = new GameObject(option.ToString(), typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)go.transform;
        rect.SetParent(restartButton.transform.parent, false);
        rect.anchoredPosition = new Vector2(x, -91);
        rect.sizeDelta = new Vector2(306, 60);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => GameManager.Instance.TogglePrep(option, displayedShift));
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.sizeDelta = new Vector2(294, 54);
        label.font = restartButtonText.font;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 13;
        label.fontSizeMax = 18;
        label.raycastTarget = false;
        return button;
    }

    private void ShowPlan(GameManager game)
    {
        if (!game.CanPlan)
        {
            if (portionButton) portionButton.gameObject.SetActive(false);
            if (bufferButton) bufferButton.gameObject.SetActive(false);
            return;
        }
        if (!portionButton)
        {
            portionButton = PrepButton(PrepChoice.Portion, -159);
            bufferButton = PrepButton(PrepChoice.BurnBuffer, 159);
        }
        displayedShift = game.ShiftNumber;
        void Paint(Button button, PrepChoice choice, string offer)
        {
            button.gameObject.SetActive(true);
            bool selected = game.Selection == choice;
            button.interactable = game.HasStateAuthority;
            button.transition = game.HasStateAuthority ? Selectable.Transition.ColorTint : Selectable.Transition.None;
            button.targetGraphic.color = selected ? new Color32(21, 104, 75, 255) : new Color32(67, 48, 36, 255);
            button.GetComponentInChildren<TextMeshProUGUI>().text =
                (selected ? "<b>SELECTED</b>" : choice == PrepChoice.Portion ? "EXTRA STOCK" : "MORE TIME") + "\n" + offer;
        }
        Paint(portionButton, PrepChoice.Portion, "+1 " + game.PrepCrate.SupplyName);
        Paint(bufferButton, PrepChoice.BurnBuffer, $"+{GameManager.ExtraSeconds}s before first dish burns");
    }

    private void Start() 
    { 
        EnsureEventSystem();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (gameOverPanel != null) 
        { 
            gameOverPanel.SetActive(false); 
            HUDButtonInjector.InjectButton(gameOverPanel, this); 
            CacheButtonText();
        } 
    }

    private void EnsureEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[GameHUD] Dynamically created fallback EventSystem.");
        }
    }

    private void CacheButtonText()
    {
        if (gameOverPanel != null)
        {
            var btn = restartButton = gameOverPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (btn != null) restartButtonText = btn.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.Object != null && GameManager.Instance.Object.IsValid)
        {
            float time = GameManager.Instance.timeRemaining;
            // Keep 0:30 and 0:00 aligned with admission close and the payment deadline.
            int remaining = Mathf.CeilToInt(Mathf.Max(0f, time));
            int minutes = remaining / 60;
            int seconds = remaining % 60;
            
            if (timerText != null) 
            {
                string closingNotice = "";
                var game = GameManager.Instance;
                if (game.LastCall)
                {
                    string message = game.DoorsClosed ? "DOORS CLOSED  /  Finish orders" : "LAST CALL  /  Doors close at 0:30";
                    closingNotice = $"\n<size=16><color=#9C2731><b>{message}</b></color></size>";
                }
                else if (game.IsServing)
                {
                    string reminder = game.EventReminder;
                    if (reminder.Length > 0)
                        closingNotice = $"\n<size=16><color=#734118><b>{reminder}</b></color></size>";
                }
                int dayNum = Mathf.Clamp(game.ShiftNumber, 1, 3);
                timerText.text = string.Format("<size=19><b>Workplace {0}  |  Day {1}/3  |  {2}:{3:00}</b></size>{4}", 
                    GameManager.Instance.currentLevel, 
                    dayNum, 
                    minutes, 
                    seconds, 
                    closingNotice);
            }

            if (scoreText != null) 
            {
                scoreText.text = string.Format("<size=19><b>RESTAURANT PROFIT</b></size>\n<size=22><color=#1A6B2A><b>${0}</b></color></size> <size=16><color=#5A422D>/ ${1} Quota</color></size>",
                    GameManager.Instance.teamScore,
                    GameManager.Instance.currentQuota);
            }

            if (restartButtonText == null) CacheButtonText();
            if (restartButton) restartButton.interactable = GameManager.Instance.HasStateAuthority;

            if (restartButtonText) ShowPlan(GameManager.Instance);
            if (GameManager.Instance.isFired)
            {
                if (gameOverPanel != null && !gameOverPanel.activeSelf)
                {
                    gameOverPanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                if (panelTitleText != null) panelTitleText.text = "YOU ARE FIRED";

                if (finalScoreText != null)
                {
                    finalScoreText.text = $"Failed 3-Day Quota at Workplace {GameManager.Instance.currentLevel}!\n\n<size=26><color=#8B1A1A><b>Final Profit: ${GameManager.Instance.teamScore}</b></color></size> / ${GameManager.Instance.currentQuota} Quota\n\n<size=20>The restaurant board has dismissed your crew.</size>";
                }
                if (restartButtonText != null) restartButtonText.text = "RETURN TO LOBBY";
            }
            else if (GameManager.Instance.isGameVictory)
            {
                if (gameOverPanel != null && !gameOverPanel.activeSelf)
                {
                    gameOverPanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                if (panelTitleText != null) panelTitleText.text = "GRAND VICTORY";

                if (finalScoreText != null)
                {
                    finalScoreText.text = $"🏆 All 3 restaurant workplaces conquered! 🏆\n\n<size=28><color=#1A6B2A><b>Final Team Profit: ${GameManager.Instance.teamScore}</b></color></size> / ${GameManager.Instance.currentQuota} Quota\n\n<size=20>Your culinary team has achieved legendary status!</size>";
                }
                if (restartButtonText != null) restartButtonText.text = "RETURN TO LOBBY";
            }
            else if (GameManager.Instance.isLevelVictory)
            {
                if (gameOverPanel != null && !gameOverPanel.activeSelf)
                {
                    gameOverPanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                if (panelTitleText != null) panelTitleText.text = $"WORKPLACE {GameManager.Instance.currentLevel} COMPLETE";

                if (finalScoreText != null)
                {
                    int surplus = Mathf.Max(0, GameManager.Instance.teamScore - GameManager.Instance.currentQuota);
                    finalScoreText.text = $"3-Day Quota Successfully Met!\n\n<size=26><color=#1A6B2A><b>Profit Earned: ${GameManager.Instance.teamScore}</b></color></size> / ${GameManager.Instance.currentQuota}\n<size=22><color=#A66B10><b>Surplus Carryover: +${surplus}</b></color></size>\n\n<size=20>Get ready for Workplace {GameManager.Instance.currentLevel + 1}!</size>";
                }
                if (restartButtonText != null) restartButtonText.text = $"ADVANCE TO LEVEL {GameManager.Instance.currentLevel + 1}";
            }
            else if (GameManager.Instance.isGameOver)
            {
                if (gameOverPanel != null && !gameOverPanel.activeSelf)
                {
                    gameOverPanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                int dayCompleted = Mathf.Clamp(3 - GameManager.Instance.daysRemaining, 1, 2);
                int nextDay = Mathf.Clamp(4 - GameManager.Instance.daysRemaining, 1, 3);

                if (panelTitleText != null) panelTitleText.text = $"END OF DAY {dayCompleted}";

                if (finalScoreText != null)
                {
                    var game = GameManager.Instance;
                    finalScoreText.text = $"<size=26><b>Profit   ${game.teamScore} / ${game.currentQuota}</b></size>   {game.daysRemaining} {(game.daysRemaining == 1 ? "day" : "days")} left\n<size=22><b>Day {nextDay} / {game.Tomorrow.Title}</b></size>\n<size=18>{game.Tomorrow.Briefing}</size>\n<size=17>Unused stock carries over / ${RestockStation.BulkCost} per refill</size>";
                    if (game.currentLevel == 3 && nextDay == 3)
                        finalScoreText.text += $"\n<size=17><b>Opening pair / Serve within {GameManager.PairSeconds}s of each other for +${GameManager.PairTip}</b></size>";
                    if (game.CanPlan) finalScoreText.text += game.HasStateAuthority
                        ? "\n<size=17><b>Tomorrow only / Pick one or skip. Click again to undo.</b></size>"
                        : "\n<size=17><b>Tomorrow only / Host can choose one or skip.</b></size>";
                }
                if (restartButtonText != null)
                {
                    restartButtonText.text = $"START DAY {nextDay}";
                }
            }
            else
            {
                if (gameOverPanel != null && gameOverPanel.activeSelf)
                {
                    gameOverPanel.SetActive(false);
                }
                // Maintain free visible cursor for top-down camera gameplay & Mute interactions
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
        if (restartButtonText && GameManager.Instance && GameManager.Instance.Object &&
            GameManager.Instance.Object.IsValid && !GameManager.Instance.HasStateAuthority)
            restartButtonText.text = "WAITING FOR HOST";
    }

    public void OnRestartButtonClicked()
    {
        if (GameManager.Instance && GameManager.Instance.HasStateAuthority)
        {
            if (GameManager.Instance.isFired || GameManager.Instance.isGameVictory)
            {
                GameManager.Instance.ReturnToLobby();
            }
            else if (GameManager.Instance.isLevelVictory)
            {
                GameManager.Instance.ProceedToNextLevel();
            }
            else
            {
                GameManager.Instance.RequestRestart(GameManager.Instance.ShiftNumber);
            }
        }
    }
}
