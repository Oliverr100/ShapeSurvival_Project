using UnityEngine;

/// <summary>
/// POLISH: all particle effects (muzzle flash, bullet impact, enemy death burst, spawn ring, player death,
/// confetti). Each kind is one world-space particle system that effects "emit" into, so they stay cheap
/// even with lots of enemies. Materials/textures: Assets/Polish/Resources/SSFx (Tools > Polish > 1 - Set Up).
/// </summary>
public static class SSFx
{
    private static Transform _root;
    private static ParticleSystem _flash, _glow, _spark, _shard, _ring, _confetti, _dot;
    public const int FxOrder = 20;

    private static void Ensure()
    {
        if (_root != null) return;
        var go = new GameObject("SS Effects");
        if (SSHost.Instance != null) go.transform.SetParent(SSHost.Instance.transform, false);
        else Object.DontDestroyOnLoad(go);
        _root = go.transform;
        Material add = Mat("ss_add"), streak = Mat("ss_add_streak"), ring = Mat("ss_add_ring"), shard = Mat("ss_alpha_shard");
        var shrink = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        var pop = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.12f, 1f), new Keyframe(1f, 0f));
        var expand = new AnimationCurve(new Keyframe(0f, 0.1f, 0f, 3f), new Keyframe(1f, 1f));
        _flash = Make("flash", add, ParticleSystemRenderMode.Billboard, 0f, 0f, shrink, false);
        _glow = Make("glow", add, ParticleSystemRenderMode.Billboard, 0f, 3f, pop, false);
        _spark = Make("sparks", streak, ParticleSystemRenderMode.Stretch, 0f, 3.5f, shrink, false);
        _shard = Make("shards", shard, ParticleSystemRenderMode.Billboard, 0f, 2.2f, shrink, true);
        _ring = Make("rings", ring, ParticleSystemRenderMode.Billboard, 0f, 0f, expand, false);
        _confetti = Make("confetti", shard, ParticleSystemRenderMode.Billboard, 0.9f, 0.8f, shrink, true);
        _dot = Make("dots", add, ParticleSystemRenderMode.Billboard, 0f, 1.5f, shrink, false);
    }

    private static Material Mat(string name)
    {
        Material m = Resources.Load<Material>("SSFx/" + name);
        if (m == null) Debug.LogWarning("[Polish] Missing effect material SSFx/" + name + " - run Tools > Polish > 1 - Set Up Polish.");
        return m;
    }

    private static ParticleSystem Make(string name, Material mat, ParticleSystemRenderMode mode, float gravity, float drag, AnimationCurve size, bool spin)
    {
        var go = new GameObject("FX " + name);
        go.transform.SetParent(_root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        main.maxParticles = 2000;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.enabled = false;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, size);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        if (drag > 0f)
        {
            var lim = ps.limitVelocityOverLifetime;
            lim.enabled = true;
            lim.limit = 0f;
            lim.dampen = Mathf.Clamp01(drag * 0.05f);
            lim.drag = drag;
            lim.multiplyDragByParticleSize = false;
            lim.multiplyDragByParticleVelocity = false;
        }
        if (spin)
        {
            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = mode;
        r.sharedMaterial = mat;
        r.sortingOrder = FxOrder;
        if (mode == ParticleSystemRenderMode.Stretch)
        {
            r.velocityScale = 0.05f;
            r.lengthScale = 1.6f;
        }
        ps.Play();
        return ps;
    }

    private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c, float rot = 0f)
    {
        if (ps == null) return;
        var ep = new ParticleSystem.EmitParams
        {
            position = new Vector3(pos.x, pos.y, 0f),
            velocity = new Vector3(vel.x, vel.y, 0f),
            startSize = size,
            startLifetime = life,
            startColor = c,
            rotation = rot,
            applyShapeToPosition = false
        };
        ps.Emit(ep, 1);
    }

    private static Vector2 Spread(Vector2 dir, float degrees)
    {
        if (dir.sqrMagnitude < 1e-6f) dir = Random.insideUnitCircle.normalized;
        float a = Mathf.Atan2(dir.y, dir.x) + Random.Range(-degrees, degrees) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
    }

    private static Color Bright(Color c, float k) { return Color.Lerp(c, Color.white, k); }

    // ------------------------------------------------------------------ effects

    public static void MuzzleFlash(Vector2 pos, Vector2 dir, Color c)
    {
        Ensure();
        Emit(_flash, pos, Vector2.zero, 0.9f, 0.07f, Bright(c, 0.5f));
        Emit(_flash, pos + dir * 0.18f, dir * 2f, 0.5f, 0.06f, Color.white);
        for (int i = 0; i < 5; i++)
            Emit(_spark, pos, Spread(dir, 22f) * Random.Range(7f, 12f), Random.Range(0.08f, 0.13f), Random.Range(0.07f, 0.13f), Bright(c, 0.3f));
    }

    public static void Impact(Vector2 pos, Vector2 dir, Color c)
    {
        Ensure();
        Emit(_flash, pos, Vector2.zero, 1.1f, 0.08f, Color.white);
        for (int i = 0; i < 8; i++)
            Emit(_spark, pos, Spread(-dir, 65f) * Random.Range(4f, 9f), Random.Range(0.07f, 0.12f), Random.Range(0.12f, 0.25f), Bright(c, 0.4f));
    }

    public static void EnemyBurst(Vector2 pos, Color c, float scale = 1f)
    {
        Ensure();
        Emit(_flash, pos, Vector2.zero, 2.6f * scale, 0.12f, Color.white);
        Emit(_glow, pos, Vector2.zero, 3.2f * scale, 0.35f, c);
        Emit(_ring, pos, Vector2.zero, 3.4f * scale, 0.3f, Bright(c, 0.3f));
        for (int i = 0; i < 10; i++)
            Emit(_shard, pos + Random.insideUnitCircle * 0.25f, Random.insideUnitCircle.normalized * Random.Range(3f, 8f) * scale,
                 Random.Range(0.18f, 0.34f) * scale, Random.Range(0.35f, 0.7f), Bright(c, 0.35f), Random.Range(0f, 360f));
        for (int i = 0; i < 14; i++)
            Emit(_spark, pos, Random.insideUnitCircle.normalized * Random.Range(6f, 14f) * scale, Random.Range(0.08f, 0.14f), Random.Range(0.15f, 0.35f), Bright(c, 0.5f));
        for (int i = 0; i < 6; i++)
            Emit(_dot, pos + Random.insideUnitCircle * 0.3f, Random.insideUnitCircle * 2.5f, Random.Range(0.4f, 0.8f) * scale, Random.Range(0.3f, 0.6f), c);
    }

    public static void PlayerBurst(Vector2 pos, Color c)
    {
        Ensure();
        Emit(_flash, pos, Vector2.zero, 6f, 0.2f, Color.white);
        Emit(_glow, pos, Vector2.zero, 7f, 0.7f, c);
        Emit(_ring, pos, Vector2.zero, 9f, 0.55f, Bright(c, 0.4f));
        Emit(_ring, pos, Vector2.zero, 5f, 0.4f, Color.white);
        for (int i = 0; i < 30; i++)
            Emit(_shard, pos, Random.insideUnitCircle.normalized * Random.Range(3f, 13f), Random.Range(0.2f, 0.45f), Random.Range(0.6f, 1.3f), Bright(c, Random.value * 0.4f), Random.Range(0f, 360f));
        for (int i = 0; i < 36; i++)
            Emit(_spark, pos, Random.insideUnitCircle.normalized * Random.Range(8f, 20f), Random.Range(0.1f, 0.18f), Random.Range(0.3f, 0.7f), Bright(c, 0.5f));
    }

    public static void SpawnRing(Vector2 pos, Color c)
    {
        Ensure();
        Emit(_ring, pos, Vector2.zero, 2.2f, 0.28f, c);
        for (int i = 0; i < 6; i++)
            Emit(_dot, pos + Random.insideUnitCircle.normalized * 0.9f, -Random.insideUnitCircle * 1.5f, Random.Range(0.2f, 0.35f), 0.3f, Bright(c, 0.4f));
    }

    public static void Confetti(Vector2 pos, float spread)
    {
        Ensure();
        Color[] cols = { new Color(1f, 0.85f, 0.25f), new Color(0.3f, 1f, 0.55f), new Color(0.3f, 0.85f, 1f), new Color(1f, 0.4f, 0.7f) };
        for (int i = 0; i < 70; i++)
        {
            Vector2 v = new Vector2(Random.Range(-1f, 1f) * spread, Random.Range(3f, 9f));
            Emit(_confetti, pos + new Vector2(Random.Range(-spread, spread) * 0.3f, 0f), v, Random.Range(0.18f, 0.3f), Random.Range(1.4f, 2.4f), cols[i % cols.Length], Random.Range(0f, 360f));
        }
    }

    /// <summary>FINAL PASS: thruster particles behind the moving player.</summary>
    public static void Thrust(Vector2 pos, Vector2 back, Color c)
    {
        Ensure();
        Vector2 v = Spread(back, 18f) * Random.Range(2.5f, 4.5f);
        Emit(_dot, pos + Random.insideUnitCircle * 0.12f, v, Random.Range(0.22f, 0.38f), Random.Range(0.18f, 0.3f), new Color(c.r, c.g, c.b, 0.75f));
        if (Random.value < 0.35f)
            Emit(_spark, pos, Spread(back, 25f) * Random.Range(4f, 7f), Random.Range(0.05f, 0.08f), Random.Range(0.08f, 0.14f), Bright(c, 0.5f));
    }

    /// <summary>FINAL PASS: a bullet that missed fizzles out instead of vanishing.</summary>
    public static void Fizzle(Vector2 pos, Color c)
    {
        Ensure();
        Emit(_ring, pos, Vector2.zero, 0.9f, 0.18f, new Color(c.r, c.g, c.b, 0.7f));
        for (int i = 0; i < 5; i++)
            Emit(_dot, pos, Random.insideUnitCircle * 1.8f, Random.Range(0.12f, 0.22f), Random.Range(0.15f, 0.3f), c);
    }

    /// <summary>Little glowing puff (bullet trail sparkle, spawn warning).</summary>
    public static void Puff(Vector2 pos, Color c, float size, float life)
    {
        Ensure();
        Emit(_dot, pos, Vector2.zero, size, life, c);
    }
}
