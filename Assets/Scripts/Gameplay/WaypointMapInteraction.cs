using UnityEngine;

public class WaypointMapInteraction : MonoBehaviour, Interactable
{
    [Header("UI References")]
    public GameObject InteractionPopup;
    private SpriteRenderer _spriteRenderer;

    [Header("Floating Animation")]
    public float floatAmplitude = 0.15f;
    public float floatSpeed = 2f;
    private Vector3 _startPosition;

    private void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (InteractionPopup != null) InteractionPopup.SetActive(false);
        
        _startPosition = transform.position;

        // Ensure trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Update()
    {
        // Creates a smooth bobbing effect up and down
        transform.position = _startPosition + new Vector3(0, Mathf.Sin(Time.time * floatSpeed) * floatAmplitude, 0);
    }

    public void Interact()
    {
        WaypointUIManager ui = Object.FindFirstObjectByType<WaypointUIManager>(FindObjectsInactive.Include);
        if (ui != null)
        {
            ui.ShowMenu();
        }
        else
        {
            Debug.LogWarning("WaypointMapInteraction: No WaypointUIManager found in the scene! Cannot open map.");
        }
    }

    public void ShowPopup()
    {
        if (InteractionPopup != null) InteractionPopup.SetActive(true);
        SetHighlight(true);
    }

    public void HidePopup()
    {
        if (InteractionPopup != null) InteractionPopup.SetActive(false);
        SetHighlight(false);
    }

    public void SetHighlight(bool active)
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = active ? Color.yellow : Color.white;
        }
    }
}
