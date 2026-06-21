using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class StashedItem
{
    public string PrefabName;
    public Vector3 Position;
}

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Player Stats")]
    public int vida = 3;
    public float fome = 100f;
    public float fome_maxima = 100f;
    public float taxa_fome = 1.0f;
    public int biscoitos = 0;
    
    [Header("Progression Stats")]
    public bool InvestigatedPicture = false;
    public bool InvestigatedBlanket = false;
    public bool InvestigatedSpilledDrink = false;
    public bool MotherRescued = false;
    public bool HasCompletedTutorial = false;

    [Header("Traversal Stats")]
    public bool SpawnAtCheckpoint = false;
    private bool _checkpointTeleportHandled = false;

    // Set when using an ENTRY mole hole (surface → cave)
    public bool SpawnAtMoleHole = false;
    [HideInInspector] public string TargetMoleHoleID = "";
    [HideInInspector] public Vector3 MoleHoleReturnPosition;
    private bool _teleportHandled = false; // Guard against OnSceneLoaded firing twice

    [HideInInspector] public bool ReturningToHouse = false;

    [Header("Checkpoint System")]
    public string CurrentCheckpointID = "";
    public string CurrentCheckpointScene = "";
    public List<string> UnlockedCheckpoints = new List<string>();
    
    // Quick dictionary to get display names for the fast travel UI
    public System.Collections.Generic.Dictionary<string, string> CheckpointDisplayNames = new System.Collections.Generic.Dictionary<string, string>();
    public System.Collections.Generic.Dictionary<string, string> CheckpointSceneNames = new System.Collections.Generic.Dictionary<string, string>();

    [Header("Stash System")]
    public List<GameObject> ItemPrefabs = new List<GameObject>();
    public List<StashedItem> DogHouseStash = new List<StashedItem>();
    
    [HideInInspector]
    public GameObject CarriedItem;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            LoadGame(); // Load unlocked checkpoints on startup
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private float timer_dano_fome = 0f;

    private void Update()
    {
        if (fome > 0)
        {
            fome -= taxa_fome * Time.deltaTime;
            timer_dano_fome = 0f;
        }
        else
        {
            fome = 0;
            if (vida > 0)
            {
                timer_dano_fome += Time.deltaTime;
                if (timer_dano_fome >= 3.0f) // Takes 1 damage every 3 seconds of starvation
                {
                    vida--;
                    timer_dano_fome = 0f;
                    Debug.Log($"GameManager: Poppy took starvation damage! Hearts remaining: {vida}");
                    
                    GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                    if (playerObj != null)
                    {
                        PlayerWalk walk = playerObj.GetComponent<PlayerWalk>();
                        if (walk != null) walk.TriggerDamageEffect();
                    }
                    
                    if (vida <= 0) 
                    {
                        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                        else RespawnPlayer();
                    }
                }
            }
        }
    }

    public void RespawnPlayer()
    {
        vida = 3;
        fome = fome_maxima;

        PlayerWalk[] allPlayers = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var playerWalk in allPlayers)
        {
            Rigidbody2D rb = playerWalk.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        if (!string.IsNullOrEmpty(CurrentCheckpointScene))
        {
            Debug.Log($"GameManager: Poppy died. Respawning at Checkpoint [{CurrentCheckpointID}] in scene {CurrentCheckpointScene}!");
            SpawnAtCheckpoint = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(CurrentCheckpointScene);
        }
        else
        {
            // Fallback if no checkpoint was ever saved
            GameObject spawnPoint = GameObject.Find("Checkpoint");
            if (spawnPoint == null) spawnPoint = GameObject.Find("DogBed");

            if (spawnPoint != null)
            {
                Debug.Log($"GameManager: Poppy died. Respawning locally at {spawnPoint.name}!");
                foreach (var walk in allPlayers)
                {
                    walk.transform.position = spawnPoint.transform.position;
                }
            }
            else
            {
                if (allPlayers.Length > 0)
                {
                    foreach (var walk in allPlayers)
                    {
                        walk.transform.position = walk._initialSpawnPosition;
                    }
                }
                else
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                }
            }
        }
    }

    public void Comer(float quantidade)
    {
        fome += quantidade;
        if (fome > fome_maxima) fome = fome_maxima;
    }

    private IEnumerator TeleportToCheckpointNextFrame()
    {
        yield return null; // Wait for Start() methods
        yield return new WaitForFixedUpdate(); // Wait for physics engine to initialize
        
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) { _checkpointTeleportHandled = false; yield break; }

        bool found = false;
        CheckpointInteraction[] checkpoints = Object.FindObjectsByType<CheckpointInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        
        foreach (var cp in checkpoints)
        {
            if (cp.CheckpointID == CurrentCheckpointID)
            {
                Vector3 spawnPos = cp.transform.position + new Vector3(0, -1.0f, 0); // Spawn slightly below the doghouse
                               PlayerWalk[] pWalks = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (pWalks.Length == 0)
                {
                    Debug.LogError("GameManager: Could not find any PlayerWalk component!");
                    yield break;
                }
                
                foreach (var pw in pWalks)
                {
                    GameObject pObj = pw.gameObject;
                    Rigidbody2D rb = pw.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        rb.bodyType = RigidbodyType2D.Kinematic;
                        rb.linearVelocity = Vector2.zero;
                        rb.position = spawnPos;
                    }
                    pObj.transform.position = spawnPos;
                    
                    if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;
                }
                
                if (Camera.main != null)
                {
                    Camera.main.transform.position = new Vector3(spawnPos.x, spawnPos.y, Camera.main.transform.position.z);
                }
                Debug.Log($"GameManager: Transported Poppy to Checkpoint [{CurrentCheckpointID}] at EXACT POS: {spawnPos}.");
                found = true;
                break;
            }
        }

        if (!found)
        {
            Debug.LogWarning($"GameManager: Could not find checkpoint with ID [{CurrentCheckpointID}] in this scene! Ensure IDs match exactly.");
            // Fallback to local 'Checkpoint' object
            GameObject spawnPoint = GameObject.Find("Checkpoint");
            if (spawnPoint != null) 
            {
                PlayerWalk[] allPW = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var pw in allPW)
                {
                    GameObject pObj = pw.gameObject;
                    Rigidbody2D rb = pObj.GetComponent<Rigidbody2D>();
                    if (rb != null) 
                    {
                        rb.bodyType = RigidbodyType2D.Kinematic;
                        rb.position = spawnPoint.transform.position;
                    }
                    pObj.transform.position = spawnPoint.transform.position;
                    if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;
                }
            }
        }

        PlayerWalk[] finalPlayers = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var walk in finalPlayers)
        {
            walk.CanMove = true;
        }

        _checkpointTeleportHandled = false;
    }

    private IEnumerator TeleportToMoleHoleNextFrame(string targetHoleID, Vector3 fallbackPosition)
    {
        // Wait one frame so all Start() methods in the new scene have run first
        yield return null;
        yield return new WaitForFixedUpdate();

        PlayerWalk[] allPlayers = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (allPlayers.Length == 0) { _teleportHandled = false; yield break; }

        bool teleported = false;
        Vector3 finalSpawnPos = fallbackPosition;

        // If a target hole ID is set, find that hole object in the new scene and spawn there
        if (!string.IsNullOrEmpty(targetHoleID))
        {
            MoleHoleInteraction[] holes = Object.FindObjectsByType<MoleHoleInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MoleHoleInteraction hole in holes)
            {
                if (hole.HoleID == targetHoleID)
                {
                    finalSpawnPos = hole.transform.position;
                    teleported = true;
                    Debug.Log($"GameManager: Popped Poppy out of hole [{targetHoleID}] at {finalSpawnPos}");
                    break;
                }
            }
            if (!teleported)
                Debug.LogWarning($"GameManager: Could not find hole [{targetHoleID}]! Falling back to saved position.");
        }
        else
        {
            Debug.Log($"GameManager: Returned Poppy to saved surface position {finalSpawnPos}");
        }

        foreach (var pw in allPlayers)
        {
            GameObject pObj = pw.gameObject;
            Rigidbody2D rb = pObj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = Vector2.zero;
                rb.position = finalSpawnPos;
            }
            pObj.transform.position = finalSpawnPos;
            if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;

            pw.CanMove = true;
        }

        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(finalSpawnPos.x, finalSpawnPos.y, Camera.main.transform.position.z);
        }

        // Reset the guard so it's ready for the next mole hole use
        _teleportHandled = false;
    }

    private IEnumerator TeleportToHouseDoorNextFrame()
    {
        yield return null;
        yield return new WaitForFixedUpdate();

        DoorTrigger door = Object.FindFirstObjectByType<DoorTrigger>();
        if (door != null)
        {
            PlayerWalk[] allPlayers = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var pw in allPlayers)
            {
                GameObject pObj = pw.gameObject;
                Rigidbody2D rb = pObj.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.linearVelocity = Vector2.zero;
                    rb.position = door.transform.position;
                }
                pObj.transform.position = door.transform.position;
                if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;
            }

            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(door.transform.position.x, door.transform.position.y, Camera.main.transform.position.z);
            }
            Debug.Log("GameManager: Teleported Poppy to the House door!");
        }
    }

    public void SaveStash()
    {
        DogHouseStash.Clear();
        foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            // Safety check: Stashed items must be interactable to prevent saving random props
            if (go.GetComponent<Interactable>() == null) continue;

            string goName = go.name.ToLower();
            GameObject matchedPrefab = null;

            foreach (GameObject prefab in ItemPrefabs)
            {
                if (prefab == null) continue;
                string pName = prefab.name.ToLower();
                
                // 1. Direct Exact Match
                if (goName == pName || goName == pName + "(clone)" || goName.StartsWith(pName + " ")) 
                {
                    matchedPrefab = prefab;
                    break;
                }
                
                // 2. Loose Contains check (only if it doesn't accidentally match poison)
                if ((goName.Contains(pName) || pName.Contains(goName)) && !goName.Contains("poison")) 
                {
                    matchedPrefab = prefab;
                    break;
                }
                
                // 3. Bilingual alias matching
                if ((pName.Contains("fish") || pName.Contains("peixe")) && (goName.Contains("fish") || goName.Contains("peixe"))) matchedPrefab = prefab;
                if ((pName.Contains("cheese") || pName.Contains("queijo")) && (goName.Contains("cheese") || goName.Contains("queijo"))) matchedPrefab = prefab;
                if ((pName.Contains("mushroom") || pName.Contains("cogumelo")) && (goName.Contains("mushroom") || goName.Contains("cogumelo")) && !goName.Contains("poison")) matchedPrefab = prefab;

                if (matchedPrefab != null) break;
            }

            if (matchedPrefab != null)
            {
                DogHouseStash.Add(new StashedItem { PrefabName = matchedPrefab.name, Position = go.transform.position });
            }
        }
        Debug.Log($"GameManager: Saved {DogHouseStash.Count} items to the Stash!");
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (ReturningToHouse && scene.name == "House")
        {
            ReturningToHouse = false;
            StartCoroutine(TeleportToHouseDoorNextFrame());
        }

        // Bulletproof: Whenever ANY scene loads, make absolutely sure all Poppys are unfrozen!
        PlayerWalk[] allPlayers = Object.FindObjectsByType<PlayerWalk>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var pw in allPlayers)
        {
            pw.CanMove = true;
        }

        // 1. Respawn at Checkpoint if returning from inside or respawning
        if (SpawnAtCheckpoint && !_checkpointTeleportHandled && scene.name != "CheckpointInside")
        {
            _checkpointTeleportHandled = true;
            SpawnAtCheckpoint = false;
            StartCoroutine(TeleportToCheckpointNextFrame());
        }

        // 1.5 Mole Hole teleport — guarded against double-firing
        if (SpawnAtMoleHole && !_teleportHandled)
        {
            _teleportHandled = true; // Block any second OnSceneLoaded call for this same load
            string holeID = TargetMoleHoleID;
            Vector3 returnPos = MoleHoleReturnPosition;
            SpawnAtMoleHole = false;
            TargetMoleHoleID = "";
            StartCoroutine(TeleportToMoleHoleNextFrame(holeID, returnPos));
        }

        // 2. Re-attach carried item to player (ONLY when entering the checkpoint)
        if (CarriedItem != null)
        {
            // ALWAYS move out of DontDestroyOnLoad to prevent Ghost Fish bugs
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(CarriedItem, scene);

            PlayerWalk walk = Object.FindFirstObjectByType<PlayerWalk>();
            if (walk != null) 
            {
                walk.PickUp(CarriedItem);
                Debug.Log("GameManager: Successfully attached CarriedItem to Poppy.");
            }
            else
            {
                Debug.LogWarning("GameManager: Poppy not found in scene! Item dropped.");
                Rigidbody2D rb = CarriedItem.GetComponent<Rigidbody2D>();
                if (rb != null) { rb.simulated = true; rb.gravityScale = 1f; }
            }
            
            CarriedItem = null;
        }

        // 3. Spawn the stash if we entered the Dog House OR the Checkpoint storage
        if (scene.name == "Dog_House")
        {
            if (PlayerPrefs.GetInt("DogHouseTutorialDone", 0) == 0)
            {
                GameObject tutorialObj = new GameObject("DogHouseTutorial");
                tutorialObj.AddComponent<DogHouseTutorial>();
            }
        }

        if (scene.name == "Dog_House" || scene.name == "CheckpointInside")
        {
            foreach (StashedItem item in DogHouseStash)
            {
                GameObject prefab = ItemPrefabs.Find(p => p.name == item.PrefabName);
                if (prefab != null)
                {
                    GameObject spawned = Instantiate(prefab, item.Position, Quaternion.identity);
                    spawned.name = prefab.name; 
                    
                    // Force the item to behave like it's dropped (so it doesn't swim away or move)
                    FishInteraction fish = spawned.GetComponent<FishInteraction>();
                    if (fish != null)
                    {
                        fish.enabled = false;
                        if (fish.DeadFishSprite != null && spawned.GetComponent<SpriteRenderer>() != null)
                            spawned.GetComponent<SpriteRenderer>().sprite = fish.DeadFishSprite;
                    }

                    // Ensure it has a Rigidbody and proper collision so it stays on the floor
                    Rigidbody2D rb = spawned.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        rb.simulated = true;
                        rb.gravityScale = 1f;
                    }

                    Collider2D col = spawned.GetComponent<Collider2D>();
                    if (col != null) col.isTrigger = false;
                }
            }
            Debug.Log($"GameManager: Spawned {DogHouseStash.Count} stashed items in {scene.name}.");
        }
    }
    // --- SAVING & LOADING ---
    public void RegisterCheckpoint(string id, string sceneName, string displayName)
    {
        CurrentCheckpointID = id;
        CurrentCheckpointScene = sceneName;
        if (!UnlockedCheckpoints.Contains(id))
        {
            UnlockedCheckpoints.Add(id);
        }
        CheckpointDisplayNames[id] = displayName;
        CheckpointSceneNames[id] = sceneName;
        SaveGame();
    }

    public void SaveGame()
    {
        PlayerPrefs.SetString("CurrentCheckpointID", CurrentCheckpointID);
        PlayerPrefs.SetString("CurrentCheckpointScene", CurrentCheckpointScene);
        
        string unlockedString = string.Join(",", UnlockedCheckpoints);
        PlayerPrefs.SetString("UnlockedCheckpoints", unlockedString);

        // Save display names and scene names too (so fast travel menu can show them even after restart)
        foreach (var kvp in CheckpointDisplayNames)
        {
            PlayerPrefs.SetString("CPName_" + kvp.Key, kvp.Value);
        }
        foreach (var kvp in CheckpointSceneNames)
        {
            PlayerPrefs.SetString("CPScene_" + kvp.Key, kvp.Value);
        }

        PlayerPrefs.SetInt("Vida", vida);
        PlayerPrefs.SetFloat("Fome", fome);
        PlayerPrefs.SetInt("Biscoitos", biscoitos);
        PlayerPrefs.SetInt("MotherRescued", MotherRescued ? 1 : 0);
        PlayerPrefs.SetInt("HasCompletedTutorial", HasCompletedTutorial ? 1 : 0);
        
        PlayerPrefs.Save();
        Debug.Log("GameManager: Progress saved successfully!");
    }

    public void LoadGame()
    {
        CurrentCheckpointID = PlayerPrefs.GetString("CurrentCheckpointID", "");
        CurrentCheckpointScene = PlayerPrefs.GetString("CurrentCheckpointScene", "");

        string unlockedString = PlayerPrefs.GetString("UnlockedCheckpoints", "");
        if (!string.IsNullOrEmpty(unlockedString))
        {
            UnlockedCheckpoints = new List<string>(unlockedString.Split(','));
            foreach (string id in UnlockedCheckpoints)
            {
                if (PlayerPrefs.HasKey("CPName_" + id))
                {
                    CheckpointDisplayNames[id] = PlayerPrefs.GetString("CPName_" + id);
                }
                if (PlayerPrefs.HasKey("CPScene_" + id))
                {
                    CheckpointSceneNames[id] = PlayerPrefs.GetString("CPScene_" + id);
                }
            }
        }

        if (PlayerPrefs.HasKey("Vida")) vida = PlayerPrefs.GetInt("Vida", 3);
        if (PlayerPrefs.HasKey("Fome")) fome = PlayerPrefs.GetFloat("Fome", fome_maxima);
        if (PlayerPrefs.HasKey("Biscoitos")) biscoitos = PlayerPrefs.GetInt("Biscoitos", 0);
        if (PlayerPrefs.HasKey("MotherRescued")) MotherRescued = PlayerPrefs.GetInt("MotherRescued", 0) == 1;
        if (PlayerPrefs.HasKey("HasCompletedTutorial")) HasCompletedTutorial = PlayerPrefs.GetInt("HasCompletedTutorial", 0) == 1;
    }
}