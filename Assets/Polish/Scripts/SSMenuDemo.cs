using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// POLISH: a small "attract mode" behind the main menu - a player shape dodges around the right side of the screen
/// and shoots red shapes that warp in and chase it, using the same effects as the real game. It is only a
/// picture (no real game scripts, can't lose).
/// </summary>
public class SSMenuDemo : MonoBehaviour
{
    class Bot
    {
        public Transform T;
        public SpriteRenderer Sr, Glow;
        public float Age, Angle;
        public Vector2 Pos;
    }

    class Shot
    {
        public Transform T;
        public Vector2 Pos, Vel;
        public float Age;
    }

    static readonly Vector2 Center = new Vector2(3.1f, -1.1f);
    static readonly Color HeroColor = new Color(0.12f, 0.9f, 0.78f); // the player's neon colour in the game
    Transform _hero;
    SpriteRenderer _heroSr, _heroGlow;
    Vector2 _heroPos, _aim = Vector2.right;
    float _t, _nextSpawn = 0.8f, _nextShot = 1.2f, _heroFlash, _heroAngle, _recoil;
    readonly List<Bot> _bots = new List<Bot>();
    readonly List<Shot> _shots = new List<Shot>();
    Sprite _square, _circle;
    Material _line;

    public static void Create()
    {
        var go = new GameObject("SS Menu Demo");
        go.AddComponent<SSMenuDemo>();
    }

    void Awake()
    {
        _square = SSTheme.Sp("ss_square");
        _circle = SSTheme.Sp("ss_circle");
        _line = Resources.Load<Material>("SSFx/ss_add_line");
        var h = new GameObject("Demo Hero");
        h.transform.SetParent(transform, false);
        _hero = h.transform;
        _heroSr = h.AddComponent<SpriteRenderer>();
        _heroSr.sprite = _square;
        _heroSr.sortingOrder = 12;
        _hero.localScale = Vector3.one * 0.8f;
        Color hc = SSSettings.PlayerColor(HeroColor);
        _heroSr.color = hc;
        _heroGlow = SSVisual.Glow(_hero, hc, 3.4f, 0.5f, 11);
        if (SSVisual.Nose != null)
        {
            var n = new GameObject("Pointer");
            n.transform.SetParent(_hero, false);
            n.transform.localPosition = new Vector3(0.78f, 0f, 0f);
            n.transform.localScale = Vector3.one * 0.55f;
            var nsr = n.AddComponent<SpriteRenderer>();
            nsr.sprite = SSVisual.Nose;
            nsr.color = Color.Lerp(hc, Color.white, 0.55f);
            nsr.sortingOrder = 13;
        }
        var trail = h.AddComponent<TrailRenderer>();
        trail.time = 0.25f;
        trail.widthMultiplier = 0.55f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        trail.startColor = new Color(hc.r, hc.g, hc.b, 0.5f);
        trail.endColor = new Color(hc.r, hc.g, hc.b, 0f);
        if (_line != null) trail.sharedMaterial = _line;
        trail.sortingOrder = 10;
        _heroPos = Center;
        _hero.position = _heroPos;
    }

    void OnDestroy()
    {
        _bots.Clear();
        _shots.Clear();
    }

    Vector2 HeroPath(float t)
    {
        return Center + new Vector2(Mathf.Sin(t * 0.55f) * 2.5f + Mathf.Sin(t * 1.3f) * 0.45f, Mathf.Sin(t * 0.83f + 1f) * 1.7f);
    }

    void Spawn()
    {
        if (_bots.Count >= 7) return;
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector2 p = Center + new Vector2(Mathf.Cos(a) * 5.6f, Mathf.Sin(a) * 3.9f);
        p.x = Mathf.Max(p.x, 0.4f);
        p.y = Mathf.Min(p.y, 1.0f); // keep them away from the title
        var go = new GameObject("Demo Enemy");
        go.transform.SetParent(transform, false);
        go.transform.position = p;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _square;
        sr.color = SSHeat.Enemy;
        sr.sortingOrder = 8;
        var b = new Bot { T = go.transform, Sr = sr, Pos = p, Angle = Random.Range(0f, 360f) };
        b.Glow = SSVisual.Glow(go.transform, SSHeat.Enemy, 3.2f, 0.55f, 7);
        if (SSVisual.Nose != null)
        {
            var n = new GameObject("Pointer");
            n.transform.SetParent(go.transform, false);
            n.transform.localPosition = new Vector3(0.66f, 0f, 0f);
            n.transform.localScale = Vector3.one * 0.42f;
            var nsr = n.AddComponent<SpriteRenderer>();
            nsr.sprite = SSVisual.Nose;
            nsr.color = Color.Lerp(SSHeat.Enemy, new Color(1f, 0.85f, 0.3f), 0.6f);
            nsr.sortingOrder = 9;
        }
        go.transform.localScale = Vector3.zero;
        SSFx.SpawnRing(p, SSHeat.Enemy);
        SSGrid.Ripple(p, -0.4f, 6f, 0.7f);
        _bots.Add(b);
    }

