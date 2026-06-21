using System.Collections;
using UnityEngine;

public class StalactiteHazard : MonoBehaviour
{
    [Header("Stalactite Settings")]
    public bool IsFalling = true;
    public float FallDelay = 0.5f;
    public float GravityScale = 2.0f;
    public int DamageAmount = 1;
    public bool DestroyOnGroundHit = true;
    public float DestroyDelay = 2.0f;
    public bool OnlyTriggerOnce = true;

    [Header("Shake Settings (Falling Only)")]
    public float ShakeSpeed = 50f;
    public float ShakeIntensity = 0.05f;

    [Header("Sound Effects")]
    public AudioClip ShakeSound;
    public AudioClip FallSound;
    public AudioClip HitSound;

    [Header("Detection Settings")]
    public float DetectionDistance = 15f;
    public float DetectionWidth = 1.5f;

    private Rigidbody2D _rigidbody;
    private Collider2D _collider;
    private Vector3 _originalPosition;
    private bool _isTriggered = false;
    private AudioSource _audioSource;
    private Transform _playerTransform;

    private void Awake()
    {
        // If attached to a parent group holder, distribute to children to make them fall individually
        if (transform.childCount > 0 && GetComponent<SpriteRenderer>() == null)
        {
            foreach (Transform child in transform)
            {
                if (child.GetComponent<StalactiteHazard>() == null)
                {
                    StalactiteHazard hazard = child.gameObject.AddComponent<StalactiteHazard>();
                    hazard.IsFalling = this.IsFalling;
                    hazard.FallDelay = this.FallDelay;
                    hazard.GravityScale = this.GravityScale;
                    hazard.DamageAmount = this.DamageAmount;
                    hazard.DestroyOnGroundHit = this.DestroyOnGroundHit;
                    hazard.DestroyDelay = this.DestroyDelay;
                    hazard.OnlyTriggerOnce = this.OnlyTriggerOnce;
                    hazard.ShakeSpeed = this.ShakeSpeed;
                    hazard.ShakeIntensity = this.ShakeIntensity;
                    hazard.ShakeSound = this.ShakeSound;
                    hazard.FallSound = this.FallSound;
                    hazard.HitSound = this.HitSound;
                    hazard.DetectionDistance = this.DetectionDistance;
                    hazard.DetectionWidth = this.DetectionWidth;
                }
            }
            Destroy(this); // Remove from parent
            return;
        }

        _collider = GetComponent<Collider2D>();
        if (_collider == null)
        {
            _collider = gameObject.AddComponent<PolygonCollider2D>();
        }

        _rigidbody = GetComponent<Rigidbody2D>();
        
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
    }

    private void Update()
    {
        if (IsFalling && !_isTriggered)
        {
            if (_playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _playerTransform = player.transform;
            }

            if (_playerTransform != null)
            {
                Vector3 diff = _playerTransform.position - transform.position;
                if (diff.y < 0 && -diff.y <= DetectionDistance && Mathf.Abs(diff.x) <= DetectionWidth)
                {
                    TriggerFall();
                }
            }
        }
    }

    private void Start()
    {
        _originalPosition = transform.position;
        _rigidbody = GetComponent<Rigidbody2D>();

        if (IsFalling)
        {
            if (_rigidbody == null)
            {
                _rigidbody = gameObject.AddComponent<Rigidbody2D>();
            }
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;
            _rigidbody.gravityScale = GravityScale;
            _rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerWalk player = other.GetComponent<PlayerWalk>();
        if (player != null)
        {
            HandlePlayerCollision(player);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        PlayerWalk player = collision.gameObject.GetComponent<PlayerWalk>();
        if (player != null)
        {
            HandlePlayerCollision(player);
        }
        else
        {
            // Hit ground or other obstacles
            if (IsFalling)
            {
                if (DestroyOnGroundHit)
                {
                    StartCoroutine(DestroySequence());
                }
                else
                {
                    // Become a stationary hazard on the ground
                    if (_rigidbody != null) _rigidbody.bodyType = RigidbodyType2D.Static;
                }
            }
        }
    }

    private void HandlePlayerCollision(PlayerWalk player)
    {
        // Deal damage to Poppy
        if (GameManager.instance != null)
        {
            if (GameManager.instance.vida > 0)
            {
                GameManager.instance.vida -= DamageAmount;
                player.TriggerDamageEffect();
                if (HitSound != null && _audioSource != null) _audioSource.PlayOneShot(HitSound);

                if (GameManager.instance.vida <= 0)
                {
                    if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                    else GameManager.instance.RespawnPlayer();
                }
            }
        }

        if (IsFalling && DestroyOnGroundHit)
        {
            Destroy(gameObject); // Disappear immediately (0 delay) when hitting Poppy!
        }
    }

    public void TriggerFall()
    {
        if (_isTriggered) return;
        StartCoroutine(FallSequence());
    }

    private IEnumerator FallSequence()
    {
        _isTriggered = true;

        if (ShakeSound != null && _audioSource != null)
        {
            _audioSource.clip = ShakeSound;
            _audioSource.loop = true;
            _audioSource.Play();
        }

        float elapsedTime = 0f;
        while (elapsedTime < FallDelay)
        {
            elapsedTime += Time.deltaTime;
            float offsetX = Mathf.Sin(Time.time * ShakeSpeed) * ShakeIntensity;
            transform.position = _originalPosition + new Vector3(offsetX, 0, 0);
            yield return null;
        }

        if (_audioSource != null)
        {
            _audioSource.Stop();
            _audioSource.loop = false;
            if (FallSound != null) _audioSource.PlayOneShot(FallSound);
        }

        transform.position = _originalPosition;
        if (_rigidbody != null)
        {
            _rigidbody.bodyType = RigidbodyType2D.Dynamic;
            _rigidbody.gravityScale = GravityScale;
        }
    }

    private IEnumerator DestroySequence()
    {
        yield return new WaitForSeconds(DestroyDelay);
        Destroy(gameObject);
    }
}
