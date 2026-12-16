using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// POLISH: how an enemy looks and reacts: pops in when it spawns, smoothly turns to face the player,
/// glows, and when shot flashes white for a moment and bursts into shards.
/// FINAL PASS: keeps its original neon red, a faint trail, a stronger "breathing" pulse, pulls the living grid,
/// combo-aware kill sound, and the enemy that got you is marked when you die.
/// Only the "Visual" child moves - the enemy's physics body is untouched.
/// </summary>
public class SSEnemyFx : MonoBehaviour
{
    public float TurnSpeed = 7f;
    public float PopTime = 0.3f;

    public bool Dying { get; private set; }
    public Color ShapeColor { get; private set; } = new Color(0.87f, 0.12f, 0.12f);

    /// <summary>Every living enemy (for the danger glow, off-screen arrows and the grid).</summary>
    public static readonly List<SSEnemyFx> All = new List<SSEnemyFx>();

    private TrailRenderer _trail;
    private SpriteRenderer _noseSr, _killerRing;
    private bool _killer;
    private float _killerT;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    private EnemyAI _ai;
    private SpriteRenderer _visual;
    private SpriteRenderer _glow;
    private float _age;
    private float _angle;
    private float _wobble;

    void Awake()
    {
        _ai = GetComponent<EnemyAI>();
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) { enabled = false; return; }
        ShapeColor = SSVisual.SourceColor(sr); // the original NeonRed colour
        sr.color = ShapeColor;
        _visual = SSVisual.Split(sr);
        _glow = SSVisual.Glow(_visual.transform, ShapeColor, 3.2f, 0.6f, sr.sortingOrder);
        // a small pointer on the front, so you can see the enemy turning toward you
        if (SSVisual.Nose != null)
        {
            var n = new GameObject("Facing Pointer");
            n.transform.SetParent(_visual.transform, false);
            n.transform.localPosition = new Vector3(0.66f, 0f, 0f);
            n.transform.localScale = Vector3.one * 0.42f;
            var nsr = n.AddComponent<SpriteRenderer>();
            nsr.sprite = SSVisual.Nose;
            nsr.color = Color.Lerp(ShapeColor, new Color(1f, 0.85f, 0.3f), 0.6f);
            nsr.sortingOrder = _visual.sortingOrder + 1;
            _noseSr = nsr;
        }
        _trail = gameObject.AddComponent<TrailRenderer>();
        _trail.time = 0.22f;
        _trail.minVertexDistance = 0.08f;
        _trail.widthMultiplier = 0.5f;
        _trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        Material line = Resources.Load<Material>("SSFx/ss_add_line");
        if (line != null) _trail.sharedMaterial = line;
        _trail.sortingOrder = sr.sortingOrder;
        _trail.startColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0.28f);
        _trail.endColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0f);
        _visual.transform.localScale = Vector3.zero;
        _wobble = Random.value * 10f;
        _angle = Random.Range(0f, 360f);
    }

    void Start()
    {
        SSFx.SpawnRing(transform.position, ShapeColor);
        if (IsOnScreen()) SSAudio.Play("ss_spawn", 0.35f, 0.15f, 1f, 0.08f);
    }

    private bool IsOnScreen()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(transform.position);
        return v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
    }

    void LateUpdate()
    {
        if (_visual == null || Dying) return;
        float dt = Time.deltaTime;
        _age += dt;

        // FINAL PASS: glow, pointer and trail in the enemy's own colour
        if (_glow != null) _glow.color = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0.6f);
        if (_noseSr != null) _noseSr.color = Color.Lerp(ShapeColor, new Color(1f, 0.85f, 0.3f), 0.6f);
        if (_trail != null)
        {
            _trail.startColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0.28f);
            _trail.endColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0f);
        }
        SSGrid.Well(transform.position, 1.3f, -0.14f);
        if (_killer) UpdateKiller();

        // spawn-in pop: grows past full size, settles back, starts white and fades to its colour
        float k = Mathf.Clamp01(_age / PopTime);
        float scale = SSVisual.BackOut(k);
        float white = 1f - Mathf.Clamp01(_age / (PopTime * 0.8f));
        _visual.color = Color.Lerp(ShapeColor, Color.white, white);

        // turn to face the player, with a small wobble so a crowd does not look robotic
        Transform target = _ai != null ? _ai.playerTarget : null;
        if (target != null)
        {
            Vector2 d = target.position - transform.position;
            if (d.sqrMagnitude > 0.001f)
                _angle = Mathf.LerpAngle(_angle, SSVisual.Angle(d), 1f - Mathf.Exp(-TurnSpeed * dt));
        }
        float wob = Mathf.Sin(Time.time * 9f + _wobble) * 6f;
        _visual.transform.rotation = Quaternion.Euler(0f, 0f, _angle + wob);
        float pulse = 1f + Mathf.Sin(Time.time * 5f + _wobble) * 0.06f;
        _visual.transform.localScale = Vector3.one * scale * pulse;
    }

    /// <summary>FINAL PASS: this enemy touched the player - mark it with a pulsing ring during the death slow motion.</summary>
    public void MarkKiller()
    {
        if (_killer || Dying) return;
        _killer = true;
        _killerT = Time.unscaledTime;
        Sprite ring = Resources.Load<Sprite>("SSFx/ss_ring");
        if (ring == null) return;
        var g = new GameObject("Killer Mark");
        g.transform.SetParent(transform, false);
        _killerRing = g.AddComponent<SpriteRenderer>();
        _killerRing.sprite = ring;
        if (SSVisual.Additive != null) _killerRing.sharedMaterial = SSVisual.Additive;
        _killerRing.sortingOrder = (_visual != null ? _visual.sortingOrder : 0) + 4;
    }

    private void UpdateKiller()
    {
        float t = Time.unscaledTime - _killerT;
        if (_visual != null) _visual.color = Color.Lerp(ShapeColor, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 14f));
        if (_killerRing != null)
        {
            float s = 1.6f + Mathf.Repeat(t, 0.6f) * 2.2f;
            _killerRing.transform.localScale = Vector3.one * s;
            _killerRing.color = new Color(1f, 0.95f, 0.95f, (1f - Mathf.Repeat(t, 0.6f) / 0.6f) * 0.9f);
        }
    }

    /// <summary>Shot: flash white, then burst. Safe to call more than once.</summary>
    public void Kill(GameObject explosionPrefab)
    {
        if (Dying) return;
        Dying = true;
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (_ai != null) _ai.enabled = false;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        StartCoroutine(DeathRoutine(explosionPrefab));
    }

    private IEnumerator DeathRoutine(GameObject explosionPrefab)
    {
        // hit flash: white and a bit bigger for a couple of frames
        if (_visual != null)
        {
            _visual.color = Color.white;
            _visual.transform.localScale = Vector3.one * 1.35f;
        }
        if (_glow != null) _glow.color = new Color(1f, 1f, 1f, 0.8f);
        SSAudio.Play("ss_hit", 0.7f, 0.1f);
        float t = 0f;
        while (t < 0.05f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Vector2 p = transform.position;
        int combo = SSRun.Kill(p);
        SSFx.EnemyBurst(p, ShapeColor, 1f + Mathf.Min(combo - 1, 6) * 0.06f);
        SSAudio.PlayAt("ss_explode", p, 0.65f, 0.12f, 1f + Mathf.Min(combo - 1, 8) * 0.05f, 0.04f);
        SSShake.Add(0.22f);
        SSGrid.Ripple(p, 0.85f + Mathf.Min(combo, 6) * 0.08f, 11f, 1.1f);
        if (SSHost.Instance != null) SSHost.Instance.HitStop(0.035f);
        if (explosionPrefab != null) Instantiate(explosionPrefab, p, Quaternion.identity);
        Destroy(gameObject);
    }
}
