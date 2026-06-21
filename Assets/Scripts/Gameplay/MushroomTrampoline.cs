using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MushroomTrampoline : MonoBehaviour
{
    [Header("Bounce Settings")]
    [Tooltip("Força do salto vertical (impulso) ao aterrar no cogumelo.")]
    public float BounceForce = 12f;

    [Header("Visual Elastic Settings (Squash & Stretch)")]
    [Tooltip("Intensidade da deformação visual ao ser pisado.")]
    public float SquashAmount = 0.35f;
    [Tooltip("Duração da animação de compressão (em segundos).")]
    public float SquashDuration = 0.08f;
    [Tooltip("Duração total do efeito elástico de rebote (em segundos).")]
    public float BounceDuration = 0.25f;

    [Header("Audio Settings")]
    [Tooltip("Opcional: Efeito sonoro tocado ao impulsionar Poppy.")]
    public AudioClip BounceSound;

    private Vector3 _originalScale;
    private SpriteRenderer _spriteRenderer;
    private bool _isBouncing = false;
    private Collider2D _mushroomCollider;

    private void Start()
    {
        _originalScale = transform.localScale;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _mushroomCollider = GetComponent<Collider2D>();

        // Ensure it's not a trigger so the one-way platform works
        if (_mushroomCollider != null)
        {
            _mushroomCollider.isTrigger = false;
            
            // Foolproof way to make Poppy fall through: Disable the collider completely when scene starts!
            _mushroomCollider.enabled = false;
        }

        // Wait until Poppy lands to re-enable the mushroom
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            StartCoroutine(EnableCollisionAfterLanding(playerObj.GetComponent<PlayerWalk>()));
        }
    }

    private IEnumerator EnableCollisionAfterLanding(PlayerWalk player)
    {
        // Give Poppy a tiny moment to start falling if he spawns in the air
        yield return new WaitForSeconds(0.5f);

        // Wait until Poppy's own grounded check says he's on the floor
        while (player != null && !player.IsGrounded)
        {
            yield return null;
        }

        // Wait a fraction of a second more to ensure he's fully settled and past the mushroom
        yield return new WaitForSeconds(0.2f);

        // Re-enable the mushroom's collider now that Poppy is on the floor
        if (_mushroomCollider != null)
        {
            _mushroomCollider.enabled = true;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                // Se o Poppy aterrar no cogumelo vindo de cima
                if (playerRb.linearVelocity.y <= 0.1f && playerRb.transform.position.y > transform.position.y + 0.1f)
                {
                    TriggerBounce(playerRb);
                }
            }
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                // Se o Poppy estiver parado em cima do cogumelo
                if (playerRb.linearVelocity.y <= 0.1f && playerRb.transform.position.y > transform.position.y + 0.1f)
                {
                    TriggerBounce(playerRb);
                }
            }
        }
    }

    private void TriggerBounce(Rigidbody2D playerRb)
    {
        Debug.Log($"Mushroom: Impulso ativado! Aplicando velocidade Y = {BounceForce}");
        
        // 1. Aplica o impulso vertical constante
        playerRb.linearVelocity = new Vector2(playerRb.linearVelocity.x, BounceForce);

        // 2. Efeito sonoro
        if (BounceSound != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.PlayOneShot(BounceSound);
        }

        // 3. Efeito visual elástico (Squash & Stretch)
        if (!_isBouncing)
        {
            StartCoroutine(BounceAnimationRoutine());
        }
    }

    private IEnumerator BounceAnimationRoutine()
    {
        _isBouncing = true;

        // Fase 1: Compressão (Squash)
        float elapsed = 0f;
        Vector3 targetSquashScale = new Vector3(
            _originalScale.x * (1f + SquashAmount * 0.25f), 
            _originalScale.y * (1f - SquashAmount), 
            _originalScale.z
        );

        while (elapsed < SquashDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(_originalScale, targetSquashScale, elapsed / SquashDuration);
            yield return null;
        }

        // Fase 2: Rebote Elástico
        elapsed = 0f;
        Vector3 targetStretchScale = new Vector3(
            _originalScale.x * (1f - SquashAmount * 0.15f), 
            _originalScale.y * (1f + SquashAmount * 0.4f), 
            _originalScale.z
        );

        while (elapsed < BounceDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / BounceDuration;
            float wave = Mathf.Sin(progress * Mathf.PI * 2f) * Mathf.Exp(-progress * 3.5f);
            
            transform.localScale = Vector3.Lerp(_originalScale, targetStretchScale, wave);
            yield return null;
        }

        transform.localScale = _originalScale;
        _isBouncing = false;
    }
}
