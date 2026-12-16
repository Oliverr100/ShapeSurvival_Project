using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public Transform player;

    [Header("Difficulty Config")]
    public float spawnRate = 2.0f;
    public float minimumSpawnRate = 0.3f;
    public float difficultyStep = 0.05f;

    public float spawnDistance = 12f;

    private float nextSpawnTime;

    void Update()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (Time.time >= nextSpawnTime)
        {
            SpawnEnemy();

            nextSpawnTime = Time.time + spawnRate;

            spawnRate = spawnRate - difficultyStep;

            if (spawnRate < minimumSpawnRate)
            {
                spawnRate = minimumSpawnRate;
            }
        }
    }

    void SpawnEnemy()
    {
        if (enemyPrefab != null && player != null)
        {
            // POLISH: spawn at the screen edge after a warning ring (the enemy then pops in)
            if (SSPolish.On) { SSPolish.SpawnEnemy(enemyPrefab, player, spawnDistance); return; }

            Vector2 randomPoint = Random.insideUnitCircle.normalized * spawnDistance;
            Vector3 spawnPos = player.position + (Vector3)randomPoint;

            Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
        }
    }
}