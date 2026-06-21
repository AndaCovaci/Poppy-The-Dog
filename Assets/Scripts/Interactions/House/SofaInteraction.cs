using UnityEngine;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class SofaInteraction : MonoBehaviour, Interactable
{
    [HideInInspector] public GameObject InteractionPopup;
    [HideInInspector] public GameObject SniffPopup;
    [Header("UI References")]
    public CanvasGroup SofaCutsceneCanvasGroup;

    [Header("Highlight Settings")]
    public SpriteRenderer BlanketSprite;
    public Color HighlightColor = new Color(1.5f, 1.5f, 1.5f, 1.0f);
    private Color _original_color;

    [Header("Animation Settings")]
    public PlayerWalk PlayerScript;
    public Transform JumpPoint;
    public string SniffTriggerName = "Sniff";
    public float SniffDuration = 2.0f;
    public AudioClip SniffSound;

    [Header("Camera Settings")]
    public CinemachineCamera VirtualCamera;
    public float ZoomSize = 3.5f;

    private float _default_size;
    private bool _is_sniffing = false;
    private bool _has_sniffed = false;

    private void Start()
    {
        InteractionPopup = InteractionUtils.CreatePopup(this.transform, "Press 'E' to Interact", new Vector3(0, 2f, 0));
        SniffPopup = InteractionUtils.CreatePopup(this.transform, "Press 'Q' to Sniff", new Vector3(0, 2f, 0));
        if (BlanketSprite != null) _original_color = BlanketSprite.color;
        if (VirtualCamera != null) _default_size = VirtualCamera.Lens.OrthographicSize;

        if (SofaCutsceneCanvasGroup != null)
        {
            SofaCutsceneCanvasGroup.alpha = 0;
            SofaCutsceneCanvasGroup.gameObject.SetActive(false);
        }
    }

    public void SetHighlight(bool active)
    {
        if (_has_sniffed || BlanketSprite == null) return;
        BlanketSprite.color = active ? HighlightColor : _original_color;
    }

    public void Interact()
    {
        if (!_is_sniffing && !_has_sniffed && PlayerScript != null)
        {
            StartCoroutine(SniffCutscene());
        }
    }

    private IEnumerator SniffCutscene()
    {
        _is_sniffing = true;
        if (GameManager.instance != null) GameManager.instance.InvestigatedBlanket = true;
        
        SetHighlight(false);
        HidePopup();

        PlayerScript.CanMove = false;

        Rigidbody2D rb_poppy = PlayerScript.GetComponent<Rigidbody2D>();
        Animator animator_poppy = PlayerScript.GetComponent<Animator>();
        AudioSource audio_poppy = PlayerScript.GetComponent<AudioSource>();

        float gravity_original = rb_poppy.gravityScale;
        rb_poppy.gravityScale = 0;
        rb_poppy.linearVelocity = Vector2.zero;

        Vector3 ground_pos = PlayerScript.transform.position;
        PlayerScript.transform.position = JumpPoint.position;

        // STEP 1: Zoom In
        float tempo_zoom = 0;
        while (tempo_zoom < 0.5f)
        {
            tempo_zoom += Time.deltaTime;
            VirtualCamera.Lens.OrthographicSize = Mathf.Lerp(_default_size, ZoomSize, tempo_zoom / 0.5f);
            yield return null;
        }

        // STEP 2: Wait for Q
        if (SniffPopup != null) SniffPopup.SetActive(true);

        while (!Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (animator_poppy != null) animator_poppy.SetBool("IsGrounded", true);
            yield return null;
        }

        // STEP 3: Sniff
        if (SniffPopup != null) SniffPopup.SetActive(false);

        if (animator_poppy != null)
        {
            animator_poppy.SetBool("IsGrounded", true);
            animator_poppy.SetFloat("Speed", 0);
            animator_poppy.SetTrigger(SniffTriggerName);
            
            // Play Sniff Sound!
            if (audio_poppy != null && SniffSound != null) audio_poppy.PlayOneShot(SniffSound);
        }

        yield return new WaitForSeconds(SniffDuration);

        // STEP 4: Fade in Vision
        if (SofaCutsceneCanvasGroup != null)
        {
            SofaCutsceneCanvasGroup.gameObject.SetActive(true);
            float tempo_fade = 0;
            while (tempo_fade < 0.5f)
            {
                tempo_fade += Time.deltaTime;
                SofaCutsceneCanvasGroup.alpha = tempo_fade / 0.5f;
                yield return null;
            }
        }

        yield return new WaitForSeconds(2.0f);

        // STEP 5: Zoom Out & Reset
        PlayerScript.transform.position = ground_pos;
        rb_poppy.gravityScale = gravity_original;
        _has_sniffed = true;

        float tempo_exit = 0;
        while (tempo_exit < 0.5f)
        {
            tempo_exit += Time.deltaTime;
            float progress = tempo_exit / 0.5f;
            VirtualCamera.Lens.OrthographicSize = Mathf.Lerp(ZoomSize, _default_size, progress);
            if (SofaCutsceneCanvasGroup != null) SofaCutsceneCanvasGroup.alpha = 1 - progress;
            yield return null;
        }

        if (SofaCutsceneCanvasGroup != null) SofaCutsceneCanvasGroup.gameObject.SetActive(false);
        VirtualCamera.Lens.OrthographicSize = _default_size;

        PlayerScript.CanMove = true;
        _is_sniffing = false;

        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui != null) ui.TriggerMissionCueIfReady();
    }

    public void ShowPopup() { if (!_has_sniffed && InteractionPopup != null) InteractionPopup.SetActive(true); }
    public void HidePopup()
    {
        if (InteractionPopup != null) InteractionPopup.SetActive(false);
        if (SniffPopup != null) SniffPopup.SetActive(false);
    }
}
