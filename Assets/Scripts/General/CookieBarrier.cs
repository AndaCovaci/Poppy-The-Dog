using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using TMPro;

public class CookieBarrier : MonoBehaviour
{
    [Header("Requirements")]
    [Tooltip("Quantidade de biscoitos necessária para abrir a barreira.")]
    public int RequiredCookies = 100;

    [Header("Barrier Behavior")]
    [Tooltip("Se ativado, carrega uma nova cena ao abrir a barreira. Se desativado, apenas abre/desativa a barreira física.")]
    public bool LoadSceneOnSuccess = false;
    [Tooltip("Nome da cena a carregar (apenas se LoadSceneOnSuccess estiver ativado).")]
    public string TargetSceneName = "";
    
    [Tooltip("Se ativado, desativa todo o GameObject ao abrir. Se desativado, apenas desativa o colisor.")]
    public bool DisableEntireObject = true;

    [Tooltip("Se ativado, faz fade-out visual (desaparece gradualmente). Se desativado, o objeto continua visível mas deixa de ser sólido.")]
    public bool FadeOutVisual = true;

    [Header("Visual Warning Settings")]
    [Tooltip("Mensagem a exibir quando Poppy for bloqueado. '{0}' será substituído pela quantidade necessária.")]
    public string WarningMessage = "Precisas de {0} biscoitos para passar!";
    [Tooltip("Tempo em segundos que o aviso flutuante permanece visível.")]
    public float WarningDuration = 2f;
    
    [Header("References")]
    [Tooltip("Opcional: Elemento de texto UI do Canvas para exibir o aviso. Se deixado em branco, o script cria um texto flutuante 3D automaticamente.")]
    public TextMeshProUGUI WarningTextUI;
    [Tooltip("Opcional: Som reproduzido ao ser bloqueado.")]
    public AudioClip BlockedSound;
    [Tooltip("Opcional: Som reproduzido ao passar com sucesso.")]
    public AudioClip SuccessSound;

    private Collider2D _collider;
    private SpriteRenderer _spriteRenderer;
    private bool _hasOpened = false;
    private Coroutine _warningCoroutine;

    private void Start()
    {
        _collider = GetComponent<Collider2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();

        if (WarningTextUI != null)
        {
            WarningTextUI.gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            CheckCookies(collision.gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Caso o utilizador configure o BoxCollider2D como Trigger no Inspector
        if (other.CompareTag("Player"))
        {
            CheckCookies(other.gameObject);
        }
    }

    private void CheckCookies(GameObject player)
    {
        if (_hasOpened) return;

        if (GameManager.instance != null)
        {
            int currentCookies = GameManager.instance.biscoitos;
            if (currentCookies >= RequiredCookies)
            {
                Open(player);
            }
            else
            {
                TriggerWarning(currentCookies);
            }
        }
        else
        {
            Debug.LogError("CookieBarrier: GameManager.instance não foi encontrado na cena!");
        }
    }

    private void Open(GameObject player)
    {
        _hasOpened = true;
        
        if (SuccessSound != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.PlayOneShot(SuccessSound);
        }

        if (LoadSceneOnSuccess && !string.IsNullOrEmpty(TargetSceneName))
        {
            StartCoroutine(LoadSceneSequence(player));
        }
        else
        {
            // Apenas abre a barreira física no próprio mapa
            if (DisableEntireObject)
            {
                gameObject.SetActive(false);
            }
            else
            {
                if (_collider != null) _collider.enabled = false;
                if (FadeOutVisual && _spriteRenderer != null)
                {
                    StartCoroutine(FadeOutSprite());
                }
            }
            Debug.Log("CookieBarrier: Barreira aberta com sucesso!");
        }
    }

    private IEnumerator FadeOutSprite()
    {
        float duration = 0.5f;
        float elapsed = 0f;
        Color orig = _spriteRenderer.color;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _spriteRenderer.color = new Color(orig.r, orig.g, orig.b, Mathf.Lerp(1f, 0f, elapsed / duration));
            yield return null;
        }
        _spriteRenderer.enabled = false;
    }

    private IEnumerator LoadSceneSequence(GameObject player)
    {
        // Congela o jogador Poppy temporariamente
        PlayerWalk playerWalk = player.GetComponent<PlayerWalk>();
        if (playerWalk != null) playerWalk.CanMove = false;

        Debug.Log("CookieBarrier: Carregando nova área (Cena: " + TargetSceneName + ")");
        SceneManager.LoadScene(TargetSceneName);
        yield return null;
    }

    private void TriggerWarning(int currentCookies)
    {
        if (BlockedSound != null)
        {
            AudioSource audio = GetComponent<AudioSource>();
            if (audio == null) audio = gameObject.AddComponent<AudioSource>();
            audio.PlayOneShot(BlockedSound);
        }

        if (_warningCoroutine != null) StopCoroutine(_warningCoroutine);
        _warningCoroutine = StartCoroutine(ShowWarningRoutine(currentCookies));
    }

    private IEnumerator ShowWarningRoutine(int currentCookies)
    {
        int remaining = RequiredCookies - currentCookies;
        if (remaining < 0) remaining = 0;

        // Suporta formatação:
        // {0} - Biscoitos necessários (Ex: 100)
        // {1} - Biscoitos atuais do Poppy (Ex: 45)
        // {2} - Biscoitos em falta (Ex: 55)
        string formattedMsg = string.Format(WarningMessage, RequiredCookies, currentCookies, remaining);
        
        if (WarningTextUI != null)
        {
            WarningTextUI.text = formattedMsg;
            WarningTextUI.gameObject.SetActive(true);
            yield return new WaitForSeconds(WarningDuration);
            WarningTextUI.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning($"CookieBarrier: Acesso Bloqueado! {formattedMsg}");
            
            // Cria um Canvas flutuante no espaço do mundo (World Space) logo acima da barreira
            GameObject go = new GameObject("CookieWarningCanvas");
            go.transform.position = transform.position + Vector3.up * 1.5f;
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(5f, 2f);
            rect.localScale = new Vector3(0.5f, 0.5f, 1f);

            GameObject textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            TextMeshPro textMesh = textGo.AddComponent<TextMeshPro>();
            textMesh.text = formattedMsg;
            textMesh.fontSize = 4;
            textMesh.alignment = TextAlignmentOptions.Center;
            textMesh.color = Color.white;
            textMesh.outlineWidth = 0.2f;
            textMesh.outlineColor = Color.black;

            float elapsed = 0f;
            Vector3 startPos = go.transform.position;
            while (elapsed < WarningDuration)
            {
                elapsed += Time.deltaTime;
                if (go == null) yield break;
                // Move o aviso ligeiramente para cima como um balão flutuante
                go.transform.position = startPos + Vector3.up * (elapsed * 0.4f);
                // Faz fade-out gradual da cor do texto
                textMesh.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0f, elapsed / WarningDuration));
                yield return null;
            }

            if (go != null) Destroy(go);
        }
    }
}
