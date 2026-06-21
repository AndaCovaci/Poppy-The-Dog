using UnityEngine;
using System.Collections;

public class BatEnemy : MonoBehaviour
{
    [Header("Patrol Settings")]
    [Tooltip("Velocidade com que o morcego se desloca ao longo do teto.")]
    public float PatrolSpeed = 2f;
    [Tooltip("Distância máxima que o morcego percorre a partir do seu ponto de origem.")]
    public float PatrolRange = 5f;
    [Tooltip("Check this if your bat appears to moonwalk (swaps left/right flipping).")]
    public bool reverseFlipDirection = false;

    [Header("Vision & Hiding Settings")]
    [Tooltip("Comprimento máximo do cone de visão para detetar o Poppy.")]
    public float VisionRange = 10f;
    [Tooltip("Ângulo total de abertura do cone de visão (em graus).")]
    public float VisionAngle = 130f;
    [Tooltip("Camadas de colisão que bloqueiam a visão do morcego (ex: Ground, Paredes e Montes de Terra).")]
    public LayerMask ObstacleLayers;

    [Header("Projectile Firing")]
    [Tooltip("Prefab do projétil a disparar.")]
    public GameObject ProjectilePrefab;
    [Tooltip("Som reproduzido ao atirar os projéteis.")]
    public AudioClip FireSound;
    [Tooltip("Intervalo entre disparos em grupo (em segundos).")]
    public float FireRate = 2f;
    [Tooltip("Velocidade de movimento dos projéteis disparados.")]
    public float ProjectileSpeed = 12f;
    [Tooltip("Quantidade de projéteis a disparar em conjunto (leque).")]
    public int ProjectileCount = 3;
    [Tooltip("Abertura angular do leque de disparos (em graus).")]
    public float SpreadAngle = 60f;

    [Header("Detection Cooldown")]
    [Tooltip("Tempo de imunidade e recuo do Poppy após ser atingido.")]
    public float DetectionCooldown = 2f;

    private Vector3 _startPos;
    private float _patrolDir = 1f; // 1 = direita, -1 = esquerda
    private SpriteRenderer _spriteRenderer;
    private PlayerWalk _player;
    private float _cooldownTimer = 0f;
    private float _fireCooldownTimer = 0f; // Cooldown entre disparos em grupo
    private float _lastRelX = 0f; // Diferença de posição X na frame anterior
    private float _passageReversalCooldown = 0f; // Evita loop de inversão rápida

