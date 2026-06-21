using UnityEngine;
using System.Collections;

public class FoodInteraction : MonoBehaviour, Interactable
{
    [HideInInspector]
    public GameObject interaction_popup;

    [Header("Highlight Settings")]
    public SpriteRenderer bowl_renderer;
    public Color highlight_color = new Color(1.5f, 1.5f, 1.5f, 1.0f);
    private Color _cor_original;

    [Header("Food Settings")]
    public float valor_nutritivo = 25f;
    public float tempo_travado = 1.2f;
    public AudioClip EatSound;

    private bool _isEating = false;

    private void Awake()
    {
        if (bowl_renderer != null)
            _cor_original = bowl_renderer.color;

        interaction_popup = InteractionUtils.CreatePopup(this.transform, "Hold 'E'", new Vector3(0, 1.5f, 0));
    }

    public void SetHighlight(bool active)
    {
        if (bowl_renderer == null) return;
        bowl_renderer.color = active ? highlight_color : _cor_original;
    }

    public void Interact()
    {
        if (!_isEating)
            StartCoroutine(SequenciaComer());
    }

    private IEnumerator SequenciaComer()
    {
        _isEating = true;

        // Find Poppy
        PlayerWalk script_walk = Object.FindFirstObjectByType<PlayerWalk>();
        if (script_walk == null)
        {
            Debug.LogError("Bowl Error: Poppy PlayerWalk not found!");
            _isEating = false;
            yield break;
        }

        Rigidbody2D rb   = script_walk.GetComponent<Rigidbody2D>();
        Animator    anim = script_walk.GetComponent<Animator>();

        // Freeze Poppy
        script_walk.CanMove = false;
        if (rb   != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (anim != null) anim.SetFloat("Speed", 0f);

        // Trigger eat animation
        if (anim != null) anim.SetTrigger("Sip");

        // Play eat sound
        if (EatSound != null)
            AudioSource.PlayClipAtPoint(EatSound, transform.position);
        else
            Debug.LogWarning("Bowl Warning: No EatSound clip assigned!");

        // Apply nutrition
        if (GameManager.instance != null) GameManager.instance.Comer(valor_nutritivo);

        // Wait for the animation to finish
        yield return new WaitForSeconds(tempo_travado);

        // Unfreeze Poppy
        script_walk.CanMove = true;

        _isEating = false;
    }

    public void ShowPopup() => interaction_popup?.SetActive(true);
    public void HidePopup() => interaction_popup?.SetActive(false);
}
