using UnityEngine;
using System.Collections;
using Unity.Cinemachine;
using TMPro;

public class LiquidInteraction : MonoBehaviour, Interactable
{
    [HideInInspector]
    public GameObject InteractionPopup;

    [Header("Highlight Settings")]
    public SpriteRenderer LiquidSprite;
    public Color HighlightColor = new Color(1.5f, 1.5f, 1.5f, 1.0f); // Brightness boost
    private Color _original_color;

    [Header("Vision Effect")]
    public CanvasGroup VisionCanvasGroup;
    public float VisionFadeDuration = 1.0f;
    public float VisionStayDuration = 3.0f;

    [Header("Animation Settings")]
    public PlayerWalk PlayerScript;
    public string SipTriggerName = "Sip";
    public float SipDuration = 2.5f;

    public AudioClip SipSound;

    private float _default_size;
    private bool _has_been_drunk = false;

    private void Start()
    {
        InteractionPopup = InteractionUtils.CreatePopup(this.transform, "Press 'E' to Interact", new Vector3(0, 1.5f, 0));

        if (LiquidSprite != null) _original_color = LiquidSprite.color;

        if (VisionCanvasGroup != null)
        {
            VisionCanvasGroup.alpha = 0;
            VisionCanvasGroup.gameObject.SetActive(false);
        }
    }

    public void SetHighlight(bool active)
    {
        // Only highlight if Poppy hasn't finished the interaction
        if (_has_been_drunk || LiquidSprite == null) return;
        LiquidSprite.color = active ? HighlightColor : _original_color;
    }

    public void Interact()
    {
        if (!_has_been_drunk && PlayerScript != null)
        {
            SetHighlight(false); // Remove highlight while interacting
            StartCoroutine(SipCutscene());
        }
    }

    private IEnumerator SipCutscene()
    {
        _has_been_drunk = true;
        if (GameManager.instance != null) GameManager.instance.InvestigatedSpilledDrink = true;
        
        HidePopup();
        PlayerScript.CanMove = false;

        Animator animator_poppy = PlayerScript.GetComponent<Animator>();
        if (animator_poppy != null) animator_poppy.SetTrigger(SipTriggerName);

        AudioSource playerAudio = PlayerScript.GetComponent<AudioSource>();
        if (playerAudio != null && SipSound != null) playerAudio.PlayOneShot(SipSound);

        yield return new WaitForSeconds(SipDuration);

        // Vision Effect Logic
        if (VisionCanvasGroup != null)
        {
            VisionCanvasGroup.gameObject.SetActive(true);
            float p_in = 0;
            while (p_in < VisionFadeDuration) { p_in += Time.deltaTime; VisionCanvasGroup.alpha = p_in / VisionFadeDuration; yield return null; }
            yield return new WaitForSeconds(VisionStayDuration);
            float p_out = 0;
            while (p_out < VisionFadeDuration) { p_out += Time.deltaTime; VisionCanvasGroup.alpha = 1 - (p_out / VisionFadeDuration); yield return null; }
            VisionCanvasGroup.gameObject.SetActive(false);
        }

        if (animator_poppy != null)
        {
            animator_poppy.ResetTrigger(SipTriggerName);
            animator_poppy.SetFloat("Speed", 0);
        }

        PlayerScript.CanMove = true;

        // Check if Poppy has finished exploring everything and trigger the "Aha!" moment!
        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui != null) ui.TriggerMissionCueIfReady();
    }

    public void ShowPopup() { if (!_has_been_drunk && InteractionPopup != null) InteractionPopup.SetActive(true); }
    public void HidePopup() { if (InteractionPopup != null) InteractionPopup.SetActive(false); }
}