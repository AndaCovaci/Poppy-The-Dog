using UnityEngine;
using System.Collections;

public class MotherInteraction : MonoBehaviour, Interactable
{
    [Header("Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Visuals")]
    public SpriteRenderer HighlightSprite;

    [Header("Dialogue Lines")]
    public DialogueLine[] DialogueLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Mãe", Text = "Poppy? Is that really you? My sweet pup!" },
        new DialogueLine { SpeakerName = "Poppy", Text = "Mom! I found you! I've been looking everywhere..." },
        new DialogueLine { SpeakerName = "Mãe", Text = "Let me look at you. You’ve grown so much!" },
        new DialogueLine { SpeakerName = "Poppy", Text = "Mom, I missed you so much. But... where is Dad?" },
        new DialogueLine { SpeakerName = "Mãe", Text = "We also got separated… Haven't heard anything about him since…" },
        new DialogueLine { SpeakerName = "Poppy", Text = "Don't worry, Mom. I promise I will find Dad too!" }
    };

    private bool _hasBeenRescued = false;

    private void Start()
    {
        if (HighlightSprite != null) HighlightSprite.enabled = false;
    }

    public void Interact()
    {
        if (_hasBeenRescued || DialogueManager.Instance.IsPlaying) return;

        if (GameManager.instance != null)
        {
            GameManager.instance.MotherRescued = true;
            Debug.Log("Mother has been rescued! Set MotherRescued = true in GameManager.");
        }

        _hasBeenRescued = true;
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(DialogueLines, Settings, player));
    }

    public void ShowPopup()
    {
        SetHighlight(true);
    }

    public void HidePopup()
    {
        SetHighlight(false);
    }

    public void SetHighlight(bool active)
    {
        if (HighlightSprite != null && !_hasBeenRescued)
        {
            HighlightSprite.enabled = active;
        }
    }
}
