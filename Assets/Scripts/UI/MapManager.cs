using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[System.Serializable]
public class MapRegionMapping
{
    [Tooltip("Part of the scene name (e.g., 'Caves' or 'Hills')")]
    public string SceneName;
    public RectTransform RegionMapStart;
    public RectTransform RegionMapEnd;
}

public class MapManager : MonoBehaviour
{
    public static MapManager instance;

    [Header("UI References")]
    public GameObject MapPanel;
    public RectTransform PlayerIcon;

    [Header("Exploration States")]
    public List<string> ExploredRegions = new List<string>();

    [Header("Dynamic Tracking (Default / Hills)")]
    public Transform WorldStart;    
    public Transform WorldEnd;      
    public RectTransform MapStart;  
    public RectTransform MapEnd;    

    [Header("Multi-Scene Map Settings")]
    [Tooltip("Define custom UI Start/End points for different scenes!")]
    public List<MapRegionMapping> RegionMappings = new List<MapRegionMapping>();

    [Header("Clue Map Markers")]
    public Sprite QuestionMarkSprite;
    private List<GameObject> _spawnedClueIcons = new List<GameObject>();

    private Transform _playerTransform;

    private void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
        
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) _playerTransform = playerObj.transform;
    }

    private void Start()
    {
        if (MapPanel != null) MapPanel.SetActive(false);
        if (PlayerIcon != null) PlayerIcon.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current.mKey.wasPressedThisFrame)
        {
            ToggleMap();
        }

        if (MapPanel != null && MapPanel.activeSelf)
        {
            UpdateIconDynamic();
        }
    }

    public void ToggleMap()
    {
        if (MapPanel == null) return;

        bool newState = !MapPanel.activeSelf;
        MapPanel.SetActive(newState);

        if (_playerTransform != null)
        {
            PlayerWalk walk = _playerTransform.GetComponent<PlayerWalk>();
            if (walk != null) walk.CanMove = !newState;
        }

        if (newState)
        {
            UpdateMapVisuals();
            CheckClueIcons();
        }
    }

    private void GetCurrentBounds(out Transform wStart, out Transform wEnd, out RectTransform mStart, out RectTransform mEnd)
    {
        wStart = WorldStart;
        wEnd = WorldEnd;
        mStart = MapStart;
        mEnd = MapEnd;

        string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        
        // Find world bounds dynamically by exact name if they exist in the current scene!
        GameObject dynStart = GameObject.Find("WorldStart");
        if (dynStart != null) wStart = dynStart.transform;
        
        GameObject dynEnd = GameObject.Find("WorldEnd");
        if (dynEnd != null) wEnd = dynEnd.transform;

        // Override UI bounds based on scene name
        foreach (var mapping in RegionMappings)
        {
            if (activeScene.Contains(mapping.SceneName))
            {
                if (mapping.RegionMapStart != null) mStart = mapping.RegionMapStart;
                if (mapping.RegionMapEnd != null) mEnd = mapping.RegionMapEnd;
                break;
            }
        }
    }

    public void CheckClueIcons()
    {
        GetCurrentBounds(out Transform wStart, out Transform wEnd, out RectTransform mStart, out RectTransform mEnd);

        if (wStart == null || wEnd == null || mStart == null || mEnd == null || MapPanel == null) return;

        // Clear old spawned icons
        foreach (GameObject icon in _spawnedClueIcons)
        {
            if (icon != null) Destroy(icon);
        }
        _spawnedClueIcons.Clear();

        if (QuestionMarkSprite == null) return;

        // Find all clues currently in the scene
        ClueInteraction[] clues = Object.FindObjectsByType<ClueInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        float totalWorldDistX = wEnd.position.x - wStart.position.x;
        float totalWorldDistY = wEnd.position.y - wStart.position.y;

        foreach (ClueInteraction clue in clues)
        {
            // Only show question mark if the clue HAS NOT been found yet
            if (PlayerPrefs.GetInt("ClueFound_" + clue.ClueID, 0) == 0)
            {
                float pctX = totalWorldDistX != 0 ? Mathf.Clamp01((clue.transform.position.x - wStart.position.x) / totalWorldDistX) : 0;
                float pctY = totalWorldDistY != 0 ? Mathf.Clamp01((clue.transform.position.y - wStart.position.y) / totalWorldDistY) : pctX;

                // Create Question Mark Icon UI
                GameObject qmObj = new GameObject("QuestionMark_" + clue.ClueID);
                qmObj.transform.SetParent(MapPanel.transform, false);
                
                UnityEngine.UI.Image img = qmObj.AddComponent<UnityEngine.UI.Image>();
                img.sprite = QuestionMarkSprite;
                img.preserveAspect = true;

                RectTransform rt = qmObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(40, 40); // Size of the question mark icon
                
                // Use World Space position mapped in full 2D!
                Vector3 newMapPos = new Vector3(
                    Mathf.Lerp(mStart.position.x, mEnd.position.x, pctX),
                    Mathf.Lerp(mStart.position.y, mEnd.position.y, pctY),
                    mStart.position.z
                );
                qmObj.transform.position = newMapPos;
                
                // Float it slightly above the line locally
                rt.anchoredPosition += new Vector2(0, 20f); 

                _spawnedClueIcons.Add(qmObj);
            }
        }
    }

    private void UpdateIconDynamic()
    {
        GetCurrentBounds(out Transform wStart, out Transform wEnd, out RectTransform mStart, out RectTransform mEnd);

        if (wStart == null || wEnd == null || mStart == null || mEnd == null || PlayerIcon == null || _playerTransform == null) return;

        // 1. Calculate how far Poppy is through the level on BOTH axes (0 to 1)
        float totalWorldDistX = wEnd.position.x - wStart.position.x;
        float totalWorldDistY = wEnd.position.y - wStart.position.y;

        float pctX = totalWorldDistX != 0 ? Mathf.Clamp01((_playerTransform.position.x - wStart.position.x) / totalWorldDistX) : 0;
        
        // If the user didn't set a height for the world bounds, fallback to old X-only lerp
        float pctY = totalWorldDistY != 0 ? Mathf.Clamp01((_playerTransform.position.y - wStart.position.y) / totalWorldDistY) : pctX;

        // 2. Map that percentage to the UI positions using FULL 2D WORLD space!
        Vector3 newMapPos = new Vector3(
            Mathf.Lerp(mStart.position.x, mEnd.position.x, pctX),
            Mathf.Lerp(mStart.position.y, mEnd.position.y, pctY),
            mStart.position.z
        );

        // 3. Update Icon position
        PlayerIcon.position = newMapPos;
    }

    public void DiscoverRegion(string regionName)
    {
        if (!ExploredRegions.Contains(regionName))
        {
            ExploredRegions.Add(regionName);
            Debug.Log("Map: New region discovered: " + regionName);
        }
    }

    private void UpdateMapVisuals()
    {
        if (MapPanel == null) return;

        foreach (Transform child in MapPanel.transform)
        {
            if (child.name.EndsWith("_Image"))
            {
                child.gameObject.SetActive(true);
                continue;
            }

            if (child.name.ToLower().Contains("bg") || child.name.ToLower().Contains("background")) continue;

            if (ExploredRegions.Contains(child.name))
            {
                child.gameObject.SetActive(false);
            }
            else
            {
                child.gameObject.SetActive(true);
            }
        }
    }
}
