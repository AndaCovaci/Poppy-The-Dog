using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class DoorTrigger : MonoBehaviour, Interactable
{
    public Material HighlightMat;
    private SpriteRenderer _sprite;
    private Material _defaultMat;

    [Header("Mariana Dialogue Settings")]
    public DialogueSettings Settings;

    [Header("Dialogues")]
    public DialogueLine[] WarningLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Maryanne", Text = "Poppy, stop! You haven't even eaten your food or played with your toys today. Go check your things first!" }
    };

    public DialogueLine[] SuccessLines = new DialogueLine[]
    {
        new DialogueLine { SpeakerName = "Maryanne", Text = "Poppy... why do you want to abandon me? Am I a bad owner?" },
        new DialogueLine { SpeakerName = "Poppy", Text = "I'm sorry... You were amazing to me. But I have to go in search of my real family!" }
    };
    
    [Header("Traversal Setup")]
    public string TargetScene = "Hills";
    public float LeaveDelay = 0.5f;

    private bool _is_leaving = false;

    private void Start()
    {
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null) _defaultMat = _sprite.material;
    }

    public void Interact()
    {
        // Only allow manual interaction (pressing E) if the tutorial is already completed.
        // During the tutorial, it triggers automatically via OnTriggerEnter2D.
        if (GameManager.instance != null && GameManager.instance.HasCompletedTutorial)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                HandleDoorEntry(player);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // First time exit is automatic when touching the door
        if (GameManager.instance != null && !GameManager.instance.HasCompletedTutorial)
        {
            if (collision.CompareTag("Player"))
            {
                HandleDoorEntry(collision.gameObject);
            }
        }
    }

    public void ShowPopup() { }

    public void HidePopup() { }

    public void SetHighlight(bool active)
    {
        if (_sprite != null && HighlightMat != null)
        {
            _sprite.material = active ? HighlightMat : _defaultMat;
        }
    }

    private void HandleDoorEntry(GameObject other)
    {
        if (_is_leaving || DialogueManager.Instance.IsPlaying) return;

        if (other.CompareTag("Player"))
        {
            Debug.Log("DoorTrigger: Poppy touched the door.");
            if (GameManager.instance != null)
            {
                if (GameManager.instance.HasCompletedTutorial)
                {
                    // Skip all dialogue and go straight to leaving
                    StartCoroutine(ProcessLeavingNoDialogue(other));
                    return;
                }

                bool tasksDone = GameManager.instance.InvestigatedPicture && 
                                 GameManager.instance.InvestigatedBlanket && 
                                 GameManager.instance.InvestigatedSpilledDrink;

                Debug.Log($"DoorTrigger: Tasks completed? {tasksDone} (Pic: {GameManager.instance.InvestigatedPicture}, Sofa: {GameManager.instance.InvestigatedBlanket}, Liquid: {GameManager.instance.InvestigatedSpilledDrink})");

                if (tasksDone)
                {
                    StartCoroutine(ProcessLeaving(other));
                }
                else
                {
                    StartCoroutine(ShowMarianaWarning(other));
                }
            }
            else
            {
                Debug.LogError("DoorTrigger: GameManager.instance is NULL!");
            }
        }
    }

    private IEnumerator ProcessLeavingNoDialogue(GameObject player)
    {
        _is_leaving = true;

        PlayerWalk pWalk = player.GetComponent<PlayerWalk>();
        if (pWalk != null) pWalk.CanMove = false;

        yield return new WaitForSeconds(LeaveDelay);

        Debug.Log("DoorTrigger: Loading " + TargetScene);
        try
        {
            SceneManager.LoadScene(TargetScene);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load scene! Error: " + e.Message);
            if (pWalk != null) pWalk.CanMove = true;
            _is_leaving = false;
        }
    }

    private IEnumerator ShowMarianaWarning(GameObject player)
    {
        yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(WarningLines, Settings, player));
    }

    private IEnumerator ProcessLeaving(GameObject player)
    {
        _is_leaving = true;
        
        yield return StartCoroutine(DialogueManager.Instance.PlayDialogueSequence(SuccessLines, Settings, player));

        if (GameManager.instance != null)
        {
            GameManager.instance.HasCompletedTutorial = true;
            GameManager.instance.SaveGame();
        }

        // Freeze player explicitly here because DialogueManager unfreezes them after dialogue ends
        PlayerWalk pWalk = player.GetComponent<PlayerWalk>();
        if (pWalk != null) pWalk.CanMove = false;

        Debug.Log("DoorTrigger: Waiting a moment before changing scenes...");
        yield return new WaitForSeconds(LeaveDelay);
        
        Debug.Log("DoorTrigger: Loading " + TargetScene);
        try
        {
            SceneManager.LoadScene(TargetScene);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load scene! Is 'Hills' added to your File -> Build Settings? Error: " + e.Message);
            if (pWalk != null) pWalk.CanMove = true; // Unfreeze if scene fails
            _is_leaving = false;
        }
    }
}
