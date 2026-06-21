using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class EndGameCredits : MonoBehaviour
{
    [Header("Video Settings")]
    public VideoPlayer CreditsVideo;
    
    [Header("UI Canvas")]
    [Tooltip("The Canva/UI screen that shows the Final Image and Buttons.")]
    public GameObject FinalCanvas;

    [Header("Scene Navigation")]
    [Tooltip("The exact name of your very first level scene (e.g., House or Dog_House)")]
    public string FirstSceneName = "House";
    [Tooltip("The exact name of your Main Menu scene")]
    public string MainMenuSceneName = "MainMenu";

    private void Start()
    {
        // Make sure the canvas is hidden while the video plays!
        if (FinalCanvas != null)
        {
            FinalCanvas.SetActive(false);
        }

        // Subscribe to the video player event to know exactly when it finishes
        if (CreditsVideo != null)
        {
            CreditsVideo.loopPointReached += OnVideoFinished;
        }
        else
        {
            Debug.LogError("EndGameCredits: No VideoPlayer assigned! Please drag your VideoPlayer into the slot.");
        }
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        Debug.Log("EndGameCredits: Video finished playing! Showing final Canvas.");
        
        // Show the Final Canvas with the buttons and image
        if (FinalCanvas != null)
        {
            FinalCanvas.SetActive(true);
        }
    }

    // Call this from your "PLAY AGAIN" button's OnClick event
    public void PlayAgain()
    {
        Debug.Log("EndGameCredits: Play Again clicked! Wiping save data and starting fresh.");
        
        // Wipe all saves so they start completely from the beginning
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        // Destroy any leftover game managers to ensure a clean start
        if (GameManager.instance != null)
        {
            Destroy(GameManager.instance.gameObject);
        }

        // Load the first scene
        SceneManager.LoadScene(FirstSceneName);
    }

    // Call this from your "QUIT" button's OnClick event
    public void QuitToMenu()
    {
        Debug.Log("EndGameCredits: Quit clicked! Returning to Main Menu.");
        
        // Ensure no leftover GameManager causes issues
        if (GameManager.instance != null)
        {
            Destroy(GameManager.instance.gameObject);
        }

        SceneManager.LoadScene(MainMenuSceneName);
    }
}
