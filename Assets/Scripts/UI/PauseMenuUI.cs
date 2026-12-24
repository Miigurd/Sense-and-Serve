using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using Fusion;

public class PauseMenuUI : MonoBehaviour
{
    public GameObject menuPanel;
    
    // Static variable to track pause state globally
    public static bool IsPaused { get; private set; }

    void Start()
    {
        IsPaused = false;
        if (menuPanel != null) menuPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnDestroy()
    {
        IsPaused = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        bool pressedEscape = false;
        
        #if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            pressedEscape = true;
        }
        #endif
        
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            pressedEscape = true;
        }

        if (pressedEscape)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        if (menuPanel != null)
        {
            bool newState = !menuPanel.activeSelf;
            menuPanel.SetActive(newState);
            IsPaused = newState;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void ResumeGame()
    {
        if (menuPanel != null) 
        {
            menuPanel.SetActive(false);
            IsPaused = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void UpdateCursorForGameplay()
    {
        // Top-down camera gameplay: cursor is always visible and free so players (especially Mute) can click interactables and UI
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void LeaveGame()
    {
        IsPaused = false;
        if (AutoKicker.Active)
        {
            AutoKicker.Active.Leave();
            return;
        }
        DisconnectHandler.DidLeaveIntentionally = true;
        NetworkRunner runner = FindAnyObjectByType<NetworkRunner>();
        if (runner != null)
        {
            runner.Shutdown();
        }
        SceneManager.LoadScene(0); 
    }
}

