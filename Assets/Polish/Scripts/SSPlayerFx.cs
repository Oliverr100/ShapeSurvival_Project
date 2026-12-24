using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// POLISH: the player shape smoothly turns to face the mouse (with a little pointer showing the aim),
/// kicks back when shooting (recoil), squashes a bit when it starts moving, and glows.
/// FINAL PASS: warps in at the start, thruster particles while moving, afterimages at full speed, pushes the
/// living grid, and can be cyan instead of green (Settings: colour-blind player).
/// Only the "Visual" child moves - the physics body and collider are untouched.
/// </summary>
public class SSPlayerFx : MonoBehaviour
{
    public float TurnSpeed = 18f;
    public float RecoilDistance = 0.22f;

    public Color ShapeColor { get; private set; } = new Color(0.13f, 0.9f, 0.4f);
    public Vector2 AimDir { get; private set; } = Vector2.right;
    public static SSPlayerFx Current { get; private set; }

    private Color _original;
    private SpriteRenderer _glowSr, _pointerSr;
    private TrailRenderer _trail;
    private float _born, _thrust, _ghostTimer;
    private SpriteRenderer[] _ghosts;
    private float[] _ghostT;
    private int _ghostNext;
    private PlayerAction _pa;

    private SpriteRenderer _visual;
    private Transform _pointer;
    private float _angle;
    private float _recoil;
    private float _punch;
    private Rigidbody2D _rb;
    private Vector2 _lastVel;

