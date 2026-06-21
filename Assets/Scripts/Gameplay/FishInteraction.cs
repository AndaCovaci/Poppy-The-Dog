using UnityEngine;

public class FishInteraction : MonoBehaviour, Interactable
{
    public float Speed = 2f;
    public float MoveRange = 3f;
    public float NutritionValue = 40f;
    public Sprite DeadFishSprite;
    private Vector3 _startPos;
    private int _direction = 1;
    private SpriteRenderer _spriteRenderer;

    void Start()
    {
        _startPos = transform.position;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (GetComponent<Collider2D>() != null && !GetComponent<Collider2D>().isTrigger)
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        Vector3 originalScale = transform.localScale;
        originalScale.x = Mathf.Abs(originalScale.x) * -Mathf.Sign(_direction);
        transform.localScale = originalScale;
    }

    void Update()
    {
        transform.Translate(Vector3.right * Speed * _direction * Time.deltaTime);

        if (Mathf.Abs(transform.position.x - _startPos.x) > MoveRange)
        {
            _direction *= -1;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * -Mathf.Sign(_direction);
            transform.localScale = scale;
            _startPos = transform.position;
        }
    }

    public void Interact()
    {
        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player != null)
        {
            if (DeadFishSprite != null && _spriteRenderer != null)
            {
                _spriteRenderer.sprite = DeadFishSprite;
            }

            player.PickUp(this.gameObject);
            this.enabled = false; // Stop swimming immediately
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
