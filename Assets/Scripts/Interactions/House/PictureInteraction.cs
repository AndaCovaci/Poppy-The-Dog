using UnityEngine;
using System.Collections;
using TMPro;
using Unity.Cinemachine;

public class PictureInteraction : MonoBehaviour, Interactable
{
    [HideInInspector]
    public GameObject interaction_popup;

    [Header("Highlight Settings")]
    public SpriteRenderer picture_renderer;
    public Color highlight_color = new Color(2f, 2f, 2f, 1f);
    private Color _original_color;
    private bool _color_saved = false;

    [Header("Vision Effect")]
    public CanvasGroup picture_canvas_group;
    public float vision_fade_duration = 0.5f;
    public float vision_stay_duration = 2.5f;

    [Header("Player Reference")]
    public PlayerWalk player_script;

    [Header("Camera Settings")]
    public CinemachineCamera virtual_camera;
    public float zoom_size = 2.5f;

    private float _default_size;
    private bool _has_interacted = false;

    private void Awake()
    {
        // 1. Force the renderer to be the one on THIS object
        if (picture_renderer == null)
            picture_renderer = GetComponent<SpriteRenderer>();

        if (picture_renderer != null && !_color_saved)
        {
            _original_color = picture_renderer.color;
            _color_saved = true;
        }
    }

    private void Start()
    {
        interaction_popup = InteractionUtils.CreatePopup(this.transform, "Press 'E' to Interact", new Vector3(0, -1.5f, 0));
        if (picture_canvas_group != null)
        {
            picture_canvas_group.alpha = 0;
            picture_canvas_group.gameObject.SetActive(false);
        }
        if (virtual_camera != null) _default_size = virtual_camera.Lens.OrthographicSize;
    }

    // TEST TOOL: Right-click the component in Inspector and select "Test Highlight On"
    [ContextMenu("Test Highlight On")]
    public void TestOn() => SetHighlight(true);

    [ContextMenu("Test Highlight Off")]
    public void TestOff() => SetHighlight(false);

    public void SetHighlight(bool active)
    {
        if (_has_interacted || picture_renderer == null) return;

        // 2. Ensure we have the base color saved
        if (!_color_saved)
        {
            _original_color = picture_renderer.color;
            _color_saved = true;
        }

        // 3. Apply the color
        picture_renderer.color = active ? highlight_color : _original_color;
    }

    public void Interact()
    {
        if (!_has_interacted && player_script != null)
        {
            SetHighlight(false);
            StartCoroutine(ViewPictureSequence());
        }
    }

    private IEnumerator ViewPictureSequence()
    {
        _has_interacted = true;
        if (GameManager.instance != null) GameManager.instance.InvestigatedPicture = true;
        
        HidePopup();
        player_script.CanMove = false;

        float tempo_entrada = 0;
        while (tempo_entrada < 0.5f)
        {
            tempo_entrada += Time.deltaTime;
            if (virtual_camera != null)
                virtual_camera.Lens.OrthographicSize = Mathf.Lerp(_default_size, zoom_size, tempo_entrada / 0.5f);
            yield return null;
        }

        if (picture_canvas_group != null)
        {
            picture_canvas_group.gameObject.SetActive(true);
            float tempo_fade = 0;
            while (tempo_fade < vision_fade_duration)
            {
                tempo_fade += Time.deltaTime;
                picture_canvas_group.alpha = tempo_fade / vision_fade_duration;
                yield return null;
            }

            yield return new WaitForSeconds(vision_stay_duration);

            float tempo_fade_fim = 0;
            while (tempo_fade_fim < vision_fade_duration)
            {
                tempo_fade_fim += Time.deltaTime;
                picture_canvas_group.alpha = 1 - (tempo_fade_fim / vision_fade_duration);
                yield return null;
            }
            picture_canvas_group.gameObject.SetActive(false);
        }

        float tempo_saida = 0;
        while (tempo_saida < 0.5f)
        {
            tempo_saida += Time.deltaTime;
            if (virtual_camera != null)
                virtual_camera.Lens.OrthographicSize = Mathf.Lerp(zoom_size, _default_size, tempo_saida / 0.5f);
            yield return null;
        }

        if (virtual_camera != null) virtual_camera.Lens.OrthographicSize = _default_size;
        player_script.CanMove = true;

        // Check if Poppy has finished exploring everything and trigger the "Aha!" moment!
        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui != null) ui.TriggerMissionCueIfReady();
    }

    public void ShowPopup() { if (!_has_interacted && interaction_popup != null) interaction_popup.SetActive(true); }
    public void HidePopup() { if (interaction_popup != null) interaction_popup.SetActive(false); }
}