    void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody2D>();
        _pa = GetComponent<PlayerAction>();
        if (sr == null) { enabled = false; return; }
        Current = this;
        _original = SSVisual.SourceColor(sr);
        ShapeColor = SSSettings.PlayerColor(_original);
        sr.color = ShapeColor;
        _visual = SSVisual.Split(sr);
        _glowSr = SSVisual.Glow(_visual.transform, ShapeColor, 3.2f, 0.45f, sr.sortingOrder);
        if (SSVisual.Nose != null)
        {
            var p = new GameObject("Aim Pointer");
            p.transform.SetParent(_visual.transform, false);
            p.transform.localPosition = new Vector3(0.78f, 0f, 0f);
            p.transform.localScale = Vector3.one * 0.55f;
            var psr = p.AddComponent<SpriteRenderer>();
            psr.sprite = SSVisual.Nose;
            psr.color = Color.Lerp(ShapeColor, Color.white, 0.55f);
            psr.sortingOrder = _visual.sortingOrder + 1;
            _pointer = p.transform;
            _pointerSr = psr;
        }
        // the old trail looked thin and grey; make it match the shape
        var trail = GetComponent<TrailRenderer>();
        _trail = trail;
        if (trail != null)
        {
            Color c = ShapeColor;
            trail.startColor = new Color(c.r, c.g, c.b, 0.55f);
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
            Material line = Resources.Load<Material>("SSFx/ss_add_line");
            if (line != null) trail.sharedMaterial = line;
            trail.widthMultiplier = 0.7f;
        }
    }

    void Start()
    {
        // warp-in at the start of the run (uses real time, so it also plays during the countdown)
        _born = Time.unscaledTime;
        SSFx.SpawnRing(transform.position, ShapeColor);
        SSFx.EnemyBurst(transform.position, ShapeColor, 0.6f);
        SSAudio.Play("ss_spawnin", 0.6f, 0f);
        SSGrid.Ripple(transform.position, 1.0f, 10f, 1.0f);
        // afterimages for full-speed movement
        _ghosts = new SpriteRenderer[6];
        _ghostT = new float[6];
        for (int i = 0; i < _ghosts.Length; i++)
        {
            var g = new GameObject("SS Afterimage");
            var gsr = g.AddComponent<SpriteRenderer>();
            gsr.sprite = _visual != null ? _visual.sprite : null;
            if (SSVisual.Additive != null) gsr.sharedMaterial = SSVisual.Additive;
            gsr.sortingOrder = _visual != null ? _visual.sortingOrder - 3 : 0;
            gsr.enabled = false;
            _ghosts[i] = gsr;
            _ghostT[i] = -10f;
        }
        SSSettings.Changed += ApplyColor;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        SSSettings.Changed -= ApplyColor;
        if (_ghosts != null) foreach (var g in _ghosts) if (g != null) Destroy(g.gameObject);
    }

    /// <summary>Settings changed (colour-blind option): recolour the player now.</summary>
    void ApplyColor()
    {
        ShapeColor = SSSettings.PlayerColor(_original);
        if (_visual != null) _visual.color = ShapeColor;
        if (_glowSr != null) _glowSr.color = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, _glowSr.color.a);
        if (_pointerSr != null) _pointerSr.color = Color.Lerp(ShapeColor, Color.white, 0.55f);
        if (_trail != null)
        {
            _trail.startColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0.55f);
            _trail.endColor = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0f);
        }
    }

    public void Kick(Vector2 dir)
    {
        AimDir = dir.normalized;
        _recoil = RecoilDistance;
        _punch = 1f;
    }

    void LateUpdate()
    {
        if (_visual == null) return;
        float dt = Time.deltaTime;

        // aim at the mouse
        Camera cam = Camera.main;
        if (cam != null && Mouse.current != null)
        {
            Vector2 m = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 d = m - (Vector2)transform.position;
            if (d.sqrMagnitude > 0.01f) AimDir = d.normalized;
        }
        float target = SSVisual.Angle(AimDir);
        _angle = Mathf.LerpAngle(_angle, target, 1f - Mathf.Exp(-TurnSpeed * dt));

        // recoil springs back, a punch squashes the shape for a moment
        _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 2.2f);
        _punch = Mathf.MoveTowards(_punch, 0f, dt * 7f);

        // starting / stopping makes the shape stretch a little
        Vector2 vel = _rb != null ? _rb.linearVelocity : Vector2.zero;
        float accel = (vel - _lastVel).magnitude;
        _lastVel = vel;
        float stretch = Mathf.Clamp(accel * 0.02f, 0f, 0.15f);

        Transform v = _visual.transform;
        v.rotation = Quaternion.Euler(0f, 0f, _angle);
        v.position = transform.position - (Vector3)(AimDir * _recoil);
        float sx = 1f + stretch - _punch * 0.12f;
        float sy = 1f - stretch * 0.5f + _punch * 0.1f;
        float warp = SSVisual.BackOut(Mathf.Clamp01((Time.unscaledTime - _born) / 0.5f));
        v.localScale = new Vector3(sx, sy, 1f) * warp;
        _visual.color = Color.Lerp(ShapeColor, Color.white, 1f - Mathf.Clamp01((Time.unscaledTime - _born) / 0.4f));

        // FINAL PASS: push the living grid, thruster particles, afterimages at full speed
        SSGrid.Well(transform.position, 2.2f, 0.3f);
        float speed = vel.magnitude;
        float max = _pa != null ? Mathf.Max(0.1f, _pa.Speed) : 11f;
        if (speed > 0.5f && dt > 0f)
        {
            _thrust -= dt;
            if (_thrust <= 0f)
            {
                _thrust = 0.022f;
                Vector2 back = -vel / speed;
                SSFx.Thrust((Vector2)transform.position + back * 0.42f, back, ShapeColor);
            }
            if (speed > max * 0.8f && _ghosts != null)
            {
                _ghostTimer -= dt;
                if (_ghostTimer <= 0f)
                {
                    _ghostTimer = 0.045f;
                    var g = _ghosts[_ghostNext];
                    _ghostT[_ghostNext] = Time.time;
                    _ghostNext = (_ghostNext + 1) % _ghosts.Length;
                    g.enabled = true;
                    g.transform.position = v.position;
                    g.transform.rotation = v.rotation;
                    g.transform.localScale = Vector3.Scale(v.lossyScale, Vector3.one);
                }
            }
        }
        if (_ghosts != null)
        {
            for (int i = 0; i < _ghosts.Length; i++)
            {
                float k = (Time.time - _ghostT[i]) / 0.22f;
                if (k >= 1f) { if (_ghosts[i].enabled) _ghosts[i].enabled = false; continue; }
                _ghosts[i].color = new Color(ShapeColor.r, ShapeColor.g, ShapeColor.b, 0.32f * (1f - k));
            }
        }
        if (_pointer != null) _pointer.localPosition = new Vector3(0.78f + _punch * 0.12f, 0f, 0f);
    }
}
