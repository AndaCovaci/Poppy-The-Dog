using UnityEngine;

public class PickupItem : MonoBehaviour, Interactable
{
    private SpriteRenderer _spriteRenderer;
    private bool _isPickedUp = false;

    private void Start()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            // Pickups are usually triggers to avoid physical collision until dropped,
            // but if you want physical collision, we can keep it as is.
        }
    }

    public void Interact()
    {
        if (_isPickedUp) return;

        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null && player.GetHeldObject() == null)
        {
            _isPickedUp = true;
            player.PickUp(this.gameObject);
        }
    }

    public void ShowPopup()
    {
        SetHighlight(true);
    }

    public void HidePopup()
    {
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
