using System.Collections;
using UnityEngine;

public class FallingPlatform : MonoBehaviour
{
    [Header("Timers")]
    public float FallDelay = 1.0f;
    public float RespawnDelay = 3.0f;

    [Header("Shake Settings")]
    public float ShakeSpeed = 50f;
    public float ShakeIntensity = 0.05f;
    public AudioClip ShakeSound;
    public AudioClip BreakSound;

    private Collider2D _collider;
    private SpriteRenderer _spriteRenderer;
    private Vector3 _originalPosition;
    private bool _isTriggered = false;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _originalPosition = transform.position;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_isTriggered) return;

        // Ensure it's Poppy that hit the platform
        if (collision.gameObject.GetComponent<PlayerWalk>() != null)
        {
            // Optional: Only trigger if Poppy lands on TOP of the platform, not bumping from below
            if (collision.transform.position.y > transform.position.y)
            {
                StartCoroutine(FallSequence());
            }
        }
    }

    private IEnumerator FallSequence()
    {
        _isTriggered = true;

        AudioSource audio = GetComponent<AudioSource>();
        if (audio != null && ShakeSound != null)
        {
            audio.clip = ShakeSound;
            audio.loop = true;
            audio.Play();
        }

        float elapsedTime = 0f;

        // 1. Shake Phase
        while (elapsedTime < FallDelay)
        {
            elapsedTime += Time.deltaTime;
            
            // Calculate a rapid left/right offset using a Sine wave
            float offsetX = Mathf.Sin(Time.time * ShakeSpeed) * ShakeIntensity;
            transform.position = _originalPosition + new Vector3(offsetX, 0, 0);

            yield return null; // Wait for next frame
        }

        // 2. Break/Disappear Phase
        if (audio != null)
        {
            audio.Stop();
            audio.loop = false;
            if (BreakSound != null) audio.PlayOneShot(BreakSound);
        }

        // Lock it back exactly to its original position before disappearing
        transform.position = _originalPosition;
        
        if (_collider != null) _collider.enabled = false;
        if (_spriteRenderer != null) _spriteRenderer.enabled = false;

        // 3. Wait for Respawn Phase
        yield return new WaitForSeconds(RespawnDelay);

        // 4. Rebuild Phase
        if (_collider != null) _collider.enabled = true;
        if (_spriteRenderer != null) _spriteRenderer.enabled = true;
        
        // Reset so Poppy can trigger it again!
        _isTriggered = false;
    }
}
