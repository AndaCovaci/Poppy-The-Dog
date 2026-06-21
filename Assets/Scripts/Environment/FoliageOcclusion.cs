using UnityEngine;
using System.Collections;

public class FoliageOcclusion : MonoBehaviour
{
    [Header("Transparency Settings")]
    [Tooltip("How transparent the grass becomes (0 = invisible, 1 = solid)")]
    public float FadeAlpha = 0.5f;
    public float FadeSpeed = 5f;

    private SpriteRenderer _spriteRenderer;
    private Color _originalColor;
    private Coroutine _fadeCoroutine;
    private int _playerCount = 0; 

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null)
        {
            _originalColor = _spriteRenderer.color;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerWalk pw = collision.GetComponent<PlayerWalk>();
            if (pw != null) pw._foliageOverlapCount++;

            _playerCount++;
            if (_playerCount == 1 && _spriteRenderer != null)
            {
                if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = StartCoroutine(FadeToAlpha(FadeAlpha));
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerWalk pw = collision.GetComponent<PlayerWalk>();
            if (pw != null) pw._foliageOverlapCount--;

            _playerCount--;
            if (_playerCount <= 0 && _spriteRenderer != null)
            {
                _playerCount = 0;
                
                if (!gameObject.activeInHierarchy)
                {
                    // If the object was disabled, just instantly restore the color and abort
                    _spriteRenderer.color = new Color(_spriteRenderer.color.r, _spriteRenderer.color.g, _spriteRenderer.color.b, _originalColor.a);
                    return;
                }

                if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = StartCoroutine(FadeToAlpha(_originalColor.a));
            }
        }
    }

    private IEnumerator FadeToAlpha(float targetAlpha)
    {
        Color startColor = _spriteRenderer.color;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, targetAlpha);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * FadeSpeed;
            _spriteRenderer.color = Color.Lerp(startColor, endColor, t);
            yield return null;
        }
        
        _spriteRenderer.color = endColor;
    }
}
