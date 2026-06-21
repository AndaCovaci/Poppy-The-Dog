using UnityEngine;

[RequireComponent(typeof(Animator))]
public class RatPatrol : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Speed at which the rat walks.")]
    public float moveSpeed = 2f;
    [Tooltip("Distance the rat travels from its starting position before turning around.")]
    public float patrolDistance = 5f;
    [Tooltip("Check this if your rat appears to moonwalk (this swaps the left/right flipping).")]
    public bool reverseFlipDirection = false;

    [Header("Animation")]
    [Tooltip("The exact name of the walk animation state in your Animator.")]
    public string walkAnimationStateName = "RatWalk";
    [Tooltip("Use this to speed up or slow down the walk animation playback.")]
    public float animationSpeed = 1f;

    private Animator animator;
    
    private float leftEdge;
    private float rightEdge;
    private bool movingRight = true;

    private void Start()
    {
        animator = GetComponent<Animator>();

        // Start the walk animation
        if (animator != null && !string.IsNullOrEmpty(walkAnimationStateName))
        {
            animator.Play(walkAnimationStateName);
        }

        // Calculate patrol limits relative to where the rat is placed in the scene
        leftEdge = transform.position.x - patrolDistance;
        rightEdge = transform.position.x + patrolDistance;
    }

    private void Update()
    {
        // Control animation speed from this script
        if (animator != null)
        {
            animator.speed = animationSpeed;
        }

        // Move the rat left or right. We use Space.World so it always moves correctly
        // regardless of if the object itself is rotated.
        if (movingRight)
        {
            transform.Translate(Vector2.right * moveSpeed * Time.deltaTime, Space.World);
            if (transform.position.x >= rightEdge)
            {
                movingRight = false;
            }
        }
        else
        {
            transform.Translate(Vector2.left * moveSpeed * Time.deltaTime, Space.World);
            if (transform.position.x <= leftEdge)
            {
                movingRight = true;
            }
        }
    }

    private void LateUpdate()
    {
        // Flip using the transform's scale. This is the most foolproof method
        // because it flips the parent, all children, colliders, and completely
        // ignores the SpriteRenderer or any skeletal animation setups.
        Vector3 scale = transform.localScale;
        
        // Ensure scale.x is positive or negative based on movement direction
        bool faceRight = reverseFlipDirection ? !movingRight : movingRight;
        
        scale.x = faceRight ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        
        transform.localScale = scale;
    }
}
