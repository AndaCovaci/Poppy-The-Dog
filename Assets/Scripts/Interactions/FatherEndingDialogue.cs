using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class FatherEndingDialogue : MonoBehaviour
{
    [Header("Requirement")]
    [Tooltip("Poppy must have rescued Mom before this dialogue triggers.")]
    public bool RequireMotherRescued = true;
    
    [Header("Debug")]
    [Tooltip("Check this to ignore the Mother requirement and skip straight to the ending for testing!")]
    public bool BypassRequirementsForTesting = false;

    [Header("Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Dialogue Lines")]
    [Tooltip("The lines to play when Poppy FINDS Dad WITHOUT having found Mom first.")]
    public DialogueLine[] MotherNotRescuedLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Poppy", Text = "Dad! I finally found you!" },
        new DialogueLine { SpeakerName = "Dad", Text = "Poppy?! Oh, my brave little pup... it's so good to see you! But where is your Mother?" },
        new DialogueLine { SpeakerName = "Poppy", Text = "I... I haven't found her yet." },
        new DialogueLine { SpeakerName = "Dad", Text = "You must find her first, Poppy! It's too dangerous for us to leave without her. Please, go find your Mom!" },
        new DialogueLine { SpeakerName = "Poppy", Text = "Okay Dad, stay safe! I will find her!" }
    };

    [Tooltip("The lines to play when Poppy FINDS Dad AFTER having found Mom.")]
    public DialogueLine[] DialogueLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Poppy", Text = "Dad! I finally found you! ...But what are you doing in this dark place?" },
        new DialogueLine { SpeakerName = "Dad", Text = "Poppy?! You shouldn't be here, it's too dangerous! The Boss could be back any second!" },
        new DialogueLine { SpeakerName = "Poppy", Text = "I've been looking for you everywhere! I already rescued Mom, and she's safe at home. But... why are you hanging around with these bats?" },
        new DialogueLine { SpeakerName = "Dad", Text = "I sort of work for the Bat Mafia now. Honestly, the pay is really good... but the Boss strictly prohibits anyone from quitting. I'm trapped here." },
        new DialogueLine { SpeakerName = "Poppy", Text = "The Bat Mafia?! I didn't cross the entire world, face all those monsters, and save Mom just to leave you behind. Grab my hand, we're busting out of here right now!" },
        new DialogueLine { SpeakerName = "Dad", Text = "You... you really did all that? You're right. No job is worth missing out on my family. Let's go home, Poppy!" }
    };

    [Header("After Dialogue")]
    [Tooltip("Scene to load after the ending dialogue finishes. Leave blank to just freeze.")]
    public string EndingScene = "";
    public float DelayBeforeEnding = 2f;

    [Header("References")]
    [Tooltip("Optional: the Father's Animator to play a react animation.")]
    public Animator FatherAnimator;
    [Tooltip("Optional: trigger name on the Father Animator.")]
    public string FatherAnimTrigger = "React";

    // Runtime state
    private bool _triggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_triggered || DialogueManager.Instance.IsPlaying) return;
        if (!other.CompareTag("Player")) return;

        if (RequireMotherRescued && !BypassRequirementsForTesting && GameManager.instance != null && !GameManager.instance.MotherRescued)
        {
            StartCoroutine(PlayRejectDialogue(other.gameObject));
            return;
        }

        _triggered = true;
        StartCoroutine(PlayDialogue(other.gameObject));
    }

    private IEnumerator PlayRejectDialogue(GameObject player)
    {
        // Play father reaction animation
        if (FatherAnimator != null && !string.IsNullOrEmpty(FatherAnimTrigger))
            FatherAnimator.SetTrigger(FatherAnimTrigger);

        yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(MotherNotRescuedLines, Settings, player));
    }

    private IEnumerator PlayDialogue(GameObject player)
    {
        // Play father reaction animation
        if (FatherAnimator != null && !string.IsNullOrEmpty(FatherAnimTrigger))
            FatherAnimator.SetTrigger(FatherAnimTrigger);

        yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(DialogueLines, Settings, player));

        yield return new WaitForSeconds(DelayBeforeEnding);

        // Load ending scene or credits
        if (!string.IsNullOrEmpty(EndingScene))
        {
            SceneManager.LoadScene(EndingScene);
        }
        else
        {
            Debug.Log("FatherEndingDialogue: Dialogue complete! Set 'EndingScene' in the Inspector to load credits/ending.");
        }
    }
}
