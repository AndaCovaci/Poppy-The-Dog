using UnityEngine;

/// <summary>
/// Attach to the Mushroom food item (NOT the trampoline).
/// Lets Poppy pick it up in his mouth exactly like a fish.
/// Nutrition is intentionally lower than fish since mushrooms are more abundant.
/// </summary>
public class MushroomFood : MonoBehaviour, Interactable
{
    [Header("Food Settings")]
    [Tooltip("How much hunger this mushroom restores when eaten. Keep lower than fish since there are more of them.")]
    public float NutritionValue = 15f;

    private SpriteRenderer _spriteRenderer;

    private void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();

        // Make sure the collider is a trigger so Poppy can walk over it
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            col = gameObject.AddComponent<BoxCollider2D>();
        }
        col.isTrigger = true;
    }

    // Called by Player.cs when Poppy presses E nearby
    public void Interact()
    {
        Debug.Log("MushroomFood: Interact() called!");
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null)
        {
            Debug.Log("MushroomFood: Player found, picking up...");
            player.PickUp(this.gameObject);
        }
        else
        {
            Debug.Log("MushroomFood: PlayerWalk not found in scene!");
        }
    }

    public void ShowPopup()  => SetHighlight(true);
    public void HidePopup()  => SetHighlight(false);

    public void SetHighlight(bool active)
    {
        if (_spriteRenderer != null)
            _spriteRenderer.color = active ? Color.yellow : Color.white;
    }
}
