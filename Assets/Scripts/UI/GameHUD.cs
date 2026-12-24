using UnityEngine;
using TMPro;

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
            int minutes = Mathf.FloorToInt(time / 60);
            int seconds = Mathf.FloorToInt(time % 60);
            
            if (timerText != null) 
            {
                string shortageNotice = "";
                if (GameManager.Instance.isShortageActive)
                {
                    shortageNotice = $"\n<size=17><color=#C42B2B><b>⚠ SHORTAGE: {GameManager.Instance.shortageIngredientName}!</b></color></size>";
                }
                
                int dayNum = Mathf.Clamp(4 - GameManager.Instance.daysRemaining, 1, 3);
                timerText.text = string.Format("<size=19><b>Workplace {0}  |  Day {1}/3  |  {2}:{3:00}</b></size>{4}", 
                    GameManager.Instance.currentLevel, 
                    dayNum, 
                    minutes, 
                    seconds, 
                    shortageNotice);
            }

            if (scoreText != null) 
            {
                scoreText.text = string.Format("<size=19><b>RESTAURANT PROFIT</b></size>\n<size=22><color=#1A6B2A><b>${0}</b></color></size> <size=16><color=#5A422D>/ ${1} Quota</color></size>",
                    GameManager.Instance.teamScore,
                    GameManager.Instance.currentQuota);
            }

            if (restartButtonText == null) CacheButtonText();
            if (restartButton) restartButton.interactable = GameManager.Instance.HasStateAuthority;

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
                    finalScoreText.text = $"Shift service concluded for Day {dayCompleted}.\n\n<size=26><color=#1A6B2A><b>Current Profit: ${GameManager.Instance.teamScore}</b></color></size> / ${GameManager.Instance.currentQuota} Quota\n\n<size=20><b>{GameManager.Instance.daysRemaining} Day(s) Remaining</b> to meet workplace quota.</size>";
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