    void Fire(Vector2 dir)
    {
        var go = new GameObject("Demo Bullet");
        go.transform.SetParent(transform, false);
        Vector2 p = _heroPos + dir * 0.6f;
        go.transform.position = p;
        go.transform.localScale = Vector3.one * 0.26f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _circle;
        sr.color = new Color(1f, 0.97f, 0.6f);
        sr.sortingOrder = 14;
        SSVisual.Glow(go.transform, new Color(1f, 0.9f, 0.3f), 3.6f, 0.55f, 13);
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.12f;
        trail.widthMultiplier = 0.22f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        trail.startColor = new Color(1f, 0.9f, 0.3f, 0.9f);
        trail.endColor = new Color(1f, 0.9f, 0.3f, 0f);
        if (_line != null) trail.sharedMaterial = _line;
        trail.sortingOrder = 13;
        _shots.Add(new Shot { T = go.transform, Pos = p, Vel = dir * 12f });
        SSFx.MuzzleFlash(p, dir, new Color(0.6f, 1f, 0.5f));
        _recoil = 0.18f;
    }

    void Burst(Bot b)
    {
        SSFx.EnemyBurst(b.Pos, SSHeat.Enemy, 0.85f);
        SSGrid.Ripple(b.Pos, 0.7f, 10f, 1f);
        SSAudio.Play("ss_explode", 0.12f, 0.15f, 1f, 0.1f);
        Destroy(b.T.gameObject);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        _t += dt;

        // hero moves along a smooth path and aims at the nearest enemy
        Vector2 prev = _heroPos;
        _heroPos = HeroPath(_t);
        Bot nearest = null;
        float nd = 999f;
        foreach (var b in _bots)
        {
            float d = Vector2.Distance(b.Pos, _heroPos);
            if (b.Age > 0.3f && d < nd) { nd = d; nearest = b; }
        }
        if (nearest != null) _aim = (nearest.Pos - _heroPos).normalized;
        else if ((_heroPos - prev).sqrMagnitude > 1e-6f) _aim = Vector2.Lerp(_aim, (_heroPos - prev).normalized, dt * 3f).normalized;
        _heroAngle = Mathf.LerpAngle(_heroAngle, SSVisual.Angle(_aim), 1f - Mathf.Exp(-14f * dt));
        _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 2f);
        _hero.position = _heroPos - _aim * _recoil;
        _hero.rotation = Quaternion.Euler(0f, 0f, _heroAngle);
        _heroFlash = Mathf.MoveTowards(_heroFlash, 0f, dt * 3f);
        Color hc = SSSettings.PlayerColor(HeroColor);
        _heroSr.color = Color.Lerp(hc, Color.white, _heroFlash);
        SSGrid.Well(_heroPos, 2.2f, 0.32f);

        // spawn + shoot
        if (_t >= _nextSpawn) { Spawn(); _nextSpawn = _t + Random.Range(0.7f, 1.3f); }
        if (_t >= _nextShot && nearest != null && nd < 8f) { Fire(_aim); _nextShot = _t + 0.3f; }

        // enemies chase
        for (int i = _bots.Count - 1; i >= 0; i--)
        {
            var b = _bots[i];
            b.Age += dt;
            Vector2 d = _heroPos - b.Pos;
            if (b.Age > 0.3f) b.Pos += d.normalized * 2.3f * dt;
            b.T.position = b.Pos;
            b.Angle = Mathf.LerpAngle(b.Angle, SSVisual.Angle(d), 1f - Mathf.Exp(-7f * dt));
            b.T.rotation = Quaternion.Euler(0f, 0f, b.Angle + Mathf.Sin(_t * 9f + i) * 6f);
            float pop = SSVisual.BackOut(Mathf.Clamp01(b.Age / 0.3f)) * (1f + Mathf.Sin(_t * 5f + i) * 0.06f);
            b.T.localScale = Vector3.one * 0.8f * pop;
            Color ec = SSHeat.Enemy;
            b.Sr.color = Color.Lerp(ec, Color.white, 1f - Mathf.Clamp01(b.Age / 0.25f));
            if (b.Glow != null) b.Glow.color = new Color(ec.r, ec.g, ec.b, 0.55f);
            SSGrid.Well(b.Pos, 1.4f, -0.16f);
            if (d.magnitude < 0.6f) { _heroFlash = 1f; Burst(b); _bots.RemoveAt(i); }
        }

        // bullets
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var s = _shots[i];
            s.Age += dt;
            s.Pos += s.Vel * dt;
            s.T.position = s.Pos;
            bool dead = s.Age > 1.2f;
            for (int j = _bots.Count - 1; j >= 0 && !dead; j--)
            {
                if (_bots[j].Age > 0.3f && Vector2.Distance(_bots[j].Pos, s.Pos) < 0.5f)
                {
                    SSFx.Impact(s.Pos, s.Vel.normalized, SSHeat.Enemy);
                    Burst(_bots[j]);
                    _bots.RemoveAt(j);
                    dead = true;
                }
            }
            if (dead) { Destroy(s.T.gameObject); _shots.RemoveAt(i); }
            else SSGrid.Well(s.Pos, 0.8f, 0.12f);
        }
    }
}
