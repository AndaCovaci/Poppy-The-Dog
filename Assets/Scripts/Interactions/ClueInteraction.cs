using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class ClueInteraction : MonoBehaviour
{
    [Header("Clue Settings")]
    public string ClueID = "BrokenCollar";
    public SpriteRenderer ClueSprite;
    public int ForegroundSortingOrder = 50;

    [Header("Dialogue")]
    public DialogueSettings Settings;
    public DialogueLine[] DescriptionLines;

    private GameObject _popup;
    private bool _playerInside = false;
    private PlayerWalk _player;
    private bool _hasBeenSniffed = false;
    private int _originalSortingOrder;

    private void Start()
    {
        if (PlayerPrefs.GetInt("ClueFound_" + ClueID, 0) == 1)
        {
            // Already sniffed in the past, completely destroy it.
            Destroy(gameObject);
            return;
        }

        if (ClueSprite != null)
        {
            _originalSortingOrder = ClueSprite.sortingOrder;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_hasBeenSniffed || DialogueManager.Instance.IsPlaying) return;

        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null)
        {
            _playerInside = true;
            _player = pw;

            if (_popup == null)
            {
                _popup = InteractionUtils.CreatePopup(pw.transform, "Press Q to Sniff", new Vector3(0, 1.5f, 0));
            }
            _popup.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (_hasBeenSniffed) return;

        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null)
        {
            _playerInside = false;
            if (_popup != null) _popup.SetActive(false);
        }
    }

    private void Update()
    {
        if (!_playerInside || _hasBeenSniffed || _popup == null || !_popup.activeSelf || DialogueManager.Instance.IsPlaying) return;

        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
        {
            StartCoroutine(SniffSequence());
        }
    }

    private IEnumerator SniffSequence()
    {
        _hasBeenSniffed = true;
        if (_popup != null) Destroy(_popup);

        // Stop the player's default PerformSniff coroutine from overriding our freeze!
        _player.StopAllCoroutines();

        // Freeze player
        _player.CanMove = false;
        Rigidbody2D rb = _player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        Animator anim = _player.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetFloat("Speed", 0f); // Ensure he isn't stuck in a running transition
            anim.SetTrigger("Sniff");
        }

        // Wait a tiny bit for sniff animation to start playing
        yield return new WaitForSeconds(0.5f);

        // Pop the clue into the foreground
        if (ClueSprite != null)
        {
            ClueSprite.sortingOrder = ForegroundSortingOrder;
            
            // Optional: little pop bounce animation to draw attention
            Vector3 origScale = ClueSprite.transform.localScale;
            ClueSprite.transform.localScale = origScale * 1.3f;
            yield return new WaitForSeconds(0.15f);
            ClueSprite.transform.localScale = origScale;
        }

        yield return new WaitForSeconds(0.6f); // Let sniff animation finish playing out

        // Ensure Nameless Dialogue
        if (DescriptionLines != null)
        {
            for (int i = 0; i < DescriptionLines.Length; i++)
            {
                DescriptionLines[i].SpeakerName = ""; // Force nameless
            }
        }

        yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(DescriptionLines, Settings, _player.gameObject));

        // Mark as found
        PlayerPrefs.SetInt("ClueFound_" + ClueID, 1);
        PlayerPrefs.Save();

        // Let MapManager know to update icons
        if (MapManager.instance != null)
        {
            MapManager.instance.SendMessage("CheckClueIcons", SendMessageOptions.DontRequireReceiver);
        }

        _player.CanMove = true;

        // Destroy the physical object!
        Destroy(gameObject);
    }
}
