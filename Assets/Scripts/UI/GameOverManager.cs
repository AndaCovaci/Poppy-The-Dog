using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    [Header("UI Panels")]
    public GameObject GameOverPanel;

    [Header("Audio Settings")]
    [Tooltip("Som tocado quando o jogo acaba (Game Over).")]
    public AudioClip GameOverSound;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (GameOverPanel != null)
        {
            GameOverPanel.SetActive(false);
        }
    }

    public void ShowGameOver()
    {
        if (GameOverPanel != null)
        {
            GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");
            if (gc != null && gc.MainUIFont != null)
            {
                TextMeshProUGUI[] texts = GameOverPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in texts)
                {
                    t.font = gc.MainUIFont;
                }
            }

            if (GameOverSound != null)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                // ignoreListenerPause just in case, though timescale doesn't pause audio by default
                audio.ignoreListenerPause = true; 
                audio.PlayOneShot(GameOverSound);
            }

            GameOverPanel.SetActive(true);
            Time.timeScale = 0f; // Pause the game
        }
    }

    public void RestartFromCheckpoint()
    {
        Time.timeScale = 1f; // Unpause before loading
        if (GameOverPanel != null)
        {
            GameOverPanel.SetActive(false);
        }

        // Call the exact same respawn logic we already built for Poppy!
        if (GameManager.instance != null)
        {
            GameManager.instance.RespawnPlayer();
        }
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f; // Unpause before leaving
        SceneManager.LoadScene("MainMenu"); // Make sure this matches your Main Menu scene name exactly
    }
}
