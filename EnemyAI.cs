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
            player.TakeDamage();
        }
    }
}