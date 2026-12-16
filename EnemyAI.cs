using UnityEngine;

public class EnemyAI : Character
{
    [Header("AI Config")]
    public Transform playerTarget;
    public GameObject explosionPrefab;

    void Start()
    {
        if (playerTarget == null)
        {
            PlayerAction p = FindFirstObjectByType<PlayerAction>();
            if (p != null)
            {
                playerTarget = p.transform;
            }
        }
        if (SSPolish.On) SSPolish.OnEnemySpawn(this); // POLISH: pop-in, glow, face the player
    }

    void Update()
    {
        if (playerTarget != null)
        {
            transform.position = Vector2.MoveTowards(transform.position, playerTarget.position, Speed * Time.deltaTime);
        }
    }

    public override void TakeDamage()
    {
        // POLISH: white hit flash, then a burst of shards, shake and sound
        if (SSPolish.On) { SSPolish.KillEnemy(this, explosionPrefab); return; }

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        PlayerAction player = collision.gameObject.GetComponent<PlayerAction>();

        if (player != null)
        {
            if (SSPolish.On && !SSPolish.CanHurt(this)) return; // POLISH: a bursting enemy is harmless
            player.TakeDamage();
        }
    }
}