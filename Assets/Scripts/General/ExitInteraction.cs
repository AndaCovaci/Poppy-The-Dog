using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitInteraction : MonoBehaviour
{
    [Header("Teleport Settings")]
    public float FadeDuration = 0.5f;

    private bool _hasInteracted = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!_hasInteracted && collision.CompareTag("Player"))
        {
            _hasInteracted = true;
            StartCoroutine(TeleportSequence());
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!_hasInteracted && collision.gameObject.CompareTag("Player"))
        {
            _hasInteracted = true;
            StartCoroutine(TeleportSequence());
        }
    }

    private IEnumerator TeleportSequence()
    {
        // 1. Tell GameManager to save our items inside this room
        if (GameManager.instance != null)
        {
            GameManager.instance.SpawnAtCheckpoint = true;
            GameManager.instance.SaveStash();
        }

        // 2. Freeze Player
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null) player.CanMove = false;

        // 3. Save Carried Item so we can take it outside!
        if (player != null && player.GetHeldObject() != null)
        {
            GameObject held = player.GetHeldObject();
            held.transform.SetParent(null);
            DontDestroyOnLoad(held);
            if (GameManager.instance != null) GameManager.instance.CarriedItem = held;
        }

        // 3. Create Fade Canvas
        Canvas fadeCanvas = new GameObject("FadeCanvas").AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999;
        
        Image blackScreen = new GameObject("BlackScreen").AddComponent<Image>();
        blackScreen.transform.SetParent(fadeCanvas.transform, false);
        
        RectTransform rt = blackScreen.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        
        blackScreen.color = new Color(0, 0, 0, 0);

        float timer = 0;
        while (timer < FadeDuration)
        {
            timer += Time.deltaTime;
            blackScreen.color = new Color(0, 0, 0, timer / FadeDuration);
            yield return null;
        }
        blackScreen.color = Color.black;

        try
        {
            string target = "Hills";
            if (GameManager.instance != null && !string.IsNullOrEmpty(GameManager.instance.CurrentCheckpointScene))
            {
                target = GameManager.instance.CurrentCheckpointScene;
            }
            SceneManager.LoadScene(target);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load scene: " + e.Message);
            if (player != null) player.CanMove = true;
            _hasInteracted = false;
            Destroy(fadeCanvas.gameObject);
        }
    }
}
