using UnityEngine;

/// <summary>
/// Attach to the Poison Mushroom food item.
/// Similar to MushroomFood, but eating it deals damage while restoring hunger!
/// </summary>
public class PoisonMushroom : MonoBehaviour, Interactable
{
    [Header("Poison Food Settings")]
    [Tooltip("How much hunger this mushroom restores when eaten.")]
    public float NutritionValue = 30f;
    [Tooltip("How many hearts Poppy loses when eating this.")]
    public int Damage = 1;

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
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null && player.GetHeldObject() == null)
        {
            player.PickUp(this.gameObject);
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
