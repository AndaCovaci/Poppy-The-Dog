using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MoleHoleInteraction : MonoBehaviour
{
    [Header("Scene Transition")]
    public string TargetScene = "Cave_Surface";
    [Tooltip("Check this on the CAVE hole that exits back to the surface. Leave unchecked on surface holes that go INTO the cave.")]
    public bool IsExitHole = false;
    [Tooltip("The unique ID of this mole hole (e.g., 'SurfaceHole1')")]
    public string HoleID = "";
    
    [Tooltip("The ID of the mole hole you want to pop out of in the Target Scene (e.g., 'CaveHole1')")]
    public string TargetHoleID = "";
    
    [Header("Animation Settings")]
    public bool PlayDigAnimation = true;
    public float DigDuration = 2.0f;
    public float FadeDuration = 0.5f;
    public GameObject DigParticles;
    public AudioClip DigSound;

    public GameObject InteractionPopup;
    private bool _isDigging = false;
    private bool _playerInside = false;
    private PlayerWalk _player;

    private void Start()
    {
        if (InteractionPopup != null) InteractionPopup.SetActive(false);
    }

    private void Update()
    {
        if (_playerInside && !_isDigging && Keyboard.current.eKey.wasPressedThisFrame)
        {
            StartCoroutine(DigAndLoadScene());
        }
    }

    private IEnumerator DigAndLoadScene()
    {
        _isDigging = true;
        if (InteractionPopup != null) InteractionPopup.SetActive(false);

        if (GameManager.instance != null)
        {
            if (!IsExitHole)
            {
                // ENTRY hole (surface → cave):
                // Save Poppy's exact surface position as a fallback,
                // and set the target cave hole ID to find in the next scene.
                GameManager.instance.MoleHoleReturnPosition = _player.transform.position;
                GameManager.instance.TargetMoleHoleID = TargetHoleID;
            }
            else
            {
                // EXIT hole (cave → surface):
                // Use TargetHoleID to find the specific surface hole to emerge from.
                // MoleHoleReturnPosition (saved when entering) is used as fallback if ID is blank.
                GameManager.instance.TargetMoleHoleID = TargetHoleID;
            }
            GameManager.instance.SpawnAtMoleHole = true;
        }

        // 1. Play Dig Animation & Save Carried Item
        _player.CanMove = false;
        
        // --- ITEM CARRY FIX ---
        if (_player.GetHeldObject() != null)
        {
            GameObject held = _player.GetHeldObject();
            held.transform.SetParent(null);
            DontDestroyOnLoad(held);
            if (GameManager.instance != null) GameManager.instance.CarriedItem = held;
        }
        // ----------------------
        
        Rigidbody2D rb = _player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        
        if (PlayDigAnimation)
        {
            Animator anim = _player.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Dig");
            
            if (DigParticles != null) Instantiate(DigParticles, _player.transform.position, Quaternion.identity);
            
            AudioSource playerAudio = _player.GetComponent<AudioSource>();
            if (playerAudio != null && DigSound != null) playerAudio.PlayOneShot(DigSound);

            yield return new WaitForSeconds(DigDuration);
        }

        // 2. Fade to black
        GameObject fadeObj = new GameObject("MoleHoleFade");
        Canvas fadeCanvas = fadeObj.AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999;
        
        Image blackScreen = new GameObject("BlackScreen").AddComponent<Image>();
        blackScreen.transform.SetParent(fadeCanvas.transform, false);
        RectTransform rt = blackScreen.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        blackScreen.color = new Color(0, 0, 0, 0);

        float timer = 0;
        while (timer < FadeDuration)
        {
            timer += Time.deltaTime;
            blackScreen.color = new Color(0, 0, 0, timer / FadeDuration);
            yield return null;
        }

        // 3. Load the new scene
        Debug.Log("MoleHole: Loading " + TargetScene);
        SceneManager.LoadScene(TargetScene);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null) 
        { 
            _player = pw; 
            _playerInside = true; 
            if (InteractionPopup != null) InteractionPopup.SetActive(true); 
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null) 
        { 
            _playerInside = false; 
            if (InteractionPopup != null) InteractionPopup.SetActive(false); 
        }
    }
}
