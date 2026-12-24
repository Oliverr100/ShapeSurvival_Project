using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    public GameObject bulletPrefab;

    void Update()
    {
        if (SSPolish.On && SSPolish.BlockShooting) return; // POLISH: no shooting during the 3-2-1 countdown or while paused

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Shoot();
        }
    }

    void Shoot()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        Vector2 myPos = transform.position;
        Vector2 direction = mousePos - myPos;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0, 0, angle);

        // POLISH: the bullet leaves from the front of the player, with a muzzle flash, sound and recoil
        Vector2 spawnPos = transform.position;
        if (SSPolish.On) spawnPos = SSPolish.MuzzlePoint(transform, direction);

        Instantiate(bulletPrefab, spawnPos, rotation);

        if (SSPolish.On) SSPolish.OnShoot(transform, spawnPos, direction);
    }
}