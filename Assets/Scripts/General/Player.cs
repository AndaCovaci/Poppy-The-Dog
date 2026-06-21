using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerWalk : MonoBehaviour
{
    [Header("Movement Settings")]
    public float Speed = 5.0f;
    public float JumpForce = 7.0f;
    public float CoyoteTime = 0.2f;
    private float _coyoteTimeCounter;

    [Header("Dash Settings")]
    public float DashForce = 15f;
    public float DashCooldown = 1.0f;
    private float _dashCooldownTimer;
    public bool _isDashing;

    public GameObject DoubleJumpParticles;
    private bool _hasDoubleJumped = false;

    [Header("Ground Detection")]
    public float ExtraRaycastDistance = 0.5f;
    public LayerMask GroundLayer;

    [Header("Hold Settings")]
    public Vector3 HeldObjectOffset = new Vector3(0.5f, 0.5f, 0f);
    public float ThrowForce = 5f;
    
    [Header("Stealth")]
    [HideInInspector] public int _foliageOverlapCount = 0;
    public bool IsHidden { get { return _foliageOverlapCount > 0; } }

    [Header("Interaction Settings")]
    public float RequiredHoldTime = 0.5f;
    private float _holdTimer = 0f;
    private bool _isChargingInteraction = false;

    [Header("Mission Cues")]
    public GameObject LightbulbCue;
    public AudioClip MissionSound;
    [Range(0f, 1f)] public float MissionSoundVolume = 0.5f;

    [Header("Sound Effects")]
    public AudioClip JumpSound;
    public AudioClip SplashSound;
    [Tooltip("Som em loop tocado enquanto Poppy está submerso na água.")]
    public AudioClip UnderwaterSound;
    public AudioClip BarkSound;
    public AudioClip FootstepSound;
    public AudioClip EatSound;
    public AudioClip DamageSound;
    public AudioClip DashSound;
    public AudioClip SniffSound;

    [Header("References")]
    private Rigidbody2D _rigidBody;
    private Animator _animator;
    private Collider2D _myCollider;
    private AudioSource _audioSource;
    private float _footstepTimer;

    public bool CanMove = true;
    private Interactable _currentInteractable;
    private bool _canJump;
    private bool _isFacingRight = true;
    private Collider2D _currentGroundCollider;
    private Vector2 _groundNormal = Vector2.up;
    private GameObject _heldObject;
    private bool _isDroppingDown = false;
    
    public bool IsGrounded { get { return _canJump; } }

    [Header("Climbing Settings")]
    public float ClimbSpeed = 4f;
    [Tooltip("The separate climbing sprite object (leave empty if you added the climbing sprite directly to the main animator)")]
    public GameObject ClimbingVisuals;
    [Tooltip("Optional: The animator on the climbing sprite object")]
    public Animator ClimbingAnimator;
    private bool _isAtLadder;
    private bool _isClimbing;
    private System.Collections.Generic.List<SpriteRenderer> _normalRenderers = new System.Collections.Generic.List<SpriteRenderer>();

    [Header("Water Physics")]
    public float SwimForce = 5f;
    public float MaxOxygen = 50f;
    public UnityEngine.UI.Slider OxygenSlider;
    public GameObject OxygenUIContainer;
    private float _oxygenTimer;
    private float _lastLoggedOxygen;
    private bool _isInWater;
    private float _originalGravity;
    private float _originalDrag;
    private bool _hasIsClimbing;
    private bool _hasVelocityY;
    private bool _hasJump;
    private int _isClimbingHash;
    private int _velocityYHash;
    private int _jumpHash;
    private bool _wasGroundedLastFrame;
    private Vector3 _baseLocalScale;

    [HideInInspector] public Vector3 _initialSpawnPosition;
    private float _deathBarrierY = -30f;
    private AudioSource _underwaterAudioSource;

    void Start()
    {
        _underwaterAudioSource = gameObject.AddComponent<AudioSource>();
        _underwaterAudioSource.loop = true;
        _underwaterAudioSource.playOnAwake = false;

        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLower();
        if (sceneName.Contains("hill")) _deathBarrierY = -20f;
        else if (sceneName.Contains("cave")) _deathBarrierY = -150f;
        else _deathBarrierY = -30f;

        _initialSpawnPosition = transform.position;
        _baseLocalScale = transform.localScale;
        _rigidBody = GetComponent<Rigidbody2D>();
        _rigidBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        _rigidBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        
        _animator = GetComponent<Animator>();
        _myCollider = GetComponent<Collider2D>();

        if (_animator != null)
        {
            _isClimbingHash = Animator.StringToHash("IsClimbing");
            _velocityYHash = Animator.StringToHash("VelocityY");
            _jumpHash = Animator.StringToHash("Jump");
            foreach (var param in _animator.parameters)
            {
                if (param.nameHash == _isClimbingHash) _hasIsClimbing = true;
                if (param.nameHash == _velocityYHash) _hasVelocityY = true;
                if (param.nameHash == _jumpHash) _hasJump = true;
            }
        }

        _originalGravity = _rigidBody.gravityScale;
        _originalDrag = _rigidBody.linearDamping;
        MaxOxygen = 20f; // Force to 20 seconds per user request
        _oxygenTimer = MaxOxygen;
        _lastLoggedOxygen = MaxOxygen;

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();

        if (LightbulbCue == null)
        {
            Transform lb = transform.Find("Lightbulb");
            if (lb != null) LightbulbCue = lb.gameObject;
        }

        if (LightbulbCue != null) LightbulbCue.SetActive(false);

        // If the user assigned a prefab from the Project window directly, instantiate it!
        if (ClimbingVisuals != null && !ClimbingVisuals.scene.IsValid())
        {
            ClimbingVisuals = Instantiate(ClimbingVisuals, transform);
            ClimbingVisuals.transform.localPosition = Vector3.zero;
            if (ClimbingAnimator == null) ClimbingAnimator = ClimbingVisuals.GetComponent<Animator>();
        }

        // Cache all normal sprite renderers to hide them when climbing
        SpriteRenderer[] allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in allRenderers)
        {
            if (ClimbingVisuals != null && sr.transform.IsChildOf(ClimbingVisuals.transform))
                continue;
            _normalRenderers.Add(sr);
        }

        // Ensure climbing visuals have correct sorting layer but PRESERVE their relative sorting orders!
        if (ClimbingVisuals != null)
        {
            SpriteRenderer[] climbingSRs = ClimbingVisuals.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in climbingSRs)
            {
                if (_normalRenderers.Count > 0 && _normalRenderers[0] != null)
                {
                    sr.sortingLayerID = _normalRenderers[0].sortingLayerID;
                }
                // Add a very high offset to push it in front of ladders/grass, while keeping its internal relative sorting!
                sr.sortingOrder += 100;
            }
            ClimbingVisuals.SetActive(false);
            
            if (ClimbingAnimator == null)
            {
                Debug.LogWarning("Climbing Animator is null! If you assigned the raw PSD instead of a Prefab, the animation will not play.");
            }
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (transform.position.y < _deathBarrierY)
        {
            Debug.Log("Poppy fell out of the world! Respawning...");
            if (GameManager.instance != null)
            {
                GameManager.instance.vida = 0;
                TriggerDamageEffect();
                if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                else GameManager.instance.RespawnPlayer();
            }
        }

        CheckGrounded();
        HandleInteraction();
        HandleFootsteps();

        if (!CanMove || _isChargingInteraction)
        {
            _rigidBody.linearVelocity = new Vector2(0, _rigidBody.linearVelocity.y);
            return;
        }

        HandleWaterLogic();

        if (_isInWater)
        {
            HandleSwimming();
            UpdateAnimations();
            return;
        }

        HandleMovement();
        HandleJump();
        UpdateAnimations(); 
    }

    private void HandleWaterLogic()
    {
        if (_isInWater)
        {
            if (OxygenUIContainer != null) OxygenUIContainer.SetActive(true);
            if (OxygenSlider != null) 
            {
                OxygenSlider.gameObject.SetActive(true);
                OxygenSlider.maxValue = MaxOxygen;
                OxygenSlider.value = _oxygenTimer;
            }

            _oxygenTimer -= Time.deltaTime;

            if (_lastLoggedOxygen - _oxygenTimer >= 1f)
            {
                _lastLoggedOxygen = Mathf.Floor(_oxygenTimer);
                if (_lastLoggedOxygen > 0)
                {
                    Debug.Log($"Oxygen remaining: {_lastLoggedOxygen}s");
                }
            }

            if (_oxygenTimer <= 0f)
            {
                if (GameManager.instance != null && GameManager.instance.vida > 0)
                {
                    Debug.Log("Out of oxygen! Taking damage!");
                    GameManager.instance.vida--;
                    TriggerDamageEffect();
                    if (GameManager.instance.vida <= 0)
                    {
                        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                        else GameManager.instance.RespawnPlayer();
                    }
                    else 
                    {
                        _oxygenTimer = 2f; 
                        _lastLoggedOxygen = 2f;
                    }
                }
            }
        }
        else
        {
            if (OxygenUIContainer != null) OxygenUIContainer.SetActive(false);
            if (OxygenSlider != null) OxygenSlider.gameObject.SetActive(false);

            if (_oxygenTimer < MaxOxygen)
            {
                _oxygenTimer = MaxOxygen;
                _lastLoggedOxygen = MaxOxygen;
                Debug.Log("Oxygen refilled!");
            }
        }
    }

    private void HandleSwimming()
    {
        float horizontalInput = 0;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontalInput = -1;
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontalInput = 1;

        float verticalInput = 0;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed || Keyboard.current.spaceKey.isPressed) verticalInput = 1;
        else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) verticalInput = -1;

        // Tight horizontal movement (a bit slower than running on land)
        _rigidBody.linearVelocity = new Vector2(horizontalInput * (Speed * 0.6f), _rigidBody.linearVelocity.y);

        // Vertical floating/swimming forces
        _rigidBody.AddForce(new Vector2(0, verticalInput * SwimForce * 8f));

        if (horizontalInput > 0 && !_isFacingRight) Flip();
        else if (horizontalInput < 0 && _isFacingRight) Flip();

        // Cap vertical speed to prevent shooting up or down too fast
        float maxVertical = SwimForce;
        if (_rigidBody.linearVelocity.y > maxVertical)
            _rigidBody.linearVelocity = new Vector2(_rigidBody.linearVelocity.x, maxVertical);
        else if (_rigidBody.linearVelocity.y < -maxVertical)
            _rigidBody.linearVelocity = new Vector2(_rigidBody.linearVelocity.x, -maxVertical);
    }

    private void HandleFootsteps()
    {
        if (_canJump && Mathf.Abs(_rigidBody.linearVelocity.x) > 0.1f)
        {
            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer <= 0)
            {
                if (_audioSource != null && FootstepSound != null)
                {
                    _audioSource.pitch = Random.Range(0.8f, 1.2f);
                    _audioSource.PlayOneShot(FootstepSound);
                }
                _footstepTimer = 0.35f;
            }
        }
    }

    private void HandleInteraction()
    {
        _isChargingInteraction = false;
        
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (_heldObject != null)
            {
                GameObject droppedObj = _heldObject;
                DropObject();
                if (droppedObj != null && droppedObj.GetComponent<BribeItem>() == null)
                {
                    droppedObj.AddComponent<BribeItem>();
                }
            }
            else
            {
                if (_animator != null) _animator.SetTrigger("Bark");
                PlaySound(BarkSound);
                
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 10f);
                foreach (Collider2D hit in hits)
                {
                    SeagullEnemy seagull = hit.GetComponent<SeagullEnemy>();
                    if (seagull != null) seagull.Flee();
                }
            }
        }

        if (Keyboard.current.qKey.wasPressedThisFrame && CanMove)
        {
            StartCoroutine(PerformSniff());
        }

        bool isHoldingE = Keyboard.current.eKey.isPressed;
        bool isTap = Keyboard.current.eKey.wasReleasedThisFrame && _holdTimer < 0.2f;

        if (isHoldingE) _holdTimer += Time.deltaTime;

        if (isTap)
        {
            if (_currentInteractable != null) 
            {
                _currentInteractable.Interact();
            }
            else if (_heldObject != null)
            {
                GameObject droppedObj = _heldObject;
                DropObject();
                if (droppedObj != null && droppedObj.GetComponent<BribeItem>() == null)
                {
                    droppedObj.AddComponent<BribeItem>();
                }
            }
            _holdTimer = 0;
            return;
        }

        if (!isHoldingE)
        {
            _holdTimer = 0;
            return;
        }

        if (_heldObject != null)
        {
            if (_holdTimer >= RequiredHoldTime)
            {
                EatHeldObject();
                _holdTimer = 0;
            }
            return;
        }

        if (_currentInteractable != null)
        {
            bool ehComida = _currentInteractable is FoodInteraction ||
                            _currentInteractable is MushroomFood ||
                            _currentInteractable is PoisonMushroom ||
                            ((MonoBehaviour)_currentInteractable).gameObject.name.Contains("Food");

            if (ehComida && isHoldingE)
            {
                _isChargingInteraction = true;
                _rigidBody.linearVelocity = new Vector2(0, _rigidBody.linearVelocity.y);
                if (_animator != null) _animator.SetFloat("Speed", 0f);
            }

            if (ehComida && _holdTimer >= RequiredHoldTime)
            {
                _currentInteractable.Interact();
                _holdTimer = 0;
            }
        }
    }

    private void CheckGrounded()
    {
        float distance = (_myCollider.bounds.size.y / 2) + ExtraRaycastDistance;
        Vector2 boxSize = new Vector2(_myCollider.bounds.size.x * 0.9f, 0.1f);
        RaycastHit2D toque = Physics2D.BoxCast(transform.position, boxSize, 0f, Vector2.down, distance, GroundLayer);

        bool isGroundedThisFrame = toque.collider != null;

        if (isGroundedThisFrame) 
        {
            if (!_wasGroundedLastFrame && _rigidBody.linearVelocity.y <= 0.1f && !_isInWater)
            {
                // Procedural Squash removed
            }
            
            _coyoteTimeCounter = CoyoteTime;
            _hasDoubleJumped = false;
            _groundNormal = toque.normal;
        }
        else
        {
            _coyoteTimeCounter -= Time.deltaTime;
            _groundNormal = Vector2.up;
        }

        _wasGroundedLastFrame = isGroundedThisFrame;
        _canJump = _coyoteTimeCounter > 0f;
        _currentGroundCollider = toque.collider;

        Debug.DrawRay(transform.position, Vector2.down * distance, isGroundedThisFrame ? Color.green : Color.red);
    }

    private void HandleMovement()
    {
        if (_isDashing) return;

        if (_dashCooldownTimer > 0) _dashCooldownTimer -= Time.deltaTime;

        if (Keyboard.current.shiftKey.wasPressedThisFrame && _dashCooldownTimer <= 0f && !_isInWater)
        {
            StartCoroutine(PerformDash());
            return;
        }

        float entradaX = 0;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) entradaX = -1;
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) entradaX = 1;

        float verticalInput = 0;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) verticalInput = 1;
        else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) verticalInput = -1;

        if (_isAtLadder && Mathf.Abs(verticalInput) > 0.1f)
        {
            _isClimbing = true;
        }

        if (_isClimbing)
        {
            _rigidBody.gravityScale = 0f;
            _rigidBody.linearVelocity = new Vector2(entradaX * Speed, verticalInput * ClimbSpeed);
            
            // Toggle Visuals for climbing
            if (ClimbingVisuals != null) 
            {
                ClimbingVisuals.SetActive(true);
                if (ClimbingAnimator != null) ClimbingAnimator.speed = Mathf.Abs(verticalInput) > 0.1f ? 1f : 0f;
                
                SpriteRenderer[] climbingSRs = ClimbingVisuals.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var sr in climbingSRs) sr.enabled = true;

                // Hide normal body parts
                foreach (var sr in _normalRenderers) if (sr != null) sr.enabled = false;
            }
        }
        else
        {
            _rigidBody.linearVelocity = new Vector2(entradaX * Speed, _rigidBody.linearVelocity.y);
            
            // Revert Visuals
            if (ClimbingVisuals != null) 
            {
                ClimbingVisuals.SetActive(false);
                // Show normal body parts
                foreach (var sr in _normalRenderers) if (sr != null) sr.enabled = true;
            }
        }

        if (entradaX > 0 && !_isFacingRight) Flip();
        else if (entradaX < 0 && _isFacingRight) Flip();

        if (Keyboard.current.sKey.isPressed)
        {
            if (!_isClimbing && _currentGroundCollider != null && !_isDroppingDown)
            {
                bool isBridge = _currentGroundCollider.GetComponent<PlatformEffector2D>() != null || 
                                _currentGroundCollider.GetComponentInParent<bridge_stabilizer>() != null ||
                                _currentGroundCollider.transform.root.name.ToLower().Contains("bridge");

                if (isBridge)
                {
                    StartCoroutine(DisableCollisionTemporarily(_currentGroundCollider));
                }
            }
        }
    }

    private IEnumerator PerformDash()
    {
        _isDashing = true;
        if (_animator != null) _animator.SetTrigger("Dash");
        PlaySound(DashSound);
        
        float originalGravity = _rigidBody.gravityScale;
        _rigidBody.gravityScale = 0f;
        
        float dashDirection = _isFacingRight ? 1f : -1f;
        _rigidBody.linearVelocity = new Vector2(dashDirection * DashForce, 0f);
        
        yield return new WaitForSeconds(0.2f);
        
        _rigidBody.gravityScale = originalGravity;
        _isDashing = false;
        _dashCooldownTimer = DashCooldown;
    }

    private IEnumerator PerformSniff()
    {
        CanMove = false;
        _rigidBody.linearVelocity = new Vector2(0, _rigidBody.linearVelocity.y);
        
        if (_animator != null)
        {
            _animator.SetFloat("Speed", 0f); 
            _animator.SetTrigger("Sniff");
        }

        PlaySound(SniffSound);

        yield return new WaitForSeconds(1.0f);
        
        CanMove = true;
    }

    private IEnumerator DisableCollisionTemporarily(Collider2D ground)
    {
        _isDroppingDown = true;
        Collider2D[] siblingColliders = ground.transform.parent != null ?
            ground.transform.parent.GetComponentsInChildren<Collider2D>() :
            new Collider2D[] { ground };

        foreach (var col in siblingColliders)
        {
            Physics2D.IgnoreCollision(_myCollider, col, true);
        }

        bool isIntersecting = true;
        while (isIntersecting && _myCollider != null)
        {
            isIntersecting = false;
            foreach (var col in siblingColliders)
            {
                if (col != null && col.bounds.Intersects(_myCollider.bounds))
                {
                    isIntersecting = true;
                    break;
                }
            }
            yield return null; 
        }

        if (_myCollider != null)
        {
            foreach (var col in siblingColliders)
            {
                if (col != null) Physics2D.IgnoreCollision(_myCollider, col, false);
            }
        }
        _isDroppingDown = false;
    }

    private void HandleJump()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (_canJump || _isClimbing)
            {
                _coyoteTimeCounter = 0f; 
                if (_isClimbing)
                {
                    _isClimbing = false;
                    _rigidBody.gravityScale = _isInWater ? _originalGravity * 0.3f : _originalGravity;
                }
                
                // Trigger jump animation and apply force instantly
                if (_hasJump) _animator.SetTrigger(_jumpHash);
                _rigidBody.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
                PlaySound(JumpSound);
            }
            else if (!_hasDoubleJumped && !_isInWater)
            {
                _hasDoubleJumped = true;
                _rigidBody.linearVelocity = new Vector2(_rigidBody.linearVelocity.x, 0f);
                _rigidBody.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
                PlaySound(JumpSound);
                // Double jump does NOT trigger "Jump" (squash), it goes straight to Rising via VelocityY > 0

                if (DoubleJumpParticles != null)
                {
                    Vector3 feetPos = transform.position - new Vector3(0, _myCollider.bounds.extents.y, 0);
                    GameObject poof = Instantiate(DoubleJumpParticles, feetPos, Quaternion.identity);
                    Destroy(poof, 1.5f);
                }
            }
        }
    }

    private void UpdateAnimations()
    {
        if (_animator == null) return;

        float entradaX = 0;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) entradaX = -1;
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) entradaX = 1;

        // Use input directly for animation speed to guarantee transitions play smoothly
        float speedValue = Mathf.Abs(entradaX) > 0.1f ? Speed : Mathf.Abs(_rigidBody.linearVelocity.x);
        _animator.SetFloat("Speed", speedValue);
        _animator.SetBool("IsGrounded", _canJump);

        float verticalInput = 0;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) verticalInput = 1;
        else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) verticalInput = -1;

        _animator.SetBool("IsCrouching", verticalInput < -0.1f);
        _animator.SetBool("IsLookingUp", verticalInput > 0.1f);
        
        if (_hasIsClimbing) _animator.SetBool(_isClimbingHash, _isClimbing);
        if (_hasVelocityY) _animator.SetFloat(_velocityYHash, _rigidBody.linearVelocity.y);
        
        if (_isClimbing && _animator.HasState(0, Animator.StringToHash("ClimbLAdderPoppy")))
        {
            // If the user put the climbing animation in the main animator, play it and pause it if not moving
            _animator.Play("ClimbLAdderPoppy");
            _animator.speed = Mathf.Abs(verticalInput) > 0.1f ? 1f : 0f;
        }
        else if (_animator.GetCurrentAnimatorStateInfo(0).IsName("ClimbLAdderPoppy"))
        {
            _animator.speed = 1f; // Restore speed when done climbing
        }
        else if (!_isClimbing)
        {
            _animator.speed = 1f; // Always ensure speed is 1 when not climbing
        }
    }

    private void Flip()
    {
        _isFacingRight = !_isFacingRight;
        Vector3 escalaLocal = transform.localScale;
        escalaLocal.x *= -1;
        transform.localScale = escalaLocal;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name.ToLower().Contains("lava") || other.CompareTag("Lava"))
        {
            Debug.Log("Poppy fell into lava! Respawning...");
            if (GameManager.instance != null)
            {
                GameManager.instance.vida = 0;
                TriggerDamageEffect();
                if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                else GameManager.instance.RespawnPlayer();
            }
        }

        if (other.gameObject.name.ToLower().Contains("ladder") || other.CompareTag("Ladder"))
        {
            Debug.Log("Ladder touched! _isAtLadder = true");
            _isAtLadder = true;
        }

        if (other.GetComponent<InteractableWater>() != null)
        {
            _isInWater = true;
            _rigidBody.gravityScale = 0f;
            _rigidBody.linearDamping = 3f;
            PlaySound(SplashSound);
            
            if (UnderwaterSound != null && !_underwaterAudioSource.isPlaying)
            {
                _underwaterAudioSource.clip = UnderwaterSound;
                _underwaterAudioSource.Play();
            }
        }

        Interactable item = other.GetComponent<Interactable>();
        if (item != null)
        {
            _currentInteractable = item;
            _currentInteractable.ShowPopup();
            _currentInteractable.SetHighlight(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.name.ToLower().Contains("ladder") || other.CompareTag("Ladder"))
        {
            Debug.Log("Left ladder! _isAtLadder = false");
            _isAtLadder = false;
            _isClimbing = false;
            _rigidBody.gravityScale = _isInWater ? _originalGravity * 0.3f : _originalGravity;
        }

        if (other.GetComponent<InteractableWater>() != null)
        {
            _isInWater = false;
            if (!_isClimbing) _rigidBody.gravityScale = _originalGravity;
            _rigidBody.linearDamping = _originalDrag;
            
            if (_underwaterAudioSource != null && _underwaterAudioSource.isPlaying)
            {
                _underwaterAudioSource.Stop();
            }
        }

        Interactable item = other.GetComponent<Interactable>();
        if (item != null && item == _currentInteractable)
        {
            _currentInteractable.SetHighlight(false);
            _currentInteractable.HidePopup();
            _currentInteractable = null;
            _holdTimer = 0;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Interactable interactable = collision.gameObject.GetComponent<Interactable>();
        if (interactable != null)
        {
            _currentInteractable = interactable;
            _currentInteractable.ShowPopup();
        }

        if (collision.gameObject.name.ToLower().Contains("lava") || collision.gameObject.CompareTag("Lava"))
        {
            Debug.Log("Poppy fell into lava! Respawning...");
            if (GameManager.instance != null)
            {
                GameManager.instance.vida = 0;
                TriggerDamageEffect();
                if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                else GameManager.instance.RespawnPlayer();
            }
        }

        Interactable item = collision.gameObject.GetComponent<Interactable>();
        if (item != null)
        {
            _currentInteractable = item;
            _currentInteractable.ShowPopup();
            _currentInteractable.SetHighlight(true);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        Interactable interactable = collision.gameObject.GetComponent<Interactable>();
        if (interactable != null && _currentInteractable == interactable)
        {
            _currentInteractable.HidePopup();
            _currentInteractable = null;
        }

        if (collision.gameObject.name.ToLower().Contains("movingplatform"))
        {
            transform.SetParent(null);
        }
    }

    public void PickUp(GameObject obj)
    {
        if (_heldObject != null) return;
        
        _heldObject = obj;
        Collider2D col = obj.GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        
        Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero;
        }
        
        Interactable item = obj.GetComponent<Interactable>();
        if (item != null)
        {
            item.SetHighlight(false);
            item.HidePopup();
        }
        
        obj.transform.SetParent(this.transform);
        obj.transform.localPosition = HeldObjectOffset;
    }

    public GameObject GetHeldObject()
    {
        return _heldObject;
    }

    public void DropObject()
    {
        if (_heldObject == null) return;
        
        Collider2D col = _heldObject.GetComponent<Collider2D>();
        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }
        
        Rigidbody2D rb = _heldObject.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = _heldObject.AddComponent<Rigidbody2D>();
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = 1f;
        }
        
        _heldObject.transform.SetParent(null);
        _heldObject = null;
        _holdTimer = 0;
    }

    public void EatHeldObject()
    {
        if (_heldObject != null)
        {
            PlaySound(EatSound);

            if (GameManager.instance != null)
            {
                float nutrition = 5f;

                FishInteraction fish = _heldObject.GetComponent<FishInteraction>();
                if (fish != null) nutrition = fish.NutritionValue;

                MushroomFood mushroom = _heldObject.GetComponent<MushroomFood>();
                if (mushroom != null) nutrition = mushroom.NutritionValue;

                PoisonMushroom poisonMushroom = _heldObject.GetComponent<PoisonMushroom>();
                if (poisonMushroom != null)
                {
                    nutrition = poisonMushroom.NutritionValue;
                    GameManager.instance.vida -= poisonMushroom.Damage;
                    TriggerDamageEffect();
                    Debug.Log($"Ate a poison mushroom! Lost {poisonMushroom.Damage} heart!");
                }

                GameManager.instance.Comer(nutrition);
                
                // If poison killed us, handle it
                if (GameManager.instance.vida <= 0)
                {
                    if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                    else GameManager.instance.RespawnPlayer();
                }
            }

            Destroy(_heldObject);
            _heldObject = null;
            _holdTimer = 0;
        }
    }

    public void TriggerMissionCue()
    {
        // Force the lightbulb to ONLY ever appear in the "House" scene.
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "House")
        {
            return;
        }

        StartCoroutine(MissionCueRoutine());
    }

    private IEnumerator MissionCueRoutine()
    {
        PlaySound(MissionSound, MissionSoundVolume);
        if (LightbulbCue != null)
        {
            LightbulbCue.SetActive(true);
            yield return new WaitForSeconds(2.0f);
            LightbulbCue.SetActive(false);
        }
    }

    public void TriggerDamageEffect()
    {
        StartCoroutine(DamageEffectRoutine());
    }

    private IEnumerator DamageEffectRoutine()
    {
        PlaySound(DamageSound);
        
        // Poppy is a rigged character, so we need to get ALL SpriteRenderers on his body parts
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].color;
        }

        Vector3 originalScale = transform.localScale;
        Vector3 baseScale = new Vector3(Mathf.Abs(originalScale.x), originalScale.y, originalScale.z);

        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Fade from red back to their original color
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].color = Color.Lerp(Color.red, originalColors[i], t);
                }
            }

            float squash = Mathf.Sin(Time.time * 60f) * 0.05f;
            
            transform.localScale = new Vector3(
                (baseScale.x + squash) * (_isFacingRight ? 1f : -1f), 
                baseScale.y - squash, 
                baseScale.z
            );

            yield return null;
        }

        // Ensure everything is perfectly restored at the end
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].color = originalColors[i];
            }
        }

        transform.localScale = new Vector3(baseScale.x * (_isFacingRight ? 1f : -1f), baseScale.y, baseScale.z);
    }

    private void PlaySound(AudioClip clip, float volumeScale = 1f)
    {
        if (_audioSource != null && clip != null)
        {
            _audioSource.pitch = 1f;
            _audioSource.PlayOneShot(clip, volumeScale);
        }
    }
}
