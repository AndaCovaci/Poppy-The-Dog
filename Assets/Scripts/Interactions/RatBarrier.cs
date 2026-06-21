using UnityEngine;
using System.Collections;

public class RatBarrier : MonoBehaviour
{
    [Header("Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Barrier Behavior")]
    [Tooltip("If enabled, disables the entire GameObject when opening. If disabled, only disables the collider.")]
    public bool DisableEntireObject = true;

    [Tooltip("If enabled, fades out the sprite instead of instantly disappearing.")]
    public bool FadeOutVisual = true;

    [Header("Dialogue Lines")]
    [Tooltip("The lines to play if the player DOES NOT HAVE cheese.")]
    public DialogueLine[] RejectLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Rat", Text = "I smell cheese... Bring me some and I'll let you pass!" }
    };

    [Tooltip("The lines to play if the player HAS cheese.")]
    public DialogueLine[] SuccessLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Rat", Text = "Ah, delicious cheese! You may pass." }
    };
    
    [Header("References")]
    public AudioClip BlockedSound;
    public AudioClip SuccessSound;

    private Collider2D _collider;
    private SpriteRenderer _spriteRenderer;
    private bool _hasOpened = false;

    private void Start()
    {
        _collider = GetComponent<Collider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            CheckForCheese(collision.gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            CheckForCheese(other.gameObject);
        }
    }

    private void CheckForCheese(GameObject player)
    {
        if (_hasOpened || DialogueManager.Instance.IsPlaying) return;
        StartCoroutine(InteractionSequence(player));
    }

    private IEnumerator InteractionSequence(GameObject player)
    {
        PlayerWalk playerWalk = player.GetComponent<PlayerWalk>();
        GameObject heldItem = null;
        if (playerWalk != null) heldItem = playerWalk.GetHeldObject();

        if (heldItem != null && (heldItem.name.ToLower().Contains("queijo") || heldItem.name.ToLower().Contains("cheese")))
        {
            if (playerWalk != null) playerWalk.DropObject();
            Destroy(heldItem);

            if (SuccessSound != null)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                audio.PlayOneShot(SuccessSound);
            }

            yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(SuccessLines, Settings, player));

            _hasOpened = true;

            if (DisableEntireObject)
            {
                gameObject.SetActive(false);
            }
            else
            {
                if (_collider != null) _collider.enabled = false;
                if (FadeOutVisual && _spriteRenderer != null)
                {
                    StartCoroutine(FadeOutSprite());
                }
            }
        }
        else
        {
            if (BlockedSound != null)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                audio.PlayOneShot(BlockedSound);
            }
            
            yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(RejectLines, Settings, player));
        }
    }

    private IEnumerator FadeOutSprite()
    {
        float duration = 0.5f;
        float elapsed = 0f;
        Color orig = _spriteRenderer.color;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _spriteRenderer.color = new Color(orig.r, orig.g, orig.b, Mathf.Lerp(1f, 0f, elapsed / duration));
            yield return null;
        }
        _spriteRenderer.enabled = false;
    }
}
