using UnityEngine;
using System.Collections;

public class TraderRat : MonoBehaviour, Interactable
{
    [Header("Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Trade Settings")]
    [Tooltip("The Cheese Prefab that will be spawned when the trade happens.")]
    public GameObject CheesePrefab;
    [Tooltip("Optional: Where to spawn the cheese. If empty, spawns slightly above the rat.")]
    public Transform SpawnPoint; 

    [Header("Dialogue Lines")]
    [Tooltip("The lines to play when the player brings fish.")]
    public DialogueLine[] SuccessLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Rat", Text = "Pleasure doing business!" }
    };

    [Tooltip("The lines to play when the player DOES NOT have fish.")]
    public DialogueLine[] RejectLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Rat", Text = "Bring me a fish and I'll give you cheese!" }
    };

    [Header("Audio Settings")]
    public AudioClip BlockedSound;
    public AudioClip SuccessSound;

    [Header("Visuals")]
    public SpriteRenderer HighlightSprite; 
    
    private bool _hasTraded = false;

    private void Start()
    {
        if (HighlightSprite != null) HighlightSprite.enabled = false;
    }

    public void Interact()
    {
        if (_hasTraded || DialogueManager.Instance.IsPlaying) return;
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            CheckTrade(player);
        }
    }

    public void ShowPopup()
    {
        if (!_hasTraded && HighlightSprite != null) 
        {
            HighlightSprite.enabled = true;
        }
    }

    public void HidePopup()
    {
        if (HighlightSprite != null) 
        {
            HighlightSprite.enabled = false;
        }
    }

    public void SetHighlight(bool active)
    {
        if (HighlightSprite != null) HighlightSprite.enabled = active;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || 
            collision.gameObject.name.ToLower().Contains("peixe") || 
            collision.gameObject.name.ToLower().Contains("fish"))
        {
            CheckTrade(collision.gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Player") || 
            other.gameObject.name.ToLower().Contains("peixe") || 
            other.gameObject.name.ToLower().Contains("fish"))
        {
            CheckTrade(other.gameObject);
        }
    }

    private void CheckTrade(GameObject objectTouchingRat)
    {
        if (_hasTraded || DialogueManager.Instance.IsPlaying) return;

        // SCENARIO 1: The object touching the rat is the physical fish itself (Poppy dropped or threw it)
        if (objectTouchingRat.name.ToLower().Contains("peixe") || objectTouchingRat.name.ToLower().Contains("fish"))
        {
            StartCoroutine(TradeSequence(objectTouchingRat, null, true));
            return;
        }

        // SCENARIO 2: Poppy touches the rat
        if (objectTouchingRat.CompareTag("Player"))
        {
            PlayerWalk playerWalk = objectTouchingRat.GetComponent<PlayerWalk>();
            if (playerWalk != null)
            {
                GameObject heldItem = playerWalk.GetHeldObject();
                if (heldItem != null && (heldItem.name.ToLower().Contains("peixe") || heldItem.name.ToLower().Contains("fish")))
                {
                    playerWalk.DropObject(); // Force Poppy to drop it so the rat can take it
                    StartCoroutine(TradeSequence(heldItem, playerWalk, true));
                }
                else
                {
                    // No fish, just talk
                    StartCoroutine(TradeSequence(null, playerWalk, false));
                }
            }
        }
    }

    private IEnumerator TradeSequence(GameObject fish, PlayerWalk playerWalk, bool completeTrade)
    {
        GameObject player = playerWalk != null ? playerWalk.gameObject : null;

        if (completeTrade)
        {
            if (fish != null) Destroy(fish);

            if (CheesePrefab != null)
            {
                Vector3 spawnPos = SpawnPoint != null ? SpawnPoint.position : transform.position + new Vector3(0, 1.5f, 0);
                GameObject spawnedCheese = Instantiate(CheesePrefab, spawnPos, Quaternion.identity);
                spawnedCheese.name = "Queijo"; 
                Debug.Log("TraderRat: Trade complete! Spawned Cheese.");
            }
            else
            {
                Debug.LogError("TraderRat: CheesePrefab is missing! Please assign your Cheese prefab in the Inspector.");
            }

            if (SuccessSound != null)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                audio.PlayOneShot(SuccessSound);
            }

            yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(SuccessLines, Settings, player));
            
            _hasTraded = true;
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
}
