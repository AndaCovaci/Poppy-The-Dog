using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class PauseManager : MonoBehaviour
{
    public static PauseManager instance;

    [Header("UI Panels")]
    public GameObject PausePanel;
    public GameObject SettingsPanel;

    private bool isPaused = false;

    private void Awake()
    {
        // Simple Singleton pattern so it persists if needed, or just manages itself in the scene
        if (instance == null)
        {
            instance = this;
            // Optionally: DontDestroyOnLoad(gameObject); // If placed on a global object
        }
        else if (instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Ensure panels are hidden at start
        if (PausePanel != null) PausePanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
    }

    private void Update()
    {
        // Toggle pause menu with Escape key using the new Input System
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)

        {
            if (isPaused)
            {
                // If settings is open, just close settings instead of resuming completely
                if (SettingsPanel != null && SettingsPanel.activeSelf)
                {
                    CloseSettings();
                }
                else
                {
                    ResumeGame();
                }
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f; // Freeze game time
        if (PausePanel != null) PausePanel.SetActive(true);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        
        // Show cursor when paused
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f; // Unfreeze game time
        if (PausePanel != null) PausePanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        
        // Hide cursor if your game normally hides it (adjust if needed)
        // Cursor.visible = false;
        // Cursor.lockState = CursorLockMode.Locked;
    }

    public void OpenSettings()
    {
        if (PausePanel != null) PausePanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        if (PausePanel != null) PausePanel.SetActive(true);
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f; // Make sure time is un-frozen before leaving
        SceneManager.LoadScene("MainMenu"); // Make sure this matches your Main Menu scene name exactly!
    }
}
