using UnityEngine;
using System.Collections;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    private static DialogueManager _instance;
    public static DialogueManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<DialogueManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("DialogueManager");
                    _instance = go.AddComponent<DialogueManager>();
                }
            }
            return _instance;
        }
    }

    public bool IsPlaying { get; private set; }

    private Canvas _dialogueCanvas;
    private UnityEngine.UI.Image _bgImage;
    private TextMeshProUGUI _dialogueText;
    private TextMeshProUGUI _namePlateText;
    private AudioSource _audioSource;
    private DialogueSettings _fallbackSettings;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        
        _audioSource = gameObject.AddComponent<AudioSource>();
        BuildCanvas();
    }

    private void BuildCanvas()
    {
        _dialogueCanvas = gameObject.AddComponent<Canvas>();
        _dialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _dialogueCanvas.sortingOrder = 500;
        gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        GameObject bgGO = new GameObject("DialogueBG");
        bgGO.transform.SetParent(this.transform, false);
        _bgImage = bgGO.AddComponent<UnityEngine.UI.Image>();
        RectTransform bgRect = _bgImage.rectTransform;
        bgRect.anchorMin = new Vector2(0f, 0f);
        bgRect.anchorMax = new Vector2(1f, 0.22f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Name plate
        GameObject namePlateGO = new GameObject("NamePlateText");
        namePlateGO.transform.SetParent(bgGO.transform, false);
        _namePlateText = namePlateGO.AddComponent<TextMeshProUGUI>();
        _namePlateText.fontSize = 32;
        _namePlateText.alignment = TextAlignmentOptions.TopLeft;
        _namePlateText.fontStyle = FontStyles.Bold;
        _namePlateText.textWrappingMode = TextWrappingModes.NoWrap;
        
        RectTransform nameRect = _namePlateText.rectTransform;
        nameRect.anchorMin = new Vector2(0.05f, 0.7f);
        nameRect.anchorMax = new Vector2(0.95f, 0.95f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        // Main dialogue text
        GameObject textGO = new GameObject("DialogueText");
        textGO.transform.SetParent(bgGO.transform, false);
        _dialogueText = textGO.AddComponent<TextMeshProUGUI>();
        _dialogueText.fontSize = 28;
        _dialogueText.alignment = TextAlignmentOptions.TopLeft;
        _dialogueText.fontStyle = FontStyles.Normal;
        _dialogueText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform textRect = _dialogueText.rectTransform;
        textRect.anchorMin = new Vector2(0.05f, 0.1f);
        textRect.anchorMax = new Vector2(0.95f, 0.65f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        _dialogueCanvas.gameObject.SetActive(false);
    }

    public IEnumerator PlayDialogueSequence(DialogueLine[] lines, DialogueSettings settings, GameObject player)
    {
        if (IsPlaying) yield break;
        IsPlaying = true;

        if (settings == null)
        {
            if (_fallbackSettings == null)
            {
                _fallbackSettings = ScriptableObject.CreateInstance<DialogueSettings>();
            }
            settings = _fallbackSettings;
        }

        if (lines == null || lines.Length == 0)
        {
            IsPlaying = false;
            yield break;
        }

        PlayerWalk walk = null;
        if (player != null)
        {
            walk = player.GetComponent<PlayerWalk>();
            if (walk != null) walk.CanMove = false;
            
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            
            Animator anim = player.GetComponent<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }

        _dialogueCanvas.gameObject.SetActive(true);

        GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");
        TMP_FontAsset fontToUse = (gc != null && gc.DialogueFont != null) ? gc.DialogueFont : settings.CustomFont;

        _bgImage.color = (gc != null) ? gc.DialogueBackgroundColor : settings.BackgroundColor;
        _dialogueText.color = (gc != null) ? gc.DialogueTextColor : settings.TextColor;
        _namePlateText.color = (gc != null) ? gc.DialogueNamePlateColor : settings.NamePlateColor;

        if (fontToUse != null) 
        {
            _dialogueText.font = fontToUse;
            _namePlateText.font = fontToUse;
        }

        float typeSpeed = (gc != null && gc.TypewriterSpeed > 0) ? gc.TypewriterSpeed : settings.TypewriterSpeed;
        float waitSpeed = (gc != null && gc.SecondsPerLine > 0) ? gc.SecondsPerLine : settings.SecondsPerLine;
        AudioClip soundToUse = (gc != null && gc.DialogueSound != null) ? gc.DialogueSound : settings.DialogueSound;

        foreach (DialogueLine line in lines)
        {
            if (!string.IsNullOrEmpty(line.SpeakerName))
            {
                _namePlateText.gameObject.SetActive(true);
                _namePlateText.text = line.SpeakerName;
            }
            else
            {
                _namePlateText.gameObject.SetActive(false);
            }

            _dialogueText.text = "";

            // Typewriter effect
            foreach (char letter in line.Text.ToCharArray())
            {
                _dialogueText.text += letter;
                if (soundToUse != null && char.IsLetterOrDigit(letter))
                {
                    _audioSource.PlayOneShot(soundToUse);
                }
                yield return new WaitForSeconds(typeSpeed);
            }

            // Wait after typing
            yield return new WaitForSeconds(waitSpeed);
        }

        _dialogueCanvas.gameObject.SetActive(false);
        if (walk != null) walk.CanMove = true;

        IsPlaying = false;
    }
}
