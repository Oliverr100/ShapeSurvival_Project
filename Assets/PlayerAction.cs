using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;

public class PlayerAction : Character
{
    private Vector2 moveInput;
    private bool _dead; // POLISH: two enemies touching at once used to end the game twice

    void Start()
    {
        if (SSPolish.On) SSPolish.OnPlayerSpawn(this); // POLISH: aim turning, recoil, glow
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void FixedUpdate()
    {
        MoveCharacter(moveInput);
    }

    // This is the ONLY place TakeDamage exists now
    public override void TakeDamage()
    {
        if (SSPolish.On)
        {
            if (_dead || SSPolish.GodMode) return;
            _dead = true;
            SSPolish.OnPlayerDeath(this); // POLISH: big burst, flash, shake, slow motion
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            gm.GameOver();
        }

        Destroy(gameObject);
    }
}