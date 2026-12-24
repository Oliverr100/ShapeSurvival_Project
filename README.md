<p align="center">
  <a href="https://oliverrr100.itch.io/shape-survivor"><picture><source type="image/avif" srcset="https://github.com/Oliverr100/Oliverr100/raw/main/assets/card-shape-survivor.avif"><img src="https://github.com/Oliverr100/Oliverr100/raw/main/assets/card-shape-survivor.webp" alt="Shape Survivor gameplay: a mint square shoots down red squares on a bending neon grid, builds a combo and ends on the new record card." width="100%"></picture></a>
</p>

# Shape Survivor

A single-player survival game where you last as long as you can against a swarm of red shapes that keeps growing. Made in Unity 6 with C#.

**[Play it in your browser on itch.io](https://oliverrr100.itch.io/shape-survivor)**

## How to play

- **Move:** WASD or the arrow keys
- **Shoot:** left-click. Bullets fly toward your cursor.
- **Pause:** Esc or P (settings are in the pause menu)
- **Retry:** R on the results card, or Esc for the main menu
- **Survive:** one touch from an enemy ends the run. Medals at 10, 20, 30, 45 and 60 seconds, and your best time is saved between sessions.

## How it works

- `Character.cs` is an abstract base class that holds speed, health and movement. The player (`PlayerAction.cs`) and the enemies (`EnemyAI.cs`) both inherit from it, and each one implements its own `TakeDamage()`.
- `EnemySpawner.cs` spawns enemies on a ring around the player. The delay between spawns starts at 2 seconds and shrinks with every spawn down to 0.3 seconds, so the pressure keeps rising the longer you last.
- `PlayerShooting.cs` reads the mouse through the Input System and aims each bullet at the cursor.
- `GameManager.cs` runs the survival timer, the game over and the best time, which is stored with `PlayerPrefs`.
- `Assets/Polish/` adds the presentation without changing the core game: muzzle flash, hit flash, death bursts, camera shake and hit-stop, a neon grid that bends, a full UI (main menu with a live demo, HUD with medals and combo, danger warnings, pause and settings, results card), layered music and new sounds. **Tools > Polish > Use Old Game / Use New Game** switches it.

## Built with

Unity 6 (6000.3.3f1), C#, the Input System, TextMesh Pro and a custom WebGL template.

## Open the project

Clone the repo, add the folder in Unity Hub and open it with Unity 6000.3.3f1. The newest build is on [itch.io](https://oliverrr100.itch.io/shape-survivor).

---

More of my games are on my [GitHub profile](https://github.com/Oliverr100) and on [itch.io](https://oliverrr100.itch.io/).
