using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class WaypointUIManager : MonoBehaviour
{
    [Header("Style Settings")]
    [Tooltip("Plug in a Waypoint Style asset here to globally customize the UI.")]
    public WaypointStyle Style;

    private GameObject _menuContainer;
    private Image _bgImage;
    private TextMeshProUGUI _titleText;
    private Image _closeBg;
    private TextMeshProUGUI _closeText;

    private void Start()
    {
        // Ensure EventSystem exists for UI clicks to work
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        BuildUI();
    }

    private void BuildUI()
    {
        // 1. Create Canvas
        GameObject canvasGO = new GameObject("WaypointCanvas");
        canvasGO.transform.SetParent(this.transform);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        canvasGO.AddComponent<GraphicRaycaster>();

        // 2. Create Background Panel
        _menuContainer = new GameObject("MenuContainer");
        _menuContainer.transform.SetParent(canvasGO.transform, false);
        _bgImage = _menuContainer.AddComponent<Image>();
        RectTransform bgRt = _bgImage.rectTransform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        // 3. Title
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(_menuContainer.transform, false);
        _titleText = titleGO.AddComponent<TextMeshProUGUI>();
        _titleText.text = "Fast Travel";
        _titleText.fontSize = 40;
        _titleText.alignment = TextAlignmentOptions.Center;
        RectTransform titleRt = _titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0.3f, 0.85f);
        titleRt.anchorMax = new Vector2(0.7f, 0.95f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;

        // Close Button
        GameObject closeGO = new GameObject("CloseButton");
        closeGO.transform.SetParent(_menuContainer.transform, false);
        _closeBg = closeGO.AddComponent<Image>();
        Button closeBtn = closeGO.AddComponent<Button>();
        closeBtn.onClick.AddListener(HideMenu);
        RectTransform closeRt = _closeBg.rectTransform;
        closeRt.anchorMin = new Vector2(0.85f, 0.85f);
        closeRt.anchorMax = new Vector2(0.95f, 0.95f);
        closeRt.offsetMin = Vector2.zero;
        closeRt.offsetMax = Vector2.zero;

        GameObject closeTextGO = new GameObject("CloseText");
        closeTextGO.transform.SetParent(closeGO.transform, false);
        _closeText = closeTextGO.AddComponent<TextMeshProUGUI>();
        _closeText.fontSize = 30;
        _closeText.alignment = TextAlignmentOptions.Center;
        RectTransform closeTextRt = _closeText.rectTransform;
        closeTextRt.anchorMin = Vector2.zero;
        closeTextRt.anchorMax = Vector2.one;
        closeTextRt.offsetMin = Vector2.zero;
        closeTextRt.offsetMax = Vector2.zero;

        // 4. Scroll View Area for Buttons
        GameObject contentGO = new GameObject("ButtonContent");
        contentGO.transform.SetParent(_menuContainer.transform, false);
        RectTransform contentRt = contentGO.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0.3f, 0.2f);
        contentRt.anchorMax = new Vector2(0.7f, 0.8f);
        contentRt.offsetMin = Vector2.zero;
        contentRt.offsetMax = Vector2.zero;
        
        VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlHeight = false;
        vlg.childControlWidth = false;

        _menuContainer.SetActive(false);
    }

    private void ApplyStyle()
    {
        // Safe Defaults
        Color bgColor = new Color(0, 0, 0, 0.8f);
        Color titleColor = Color.white;
        Color closeBtnColor = new Color(0.8f, 0.2f, 0.2f, 1f);
        TMP_FontAsset font = null;
        Sprite closeSprite = null;

        if (Style != null)
        {
            bgColor = Style.BackgroundColor;
            titleColor = Style.TitleColor;
            closeBtnColor = Style.CloseButtonColor;
            font = Style.CustomFont;
            closeSprite = Style.CloseIcon;
        }

        GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");
        if (gc != null) 
        {
            if (gc.MainUIFont != null) font = gc.MainUIFont;
            bgColor = gc.WaypointBackgroundColor;
            titleColor = gc.WaypointTitleColor;
            closeBtnColor = gc.WaypointCloseButtonColor;
            if (gc.WaypointCloseIcon != null) closeSprite = gc.WaypointCloseIcon;
        }

        _bgImage.color = bgColor;
        
        _titleText.color = titleColor;
        if (font != null) _titleText.font = font;

        _closeBg.color = closeBtnColor;
        if (closeSprite != null) _closeBg.sprite = closeSprite;

        _closeText.text = (closeSprite != null) ? "" : "X";
        _closeText.color = Color.white;
        if (font != null) _closeText.font = font;
    }

    public void ShowMenu()
    {
        if (GameManager.instance == null) return;
        
        // Apply the style every time we open so it updates live without restarting!
        ApplyStyle();

        // Lock player if present
        PlayerWalk walk = Object.FindFirstObjectByType<PlayerWalk>();
        if (walk != null) walk.CanMove = false;

        _menuContainer.SetActive(true);

        // Clear old buttons
        Transform contentTransform = _menuContainer.transform.Find("ButtonContent");
        foreach (Transform child in contentTransform)
        {
            Destroy(child.gameObject);
        }

        // Generate new buttons
        int count = 0;
        foreach (string cpID in GameManager.instance.UnlockedCheckpoints)
        {
            string displayName = GameManager.instance.CheckpointDisplayNames.ContainsKey(cpID) ? GameManager.instance.CheckpointDisplayNames[cpID] : cpID;
            string sceneName = GameManager.instance.CheckpointSceneNames.ContainsKey(cpID) ? GameManager.instance.CheckpointSceneNames[cpID] : "";

            if (string.IsNullOrEmpty(sceneName)) continue;

            CreateButton(contentTransform, cpID, displayName, sceneName);
            count++;
        }

        if (count == 0)
        {
            GameObject noDataGO = new GameObject("NoDataText");
            noDataGO.transform.SetParent(contentTransform, false);
            TextMeshProUGUI tmp = noDataGO.AddComponent<TextMeshProUGUI>();
            tmp.text = "No checkpoints unlocked yet!";
            tmp.fontSize = 24;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            RectTransform rt = tmp.rectTransform;
            rt.sizeDelta = new Vector2(400, 50);
        }
    }

    private void CreateButton(Transform parent, string id, string displayName, string sceneName)
    {
        GameObject btnGO = new GameObject("Btn_" + id);
        btnGO.transform.SetParent(parent, false);
        Image bg = btnGO.AddComponent<Image>();
        
        GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");
        
        if (gc != null && gc.WaypointButtonSprite != null) bg.sprite = gc.WaypointButtonSprite;
        else if (Style != null && Style.ButtonSprite != null) bg.sprite = Style.ButtonSprite;
        
        if (gc != null) bg.color = gc.WaypointButtonDefaultColor;
        else if (Style != null) bg.color = Style.ButtonDefaultColor;
        
        Button btn = btnGO.AddComponent<Button>();
        
        RectTransform rt = bg.rectTransform;
        rt.sizeDelta = new Vector2(400, 60);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        
        // Show indicator if this is where we currently are
        if (GameManager.instance != null && GameManager.instance.CurrentCheckpointID == id)
        {
            tmp.text = $"> {displayName} <";
            if (gc != null) bg.color = gc.WaypointButtonCurrentColor;
            else if (Style != null) bg.color = Style.ButtonCurrentColor;
        }
        else
        {
            tmp.text = displayName;
        }

        if (gc != null && gc.MainUIFont != null) tmp.font = gc.MainUIFont;
        else if (Style != null && Style.CustomFont != null) tmp.font = Style.CustomFont;
        tmp.fontSize = 24;
        
        if (gc != null) tmp.color = gc.WaypointButtonTextColor;
        else if (Style != null) tmp.color = Style.ButtonTextColor;
        tmp.alignment = TextAlignmentOptions.Center;
        RectTransform trt = tmp.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        btn.onClick.AddListener(() => OnWaypointClicked(id, sceneName));
    }

    public void HideMenu()
    {
        _menuContainer.SetActive(false);
        PlayerWalk walk = Object.FindFirstObjectByType<PlayerWalk>();
        if (walk != null) walk.CanMove = true;
    }

    private void OnWaypointClicked(string id, string sceneName)
    {
        _menuContainer.SetActive(false);
        StartCoroutine(TeleportSequence(id, sceneName));
    }

    private IEnumerator TeleportSequence(string id, string sceneName)
    {
        if (GameManager.instance != null)
        {
            GameManager.instance.CurrentCheckpointID = id;
            GameManager.instance.CurrentCheckpointScene = sceneName;
            GameManager.instance.SpawnAtCheckpoint = true;

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (activeScene == "CheckpointInside" || activeScene == "Dog_House")
            {
                GameManager.instance.SaveStash();
            }
        }

        // Allow the player to carry their item with them when fast traveling
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null && player.GetHeldObject() != null)
        {
            GameObject held = player.GetHeldObject();
            held.transform.SetParent(null);
            DontDestroyOnLoad(held);
            if (GameManager.instance != null) GameManager.instance.CarriedItem = held;
        }

        // Create Fade
        Canvas fadeCanvas = new GameObject("FadeCanvas").AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 1000;
        
        Image blackScreen = new GameObject("BlackScreen").AddComponent<Image>();
        blackScreen.transform.SetParent(fadeCanvas.transform, false);
        RectTransform rt = blackScreen.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        blackScreen.color = new Color(0, 0, 0, 0);

        float timer = 0;
        float duration = 0.5f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            blackScreen.color = new Color(0, 0, 0, timer / duration);
            yield return null;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
}
