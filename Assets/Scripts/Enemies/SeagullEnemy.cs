using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SeagullEnemy : MonoBehaviour
{
    public enum SeagullState { Patrol, Chase, Flee, Cooldown }
    public SeagullState CurrentState = SeagullState.Patrol;

    [Header("Patrol Settings")]
    public float PatrolSpeed = 3f;
    public float PatrolRange = 8f;
    
    [Header("Vision & Attack")]
    public float DetectionRadius = 50f;
    public float SwoopSpeed = 12f;
    public float AttackCooldown = 3f;
    public float MinimumY = -2f; // Seagull will NOT dive below this Y (water level!)

    [Header("Animation")]
    public GameObject[] FrontWings;
    public GameObject[] BackWings;
    public float FlapSpeed = 0.1f;

    [Header("Audio")]
    public AudioClip CloseSound;
    public float SoundDistance = 15f;
    private bool _hasPlayedCloseSound = false;
    
    [Header("Procedural Polish")]
    public float WingSquash = 0.15f; // Amount of Y-scale squash/stretch

    private float _flapTimer;
    private int _currentFrame;
    private Vector3[] _frontWingScales;
    private Vector3[] _backWingScales;

    private SpriteRenderer _spriteRenderer;
    private SpriteRenderer[] _allRenderers;
    private Color _originalColor;
    private Vector3 _startPos;
    private float _patrolDir = 1f; // 1 = right, -1 = left
    private PlayerWalk _player;
    private float _cooldownTimer = 0f;
    private Vector3 _fleeTarget;
    private float _nextCooldownDuration = -1f;

    private void Start()
    {
        _startPos = transform.position;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        
        // Store base scales for procedural animation
        if (FrontWings != null)
        {
            _frontWingScales = new Vector3[FrontWings.Length];
            for (int i = 0; i < FrontWings.Length; i++)
            {
                if (FrontWings[i] != null)
                {
                    _frontWingScales[i] = FrontWings[i].transform.localScale;
                }
            }
        }
        
        if (BackWings != null)
        {
            _backWingScales = new Vector3[BackWings.Length];
            for (int i = 0; i < BackWings.Length; i++)
            {
                if (BackWings[i] != null)
                {
                    _backWingScales[i] = BackWings[i].transform.localScale;
                }
            }
        }

        if (_spriteRenderer != null) _originalColor = _spriteRenderer.color;
        else if (_allRenderers.Length > 0) _originalColor = _allRenderers[0].color;
        
        // Reset flipX on all renderers since we now use localScale to flip the entire bird
        if (_allRenderers != null)
        {
            foreach (var sr in _allRenderers)
            {
                if (sr != null) sr.flipX = false;
            }
        }
        
        // Find Poppy
        _player = Object.FindFirstObjectByType<PlayerWalk>();
        
        if (_player == null)
            Debug.LogError("SeagullEnemy: Could not find PlayerWalk in scene!");
        else
            Debug.Log("SeagullEnemy: Found player at " + _player.transform.position);
    }

    private void Update()
    {
        AnimateWings();

        if (_player != null && CloseSound != null)
        {
            float dist = Vector2.Distance(transform.position, _player.transform.position);
            if (dist <= SoundDistance && !_hasPlayedCloseSound)
            {
                AudioSource audio = GetComponent<AudioSource>();
                if (audio == null) audio = gameObject.AddComponent<AudioSource>();
                audio.PlayOneShot(CloseSound);
                _hasPlayedCloseSound = true;
            }
            else if (dist > SoundDistance + 5f)
            {
                _hasPlayedCloseSound = false; // Reset when Poppy runs far away
            }
        }

        switch (CurrentState)
        {
            case SeagullState.Patrol:
                DoPatrol();
                TryDetectPlayer();
                break;
            case SeagullState.Chase:
                DoChase();
                break;
            case SeagullState.Flee:
                DoFlee();
                break;
            case SeagullState.Cooldown:
                DoCooldown();
                break;
        }
        
        UpdateFacing();
    }

    // ========== PATROL ==========
    private void DoPatrol()
    {
        transform.rotation = Quaternion.identity;
        
        Vector3 pos = transform.position;
        pos.x += _patrolDir * PatrolSpeed * Time.deltaTime;
        transform.position = pos;

        if (Mathf.Abs(transform.position.x - _startPos.x) > PatrolRange)
        {
            _patrolDir *= -1f;
        }

        // While patrolling, check if there's a dropped fish/food on the ground!
        ScanForFood();
    }

    // ========== FOOD SCANNING (BRIBE) ==========
    [Header("Bribe Settings")]
    public float FoodDetectionRadius = 15f;
    private GameObject _targetFood = null;

    private void ScanForFood()
    {
        // Look for items that Poppy VOLUNTARILY dropped (tagged with BribeItem)
        Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position, FoodDetectionRadius);
        foreach (Collider2D col in nearby)
        {
            if (col == null || col.gameObject == null) continue;
            
            // ONLY accept items that Poppy voluntarily dropped (has BribeItem marker)
            BribeItem bribe = col.GetComponent<BribeItem>();
            if (bribe == null) continue;
            
            // Found a valid bribe! Dive down to grab it!
            _targetFood = col.gameObject;
            CurrentState = SeagullState.Chase;
            Debug.Log("Seagull spotted Poppy's bribe: " + _targetFood.name + "! Diving to grab it!");
            return;
        }
    }

    // ========== DETECTION ==========
    private void TryDetectPlayer()
    {
        if (_player == null) return;

        // Don't attack if Poppy is in the water (below the minimum Y)
        if (_player.transform.position.y < MinimumY) return;

        // Don't attack if Poppy is dashing
        if (_player._isDashing) return;

        float dist = Vector2.Distance(transform.position, _player.transform.position);
        if (dist <= DetectionRadius)
        {
            Debug.Log("Seagull SPOTTED Poppy! Distance: " + dist + " | DIVING!");
            CurrentState = SeagullState.Chase;
        }
    }

    // ========== CHASE / DIVE ==========
    private void DoChase()
    {
        if (_player == null) return;

        // ---- MODE 1: Diving to grab FOOD (bribe) ----
        if (_targetFood != null)
        {
            // If the food was destroyed or picked back up, abort
            if (_targetFood == null)
            {
                _targetFood = null;
                StartFlee();
                return;
            }

            DiveToTarget(_targetFood.transform.position);

            // Check if we reached the food
            float foodDist = Vector2.Distance(transform.position, _targetFood.transform.position);
            if (foodDist < 1.0f)
            {
                // Eat the food!
                Debug.Log("poppy is left alone for 30 seconds");
                Destroy(_targetFood);
                _targetFood = null;

                // Flee and don't attack for 30 seconds
                _nextCooldownDuration = 30f;
                StartFlee();
            }
            return;
        }

        // ---- MODE 2: Diving to attack POPPY ----
        // Abort if Poppy dashes — seagull can't keep up!
        if (_player._isDashing)
        {
            Debug.Log("Poppy dashed! Seagull lost him!");
            StartFlee();
            return;
        }

        // Abort if Poppy went underwater
        if (_player.transform.position.y < MinimumY)
        {
            Debug.Log("Poppy is in the water! Seagull aborting!");
            StartFlee();
            return;
        }

        DiveToTarget(_player.transform.position);

        // Check if we reached Poppy (close enough to hit)
        float hitDist = Vector2.Distance(transform.position, _player.transform.position);
        if (hitDist < 1.0f)
        {
            HitPlayer();
        }
    }

    // Shared dive logic — dives beak-first toward any target position
    private void DiveToTarget(Vector3 target)
    {
        // Clamp so the seagull never goes below water level
        if (target.y < MinimumY)
            target.y = MinimumY;

        Vector3 dir = (target - transform.position).normalized;

        // Flip the sprite using localScale
        bool goingRight = dir.x >= 0;
        _patrolDir = goingRight ? 1f : -1f;
        UpdateLocalScale();

        // Tilt the beak downward
        float angle;
        if (goingRight)
            angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        else
            angle = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg; // Flipped local X means we also flip Y dir for Atan2

        transform.rotation = Quaternion.Euler(0, 0, angle);

        // Move towards target (but never go below water)
        Vector3 newPos = transform.position + dir * SwoopSpeed * Time.deltaTime;
        if (newPos.y < MinimumY) newPos.y = MinimumY;
        transform.position = newPos;
    }

    private void HitPlayer()
    {
        Debug.Log("Seagull HIT Poppy!");
        
        // If Poppy is holding an item, the seagull knocks it out of his mouth!
        if (_player != null && _player.GetHeldObject() != null)
        {
            Debug.Log("Seagull knocked the item out of Poppy's mouth!");
            _player.DropObject();
            // No heart damage — just drops the item!
        }
        else
        {
            // Deal damage only if Poppy has nothing in his mouth
            if (GameManager.instance != null && GameManager.instance.vida > 0)
            {
                GameManager.instance.vida--;
                Debug.Log("Hearts remaining: " + GameManager.instance.vida);
                
                if (_player != null) _player.TriggerDamageEffect();
                
                if (GameManager.instance.vida <= 0)
                {
                    if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                    else GameManager.instance.RespawnPlayer();
                }
            }
        }

        // After hitting, fly back up to the sky
        StartFlee();
    }

    // ========== FLEE (fly back up) ==========
    private void StartFlee()
    {
        CurrentState = SeagullState.Flee;
        _fleeTarget = new Vector3(transform.position.x + _patrolDir * 5f, _startPos.y, 0);
        transform.rotation = Quaternion.identity;
    }

    private void DoFlee()
    {
        transform.position = Vector3.MoveTowards(transform.position, _fleeTarget, SwoopSpeed * 1.5f * Time.deltaTime);
        
        // Face the direction we're fleeing
        UpdateLocalScale();
        
        if (Vector2.Distance(transform.position, _fleeTarget) < 0.5f)
        {
            // Arrived back at patrol height - cooldown before attacking again
            transform.position = _fleeTarget;
            _startPos = transform.position;
            
            _cooldownTimer = _nextCooldownDuration > 0f ? _nextCooldownDuration : AttackCooldown;
            _nextCooldownDuration = -1f;
            
            CurrentState = SeagullState.Cooldown;
        }
    }

    // ========== COOLDOWN ==========
    private void DoCooldown()
    {
        transform.rotation = Quaternion.identity;
        
        // Patrol while cooling down
        Vector3 pos = transform.position;
        pos.x += _patrolDir * PatrolSpeed * Time.deltaTime;
        transform.position = pos;

        if (Mathf.Abs(transform.position.x - _startPos.x) > PatrolRange)
        {
            _patrolDir *= -1f;
        }
        
        // Face direction of travel
        UpdateLocalScale();

        _cooldownTimer -= Time.deltaTime;
        if (_cooldownTimer <= 0f)
        {
            CurrentState = SeagullState.Patrol;
        }
    }

    // ========== ANIMATION ==========
    private void AnimateWings()
    {
        if (FrontWings == null || FrontWings.Length == 0) return;
        
        _flapTimer -= Time.deltaTime;
        if (_flapTimer <= 0f)
        {
            _flapTimer = FlapSpeed;
            _currentFrame = (_currentFrame + 1) % FrontWings.Length;
        }

        // Calculate a continuous 0-1 value for the ENTIRE flap animation cycle
        float cycleProgress = ((_currentFrame * FlapSpeed) + (FlapSpeed - _flapTimer)) / (FrontWings.Length * FlapSpeed);
        
        // Sine wave for smooth interpolation (-1 to 1)
        float sineWave = Mathf.Sin(cycleProgress * Mathf.PI * 2f);

        for (int i = 0; i < FrontWings.Length; i++)
        {
            if (FrontWings[i] != null) 
            {
                bool isActive = (i == _currentFrame);
                FrontWings[i].SetActive(isActive);
                
                if (isActive)
                {
                    // Apply continuous procedural squash/stretch on top of base values
                    Vector3 baseScale = _frontWingScales[i];
                    FrontWings[i].transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + (sineWave * WingSquash)), baseScale.z);
                }
                else
                {
                    // Reset to base when disabled, just in case
                    FrontWings[i].transform.localScale = _frontWingScales[i];
                }
            }
        }
        
        if (BackWings != null)
        {
            for (int i = 0; i < BackWings.Length; i++)
            {
                if (BackWings[i] != null) 
                {
                    bool isActive = (i == _currentFrame);
                    BackWings[i].SetActive(isActive);
                    
                    if (isActive)
                    {
                        Vector3 baseScale = _backWingScales[i];
                        BackWings[i].transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + (sineWave * WingSquash)), baseScale.z);
                    }
                    else
                    {
                        BackWings[i].transform.localScale = _backWingScales[i];
                    }
                }
            }
        }
    }

    // ========== SPRITE FACING ==========
    private void UpdateLocalScale()
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (_patrolDir < 0 ? -1f : 1f);
        transform.localScale = scale;
    }

    private void UpdateFacing()
    {
        // Only handle facing during patrol here; chase/flee/cooldown handle it themselves
        if (CurrentState == SeagullState.Patrol)
        {
            UpdateLocalScale();
        }
    }

    // Called by Player.cs when Poppy barks
    public void Flee()
    {
        Debug.Log("Seagull scared away by Bark!");
        StartFlee();
    }
}
