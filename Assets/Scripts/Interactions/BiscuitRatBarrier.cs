using UnityEngine;
using System.Collections;

public class BiscuitRatBarrier : MonoBehaviour
{
    [Header("Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Biscuit Requirement")]
    public int RequiredBiscuits = 200;

    [Header("Dialogue Lines")]
    [Tooltip("The lines to play if the player HAS the required biscuits.")]
    public DialogueLine[] SuccessLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Poppy", Text = "Hey, do you know an old Yorkshire around these quarters?" },
        new DialogueLine { SpeakerName = "Rat", Text = "Maybe I have... but I'll let you look around once I see you have enough biscuits." },
        new DialogueLine { SpeakerName = "Rat", Text = "I'm impressed! Go ahead!" }
    };

    [Tooltip("The lines to play if the player DOES NOT HAVE the required biscuits.")]
    public DialogueLine[] RejectLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Poppy", Text = "Hey, do you know an old Yorkshire around these quarters?" },
        new DialogueLine { SpeakerName = "Rat", Text = "Maybe I have... but I'll let you look around once I see you have enough biscuits." },
        new DialogueLine { SpeakerName = "Poppy", Text = "Hmm… Maybe i’ll come back later." }
    };

    [Header("References")]
    public AudioClip BlockedSound;
    public AudioClip SuccessSound;

    private bool _hasOpened = false;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            CheckForBiscuits(collision.gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            CheckForBiscuits(other.gameObject);
        }
    }

    private void CheckForBiscuits(GameObject player)
    {
        if (_hasOpened || DialogueManager.Instance.IsPlaying) return;
        StartCoroutine(InteractionSequence(player));
    }

    private IEnumerator InteractionSequence(GameObject player)
    {
        int biscuits = GameManager.instance != null ? GameManager.instance.biscoitos : 0;
        
        if (biscuits >= RequiredBiscuits)
        {
            if (SuccessSound != null)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                audio.PlayOneShot(SuccessSound);
            }
            
            yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(SuccessLines, Settings, player));
            
            _hasOpened = true;
            gameObject.SetActive(false);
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
