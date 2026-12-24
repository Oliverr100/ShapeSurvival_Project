using System.Collections;
using UnityEngine;

/// <summary>
/// POLISH (first pass + FINAL PASS): the hooks the original game scripts call (all of them check SSPolish.On first, so with the
/// polish switched off the game runs exactly like before). Tools > Polish > Use Old Game / Use New Game.
/// </summary>
public static class SSPolish
{
    private static SSPolishSettings _settings;
    private static bool _loaded;

    /// <summary>Editor testing only (Tools > Polish > Test): the player can't die.</summary>
    public static bool GodMode;

    /// <summary>The enemy that touched the player last (highlighted when you die).</summary>
    public static EnemyAI LastAttacker;

    /// <summary>No shooting while the 3-2-1 countdown runs or the game is paused (FINAL PASS).</summary>
    public static bool BlockShooting => SSHud.Counting || SSPause.IsOpen;

    /// <summary>CameraFollow adds this: the camera looks a little toward the aim (Settings option).</summary>
    public static Vector3 CameraLead() { return SSCamFx.Lead(); }

    public static bool On
    {
        get
        {
            if (!_loaded)
            {
                _loaded = true;
                _settings = Resources.Load<SSPolishSettings>("SSPolishSettings");
            }
            return _settings != null && _settings.Enabled;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        _loaded = false;
        GodMode = false;
        LastAttacker = null;
        if (!On) return;
        SSSettings.Load();
        SSHost.Create();
    }

    // ------------------------------------------------------------------ shooting

    /// <summary>Bullets come out of the front of the player instead of its middle.</summary>
    public static Vector2 MuzzlePoint(Transform player, Vector2 dir)
    {
        return (Vector2)player.position + dir.normalized * 0.75f;
    }

    public static void OnShoot(Transform player, Vector2 muzzle, Vector2 dir)
    {
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        var fx = player.GetComponent<SSPlayerFx>();
        Color c = fx != null ? fx.ShapeColor : new Color(0.13f, 0.9f, 0.4f);
        SSFx.MuzzleFlash(muzzle, dir, Color.Lerp(c, new Color(1f, 0.95f, 0.3f), 0.6f));
        SSAudio.PlayAt("ss_shoot", muzzle, 0.55f, 0.08f, 1f, 0.02f);
        if (fx != null) fx.Kick(dir);
        SSShake.Kick(-dir * 0.08f);
        SSShake.Add(0.05f);
        SSRun.Shot();
        SSCursor.Punch();
        SSGrid.Ripple(muzzle, 0.18f, 9f, 0.35f);
    }

    public static void OnBulletSpawn(Bullet b)
    {
        if (b.GetComponent<SSBulletFx>() == null) b.gameObject.AddComponent<SSBulletFx>();
    }

    public static void OnBulletHit(Bullet b, EnemyAI enemy)
    {
        var fx = enemy.GetComponent<SSEnemyFx>();
        Color c = fx != null ? fx.ShapeColor : Color.red;
        SSFx.Impact(b.transform.position, b.transform.right, c);
        SSRun.Hit();
    }

    // ------------------------------------------------------------------ enemies

    public static void OnEnemySpawn(EnemyAI e)
    {
        if (e.GetComponent<SSEnemyFx>() == null) e.gameObject.AddComponent<SSEnemyFx>();
    }

    public static bool IsDying(EnemyAI e)
    {
        var fx = e.GetComponent<SSEnemyFx>();
        return fx != null && fx.Dying;
    }

    /// <summary>A dying enemy (flashing white) can't hurt the player any more.</summary>
    public static bool CanHurt(EnemyAI e)
    {
        if (IsDying(e)) return false;
        LastAttacker = e;
        return true;
    }

    public static void KillEnemy(EnemyAI e, GameObject explosionPrefab)
    {
        var fx = e.GetComponent<SSEnemyFx>();
        if (fx == null) fx = e.gameObject.AddComponent<SSEnemyFx>();
        fx.Kill(explosionPrefab);
    }

    /// <summary>
    /// Enemies now appear at the edge of the screen after a warning ring, instead of out of sight,
    /// so their pop-in can be seen and nothing comes out of nowhere. The warning is timed so an enemy
    /// still needs as long to reach you as before (difficulty unchanged).
    /// </summary>
    public static void SpawnEnemy(GameObject prefab, Transform player, float distance)
    {
        if (SSHost.Instance == null) { Object.Instantiate(prefab, player.position + (Vector3)(Random.insideUnitCircle.normalized * distance), Quaternion.identity); return; }
        SSHost.Instance.StartCoroutine(SpawnRoutine(prefab, player, distance));
    }

    private static IEnumerator SpawnRoutine(GameObject prefab, Transform player, float distance)
    {
        Vector2 dir = Random.insideUnitCircle.normalized;
        Vector2 p = (Vector2)player.position + dir * distance;
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float hh = cam.orthographicSize - 0.8f, hw = cam.orthographicSize * cam.aspect - 0.8f;
            Vector2 c = cam.transform.position;
            Vector2 q = new Vector2(Mathf.Clamp(p.x, c.x - hw, c.x + hw), Mathf.Clamp(p.y, c.y - hh, c.y + hh));
            if (Vector2.Distance(q, player.position) >= 3.8f) p = q;
        }
        // the warning lasts long enough that the enemy reaches you no sooner than it did before
        // (it used to spawn `distance` away, out of sight); at least half a second, at most 1.4 s
        var ai = prefab.GetComponent<EnemyAI>();
        float speed = ai != null ? Mathf.Max(0.1f, ai.Speed) : 5f;
        float warning = Mathf.Clamp((distance - Vector2.Distance(p, player.position)) / speed, 0.5f, 1.4f);
        Color warn = Color.Lerp(new Color(1f, 0.25f, 0.2f), SSHeat.Enemy, 0.5f);
        var ring = WarningRing(p, warn);
        float t = 0f;
        while (t < warning)
        {
            if (!SSHud.Counting) t += Time.deltaTime; // FINAL PASS: the warning waits during the 3-2-1 countdown
            if (ring != null)
            {
                float k = t / warning;
                ring.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.9f, k);
                ring.color = new Color(warn.r, warn.g, warn.b, (0.35f + 0.45f * Mathf.Abs(Mathf.Sin(k * 14f))) * Mathf.Clamp01(k * 4f));
            }
            yield return null;
        }
        if (ring != null) Object.Destroy(ring.gameObject);
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (player == null || (gm != null && gm.isGameOver)) yield break;
        Object.Instantiate(prefab, p, Quaternion.identity);
        SSGrid.Ripple(p, -0.45f, 7f, 0.6f); // the grid sucks in where an enemy warps in
    }

    private static SpriteRenderer WarningRing(Vector2 p, Color c)
    {
        Sprite ring = Resources.Load<Sprite>("SSFx/ss_ring");
        if (ring == null) return null;
        var go = new GameObject("SS Spawn Warning");
        go.transform.position = p;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ring;
        if (SSVisual.Additive != null) sr.sharedMaterial = SSVisual.Additive;
        sr.color = new Color(c.r, c.g, c.b, 0f);
        sr.sortingOrder = 1;
        return sr;
    }

    // ------------------------------------------------------------------ player

    public static void OnPlayerSpawn(PlayerAction p)
    {
        if (p.GetComponent<SSPlayerFx>() == null) p.gameObject.AddComponent<SSPlayerFx>();
    }

    public static void OnPlayerDeath(PlayerAction p)
    {
        var fx = p.GetComponent<SSPlayerFx>();
        Color c = fx != null ? fx.ShapeColor : new Color(0.13f, 0.9f, 0.4f);
        SSFx.PlayerBurst(p.transform.position, c);
        SSAudio.Play("ss_death", 0.9f, 0f, 1f, 0.2f);
        SSShake.Add(0.85f);
        if (SSHost.Instance != null)
        {
            SSHost.Instance.Flash(0.55f);
            SSHost.Instance.SlowMotion(0.25f, 0.9f);
        }
        // FINAL PASS: huge grid shockwave, camera zooms in, the enemy that got you is marked, the music winds down
        SSGrid.Ripple(p.transform.position, 2.2f, 14f, 1.8f);
        if (SSGrid.Current != null) SSGrid.Current.Pulse(1f);
        SSCamFx.OnDeath();
        SSMusic.Death();
        if (LastAttacker != null)
        {
            var killer = LastAttacker.GetComponent<SSEnemyFx>();
            if (killer != null) killer.MarkKiller();
        }
    }

    // ------------------------------------------------------------------ UI

    public static void OnTimer(float score) { SSUi.OnTimer(score); }

    public static void OnGameOver(bool newRecord) { SSUi.OnGameOver(newRecord); }

    public static void LoadScene(int index)
    {
        if (SSHost.Instance != null) SSHost.Instance.LoadScene(index, null);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(index);
    }

    public static void LoadScene(string name)
    {
        if (SSHost.Instance != null) SSHost.Instance.LoadScene(-1, name);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(name);
    }
}
