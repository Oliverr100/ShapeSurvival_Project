using UnityEngine;

public abstract class Character : MonoBehaviour
{
    [Header("Character Stats")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private int maxHealth = 10;

    protected int currentHealth;
    protected Rigidbody2D rb;

    public float Speed
    {
        get { return speed; }
        set { speed = value; }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;
    }

    protected void MoveCharacter(Vector2 direction)
    {
        if (rb != null)
        {
            rb.linearVelocity = direction * speed;
        }
    }

    public abstract void TakeDamage();
}