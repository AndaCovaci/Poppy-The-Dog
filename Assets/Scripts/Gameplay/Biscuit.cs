using UnityEngine;

public class Biscuit : MonoBehaviour
{
    [Header("Animation Settings")]
    public float PulseSpeed = 4f;
    public float PulseAmount = 0.1f;
    public Color HighlightColor = new Color(1.3f, 1.3f, 1.1f, 1f);
    
    private Vector3 _originalScale;
    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;

    private void Start()
    {
        _originalScale = transform.localScale;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null)
        {
            _originalColor = _spriteRenderer.color;
        }
    }

    private void Update()
    {
        
        float sineWave = Mathf.Sin(Time.time * PulseSpeed);

        float scaleOffset = sineWave * PulseAmount;
        transform.localScale = _originalScale + new Vector3(scaleOffset, scaleOffset, 0f);

        if (_spriteRenderer != null)
        {
            float glowLerp = (sineWave + 1f) / 2f;
            _spriteRenderer.color = Color.Lerp(_originalColor, HighlightColor, glowLerp);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.biscoitos++;
                Debug.Log("Poppy ate a biscuit! Total: " + GameManager.instance.biscoitos);
            }
            
            AudioSource audioSource = GetComponent<AudioSource>();
            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.Play();
                if (_spriteRenderer != null) _spriteRenderer.enabled = false;
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                Destroy(gameObject, audioSource.clip.length);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
