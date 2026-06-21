using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string FirstSceneName = "House";
    public AudioClip ClickSound;
    
    [Header("UI References")]
    public Button ContinueButton;
    
    private void Start()
    {
        // If we returned to the Main Menu from a previous game, destroy the old GameManager
        // so that clicking Continue will start fresh from the saved checkpoint data!
        if (GameManager.instance != null)
        {
            Destroy(GameManager.instance.gameObject);
            // Setting it to null is crucial so subsequent checks before it's destroyed don't use it.
            GameManager.instance = null; 
        }

        // If we have a continue button, make it clickable ONLY if a save exists
        if (ContinueButton != null)
        {
            if (PlayerPrefs.HasKey("CurrentCheckpointScene") && !string.IsNullOrEmpty(PlayerPrefs.GetString("CurrentCheckpointScene")))
            {
                ContinueButton.interactable = true;
            }
            else
            {
                ContinueButton.interactable = false;
            }
        }
    }

    public void NewGame()
    {
        Debug.Log("MainMenu: Starting New Game (Clearing Old Save Data)");
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        
        // If a GameManager somehow exists from a previous session, destroy it so it reloads fresh
        if (GameManager.instance != null)
        {
            Destroy(GameManager.instance.gameObject);
        }

        StartCoroutine(PlayAndStart(FirstSceneName));
    }

    public void ContinueGame()
    {
        string savedScene = PlayerPrefs.GetString("CurrentCheckpointScene", FirstSceneName);
        Debug.Log("MainMenu: Continuing Game from " + savedScene);
        StartCoroutine(PlayAndStart(savedScene));
    }

    private IEnumerator PlayAndStart(string sceneToLoad)
    {
        AudioSource audio = GetComponent<AudioSource>();
        if (audio == null) audio = gameObject.AddComponent<AudioSource>();

        if (ClickSound != null) 
        {
            audio.PlayOneShot(ClickSound);
        }
        else 
        {
            Debug.LogWarning("MainMenu: No ClickSound assigned in the Inspector!");
        }

        yield return new WaitForSeconds(0.3f); // Wait for the click sound
        SceneManager.LoadScene(sceneToLoad);
    }

    public void QuitGame()
    {
        Debug.Log("MainMenu: Quitting Game...");
        Application.Quit();
    }
}
