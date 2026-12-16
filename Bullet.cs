using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 10f;
    public float lifeTime = 3f;

    void Start()
    {
        Destroy(gameObject, lifeTime);
        if (SSPolish.On) SSPolish.OnBulletSpawn(this); // POLISH: glow + trail
    }

    void Update()
    {
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        EnemyAI enemy = other.GetComponent<EnemyAI>();

        if (enemy != null)
        {
            if (SSPolish.On)
            {
                // POLISH: ignore enemies that are already bursting, and show the impact
                if (SSPolish.IsDying(enemy)) return;
                SSPolish.OnBulletHit(this, enemy);
            }
            enemy.TakeDamage();
            Destroy(gameObject);
        }
    }
}