<p align="center">
  <a href="https://oliverrr100.itch.io/shape-survivor"><img src="https://github.com/Oliverr100/Oliverr100/raw/main/assets/card-shape-survivor.webp" alt="Shape Survivor gameplay: a mint square shoots at waves of red squares closing in." width="100%"></a>
</p>

# Shape Survivor

A single-player survival game where you try to last as long as you can against a growing horde of zombies that keep duplicating. Made in Unity 6 with C#.

**[Play it in your browser on itch.io](https://oliverrr100.itch.io/shape-survivor)**

## How to play

- **Move:** WASD or the arrow keys
- **Shoot:** left-click. Bullets fly toward your cursor.
- **Survive:** one touch from an enemy ends the run. Your best time is saved between sessions.

## How it works

- `Character.cs` is an abstract base class that holds speed, health and movement. The player (`PlayerAction.cs`) and the enemies (`EnemyAI.cs`) both inherit from it, and each one implements its own `TakeDamage()`.
- `EnemySpawner.cs` spawns enemies on a ring around the player. The delay between spawns starts at 2 seconds and shrinks with every spawn down to 0.3 seconds, so the pressure keeps rising the longer you last.
- `PlayerShooting.cs` reads the mouse through the Input System and aims each bullet at the cursor.
- `GameManager.cs` runs the survival timer, the game-over screen and the best time, which is stored with `PlayerPrefs`.

## Built with

Unity 6 (6000.3.3f1), C#, the Input System and TextMesh Pro.

---

More of my games are on my [GitHub profile](https://github.com/Oliverr100) and on [itch.io](https://oliverrr100.itch.io/).
