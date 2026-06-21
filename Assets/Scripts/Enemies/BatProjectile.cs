using UnityEngine;

public class BatProjectile : MonoBehaviour
{
    public float Speed = 12f;
    public Vector2 Direction = Vector2.down;
    public int DamageAmount = 1;
    public float LifeTime = 5f;

    private void Start()
    {
        // Auto-destroy the projectile after a certain amount of time so they don't clutter the game
        Destroy(gameObject, LifeTime);
        
        // Ensure there's a collider to detect Poppy
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
        }
        else
        {
            col.isTrigger = true;
        }
    }

    private void Update()
    {
        // Move the projectile along the calculated direction
        transform.Translate(Direction * Speed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == gameObject) return;
        
        // Ignore collision with the bat that fired it
        if (other.GetComponent<BatEnemy>() != null) return;

        PlayerWalk player = other.GetComponent<PlayerWalk>();
        if (player != null)
        {
            // Damage Poppy
            if (GameManager.instance != null)
            {
                if (GameManager.instance.vida > 0)
                {
                    GameManager.instance.vida -= DamageAmount;
                    player.TriggerDamageEffect();
                    if (GameManager.instance.vida <= 0)
                    {
                        if (GameOverManager.Instance != null) GameOverManager.Instance.ShowGameOver();
                        else GameManager.instance.RespawnPlayer();
                    }
                }
            }
            Destroy(gameObject);
        }
        else if (!other.isTrigger) 
        {
            // Destroy projectile if it hits a solid wall/ground
            Destroy(gameObject);
        }
    }
}