    private void Start()
    {
        _startPos = transform.position;
        _spriteRenderer = GetComponent<SpriteRenderer>();

        // Força a sprite a virar de cabeça para baixo
        if (_spriteRenderer != null)
        {
            _spriteRenderer.flipY = true;
        }

        // Garante que o morcego tem um Collider2D configurado como Trigger para detetar toque direto
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.5f, 0.8f); // Ajustado para o tamanho do corpo do morcego/peixe
        }
        else
        {
            col.isTrigger = true;
        }

        // Procura o Poppy na cena
        _player = Object.FindFirstObjectByType<PlayerWalk>();
        if (_player == null)
        {
            Debug.LogError("BatEnemy: Não foi possível encontrar o script PlayerWalk (Poppy) na cena!");
        }
        else
        {
            // Inicializa a posição relativa X do jogador
            _lastRelX = _player.transform.position.x - transform.position.x;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Se Poppy (ou qualquer parte/colisor do seu corpo) colidir diretamente com o corpo do morcego
        if (other.CompareTag("Player") || other.GetComponent<PlayerWalk>() != null || other.transform.root.CompareTag("Player"))
        {
            TriggerGameOver(other.gameObject);
        }
    }

    private void TriggerGameOver(GameObject player)
    {
        Debug.LogWarning("BatEnemy: Poppy tocou diretamente no morcego! Fim de jogo. Reiniciando o nível...");

        // Restaura as vidas e a fome
        if (GameManager.instance != null)
        {
            GameManager.instance.vida = 3;
            GameManager.instance.fome = GameManager.instance.fome_maxima;
        }

        // Toca efeito visual/sonoro de dano se disponível
        PlayerWalk walk = player.GetComponent<PlayerWalk>();
        if (walk != null)
        {
            walk.TriggerDamageEffect();
        }

        // Reinicia o nível usando o GameManager em vez de recarregar a cena bruta
        if (GameManager.instance != null)
        {
            if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
            else GameManager.instance.RespawnPlayer();
        }
    }

    private void Update()
    {
        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= Time.deltaTime;
        }

        if (_passageReversalCooldown > 0f)
        {
            _passageReversalCooldown -= Time.deltaTime;
        }

        // 1. Patrulha horizontal
        Patrol();

        // 2. Deteção do cruzamento horizontal do Poppy para inverter a direção
        CheckPlayerPassage();

        if (_fireCooldownTimer > 0f)
        {
            _fireCooldownTimer -= Time.deltaTime;
        }

        // 3. Sistema de tiro em leque periódico
        if (_cooldownTimer <= 0f && IsPlayerInVisionCone())
        {
            if (_fireCooldownTimer <= 0f)
            {
                FireProjectiles();
                _fireCooldownTimer = FireRate;
            }
        }
    }

    private void Patrol()
    {
        Vector3 pos = transform.position;
        pos.x += _patrolDir * PatrolSpeed * Time.deltaTime;
        transform.position = pos;

        // 1. Limita o movimento pelos limites físicos da patrulha original (PatrolRange)
        if (Mathf.Abs(transform.position.x - _startPos.x) > PatrolRange)
        {
            _patrolDir *= -1f;
        }

        // 2. Limita o movimento para NUNCA sair do ângulo de visão da câmara principal
        Camera cam = Camera.main;
        if (cam != null)
        {
            float minX, maxX;
            if (cam.orthographic)
            {
                float camHeight = cam.orthographicSize;
                float camWidth = camHeight * cam.aspect;

                // SÓ aplica o limite se a câmara estiver próxima da patrulha do morcego (evita o bug de teleporte na frame 0)
                if (Mathf.Abs(cam.transform.position.x - _startPos.x) < camWidth * 1.5f)
                {
                    minX = cam.transform.position.x - camWidth * 0.9f;
                    maxX = cam.transform.position.x + camWidth * 0.9f;

                    if (transform.position.x < minX)
                    {
                        transform.position = new Vector3(minX, transform.position.y, transform.position.z);
                        _patrolDir = 1f; // Inverte para a direita
                    }
                    else if (transform.position.x > maxX)
                    {
                        transform.position = new Vector3(maxX, transform.position.y, transform.position.z);
                        _patrolDir = -1f; // Inverte para a esquerda
                    }
                }
            }
            else
            {
                // Fallback para câmaras de perspectiva
                float zDistance = Mathf.Abs(cam.transform.position.z - transform.position.z);
                if (Mathf.Abs(cam.transform.position.x - _startPos.x) < 15f)
                {
                    minX = cam.ViewportToWorldPoint(new Vector3(0.05f, 0f, zDistance)).x;
                    maxX = cam.ViewportToWorldPoint(new Vector3(0.95f, 0f, zDistance)).x;

                    if (transform.position.x < minX)
                    {
                        transform.position = new Vector3(minX, transform.position.y, transform.position.z);
                        _patrolDir = 1f;
                    }
                    else if (transform.position.x > maxX)
                    {
                        transform.position = new Vector3(maxX, transform.position.y, transform.position.z);
                        _patrolDir = -1f;
                    }
                }
            }
        }

        // Flip logic is now handled in LateUpdate using transform.localScale
    }

    private void LateUpdate()
    {
        // Flip using the transform's scale (same as RatPatrol)
        Vector3 scale = transform.localScale;
        
        bool faceRight = reverseFlipDirection ? _patrolDir < 0f : _patrolDir > 0f;
        
        scale.x = faceRight ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    private void CheckPlayerPassage()
    {
        if (_player == null) return;

        float currentRelX = _player.transform.position.x - transform.position.x;

        // Se o sinal da posição relativa X mudar, significa que o Poppy passou pelo morcego
        if (_passageReversalCooldown <= 0f && _lastRelX != 0f && Mathf.Sign(currentRelX) != Mathf.Sign(_lastRelX))
        {
            float playerDirSign = Mathf.Sign(currentRelX);
            
            // Se o morcego não se está a mover na direção que o Poppy tomou, inverte
            if (_patrolDir != playerDirSign)
            {
                _patrolDir = playerDirSign;
                _passageReversalCooldown = 1.5f; // Evita loop de inversão rápida de direção
                Debug.Log($"BatEnemy: Poppy cruzou a posição horizontal! Invertendo patrulha para a direção {playerDirSign}");
            }
        }

        _lastRelX = currentRelX;
    }

    private bool IsPlayerInVisionCone()
    {
        if (_player == null) return false;

        // Se o Poppy estiver escondido em folhagens, o morcego ignora-o
        if (_player.IsHidden)
        {
            Debug.Log("BatEnemy: Poppy está escondido em folhagens.");
            return false;
        }

        Vector2 position = transform.position;
        // Poppy é um cão, apontamos ligeiramente acima dos pés para evitar colidir com o chão
        Vector2 playerTargetPos = (Vector2)_player.transform.position + Vector2.up * 0.5f;
        
        // Iniciamos a linha de visão ligeiramente abaixo do morcego (0.8 unidades para baixo)
        // para garantir que o Linecast começa fora do teto e do próprio colisor do morcego.
        Vector2 startPos = position + Vector2.down * 0.8f;
        
        Vector2 toPlayer = playerTargetPos - startPos;
        float distance = toPlayer.magnitude;

        // 1. Verifica o alcance da visão (silencioso quando longe)
        if (distance > VisionRange)
        {
            return false;
        }

        // 2. Verifica se está dentro do ângulo (Vector2.down é a direção de visualização do teto)
        float angle = Vector2.Angle(Vector2.down, toPlayer.normalized);
        if (angle > VisionAngle / 2f)
        {
            return false;
        }

        // 3. Linecast para verificar oclusão por objetos sólidos (como o monte de terra/caixas)
        RaycastHit2D hit = Physics2D.Linecast(startPos, playerTargetPos, ObstacleLayers);
        
        // Desenha a linha de visão no editor (Verde = Livre, Vermelho = Bloqueado)
        Debug.DrawLine(startPos, playerTargetPos, hit.collider == null ? Color.green : Color.red);

        if (hit.collider != null)
        {
            // Se o colisor atingido for o próprio Poppy ou qualquer parte do seu corpo/filhos, a visão não está bloqueada!
            if (hit.collider.gameObject == gameObject || 
                hit.collider.gameObject == _player.gameObject || 
                hit.collider.CompareTag("Player") ||
                hit.collider.transform.root == _player.transform.root ||
                hit.collider.GetComponentInParent<PlayerWalk>() != null)
            {
                return true;
            }

            return false;
        }

        return true;
    }

    private void FireProjectiles()
    {
        if (ProjectilePrefab == null)
        {
            Debug.LogWarning("BatEnemy: Prefab do projétil não está atribuído no Inspector!");
            return;
        }

        if (FireSound != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.PlayOneShot(FireSound);
        }

        StartCoroutine(BurstFireCoroutine());
    }

    private IEnumerator BurstFireCoroutine()
    {
        Vector2 baseDir = Vector2.down;

        if (ProjectileCount <= 1)
        {
            SpawnSingleProjectile(baseDir);
            yield break;
        }

        // Lança os projéteis de forma consecutiva (um após o outro) em leque
        float startAngle = -SpreadAngle / 2f;
        float angleStep = SpreadAngle / (ProjectileCount - 1);

        for (int i = 0; i < ProjectileCount; i++)
        {
            float currentAngle = startAngle + (angleStep * i);
            // Calcula o vetor direção rotacionado em relação ao Vector2.down
            Vector2 rotatedDir = Quaternion.Euler(0, 0, currentAngle) * baseDir;
            
            SpawnSingleProjectile(rotatedDir);
            
            // Pequeno atraso de 0.15 segundos para fazer os tiros saírem consecutivamente
            yield return new WaitForSeconds(0.15f);
        }
    }

    private void SpawnSingleProjectile(Vector2 direction)
    {
        // Instancia ligeiramente abaixo do morcego para evitar colisões imediatas
        Vector3 spawnOffset = new Vector3(0f, -0.6f, 0f);
        
        // Calcula a rotação necessária para que o retângulo aponte para a direção do movimento
        // Como o retângulo padrão está desenhado apontando para baixo (Vector2.down), adicionamos 90º
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

        GameObject projGo = Instantiate(ProjectilePrefab, transform.position + spawnOffset, rotation);
        
        BatProjectile proj = projGo.GetComponent<BatProjectile>();
        if (proj != null)
        {
            proj.Speed = ProjectileSpeed;
            proj.Direction = direction;
        }
        else
        {
            proj = projGo.AddComponent<BatProjectile>();
            proj.Speed = ProjectileSpeed;
            proj.Direction = direction;
        }
    }

    public void ApplyCooldown()
    {
        _cooldownTimer = DetectionCooldown;
        _fireCooldownTimer = 0f;
    }

    private void OnDrawGizmos()
    {
        // Desenha o leque visual do cone apontando para baixo no Unity Editor
        Gizmos.color = Color.yellow;
        Vector3 position = transform.position;
        float halfAngle = (VisionAngle / 2f) * Mathf.Deg2Rad;

        Vector3 leftRay = new Vector3(Mathf.Sin(-halfAngle), -Mathf.Cos(-halfAngle), 0) * VisionRange;
        Vector3 rightRay = new Vector3(Mathf.Sin(halfAngle), -Mathf.Cos(halfAngle), 0) * VisionRange;

        Gizmos.DrawLine(position, position + leftRay);
        Gizmos.DrawLine(position, position + rightRay);

        int segments = 12;
        Vector3 prevPoint = position + leftRay;
        for (int i = 1; i <= segments; i++)
        {
            float currentAngle = (-halfAngle + (VisionAngle * Mathf.Deg2Rad * i / segments));
            Vector3 currentPoint = position + new Vector3(Mathf.Sin(currentAngle), -Mathf.Cos(currentAngle), 0) * VisionRange;
            Gizmos.DrawLine(prevPoint, currentPoint);
            prevPoint = currentPoint;
        }

        if (Application.isPlaying && _player != null && IsPlayerInVisionCone())
        {
            Gizmos.color = Color.red;
            Vector3 startPos = position + new Vector3(0f, -0.8f, 0f);
            Vector3 playerTargetPos = _player.transform.position + Vector3.up * 0.5f;
            Gizmos.DrawLine(startPos, playerTargetPos);
        }
    }
}
