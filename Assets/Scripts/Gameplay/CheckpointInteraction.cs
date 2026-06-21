using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CheckpointInteraction : MonoBehaviour, Interactable
{
    [Header("UI References")]
    public GameObject InteractionPopup;
    public SpriteRenderer CheckpointRenderer;
    public Color HighlightColor = new Color(1.5f, 1.5f, 1.5f, 1f);
    
    [Header("Checkpoint Identifier")]
    [Tooltip("Unique ID for this checkpoint, e.g. 'Hills_Start'")]
    public string CheckpointID = "Hills_01";
    [Tooltip("Name to display in the fast travel menu")]
    public string DisplayName = "Hills Entrance";

    [Header("Teleport Settings")]
    public string InsideSceneName = "CheckpointInside";
    public float FadeDuration = 0.5f;

    private Color _originalColor;
    private bool _hasInteracted = false;

    private void Awake()
    {
        if (CheckpointRenderer != null) _originalColor = CheckpointRenderer.color;
    }

    private void Start()
    {
        if (InteractionPopup != null) InteractionPopup.SetActive(false);
    }

    public void SetHighlight(bool active)
    {
        if (_hasInteracted || CheckpointRenderer == null) return;
        CheckpointRenderer.color = active ? HighlightColor : _originalColor;
    }

    public void Interact()
    {
        if (!_hasInteracted)
        {
            _hasInteracted = true;
            SetHighlight(false);
            HidePopup();
            
            // Register this checkpoint as our current spawn point!
            if (GameManager.instance != null)
            {
                string currentScene = SceneManager.GetActiveScene().name;
                GameManager.instance.RegisterCheckpoint(CheckpointID, currentScene, DisplayName);
            }

            StartCoroutine(TeleportSequence());
        }
    }

    private IEnumerator TeleportSequence()
    {
        // 1. Freeze Player
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null) player.CanMove = false;

        // 2. Detach and Save Held Item
        if (player != null && player.GetHeldObject() != null)
        {
            GameObject held = player.GetHeldObject();
            held.transform.SetParent(null);
            DontDestroyOnLoad(held);
            if (GameManager.instance != null) GameManager.instance.CarriedItem = held;
        }

        // 3. Create Fade Canvas Dynamically
        Canvas fadeCanvas = new GameObject("FadeCanvas").AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999;
        
        Image blackScreen = new GameObject("BlackScreen").AddComponent<Image>();
        blackScreen.transform.SetParent(fadeCanvas.transform, false);
        
        // Stretch to fill screen
        RectTransform rt = blackScreen.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        
        blackScreen.color = new Color(0, 0, 0, 0);

        // 3. Fade Out
        float timer = 0;
        while (timer < FadeDuration)
        {
            timer += Time.deltaTime;
            blackScreen.color = new Color(0, 0, 0, timer / FadeDuration);
            yield return null;
        }
        blackScreen.color = Color.black;

        // 4. Load Scene
        try
        {
            SceneManager.LoadScene(InsideSceneName);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load scene! Is it added to Build Settings? Error: " + e.Message);
            if (player != null) player.CanMove = true;
            _hasInteracted = false;
            Destroy(fadeCanvas.gameObject);
        }
    }

    public void ShowPopup() { if (!_hasInteracted && InteractionPopup != null) InteractionPopup.SetActive(true); }
    public void HidePopup() { if (InteractionPopup != null) InteractionPopup.SetActive(false); }
}
