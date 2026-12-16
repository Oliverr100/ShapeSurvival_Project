using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// POLISH: the "living grid" floor. A neon grid that bends like a sheet of rubber: explosions send ripples
/// through it, the player pushes it outward, enemies pull it in, bullets leave a small wake. It changes colour as
/// the arena heats up and flashes on the 10-second marks and milestones.
/// Drawn as one mesh that follows the camera (it is only a picture - it has no effect on gameplay).
/// </summary>
[DefaultExecutionOrder(1000)]
public class SSGrid : MonoBehaviour
{
    public const float Cell = 1f;
    const int Major = 4;
    const float Stiff = 150f, Damp = 11f;

    public static SSGrid Current { get; private set; }

    struct RippleData { public Vector2 C; public float Strength, Speed, Life, Age; }
    struct WellData { public Vector2 C; public float R, S; }
    static readonly List<RippleData> _ripples = new List<RippleData>();
    static readonly List<WellData> _wells = new List<WellData>();

    Mesh _mesh;
    Camera _cam;
    int _cols, _rows, _ox, _oy;
    Vector2[] _disp, _vel;
    Vector3[] _verts;
    Color32[] _colors;
    Vector2[] _uv;
    float _pulse;

    public static void Create()
    {
        var go = new GameObject("SS Living Grid");
        var g = go.AddComponent<SSGrid>();
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        Material m = Resources.Load<Material>("SSFx/ss_grid");
        if (m == null) m = Resources.Load<Material>("SSFx/ss_add_line");
        mr.sharedMaterial = m;
        mr.sortingOrder = -100;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        g._mesh = new Mesh { name = "SS Grid" };
        g._mesh.MarkDynamic();
        mf.sharedMesh = g._mesh;
        go.transform.position = new Vector3(0f, 0f, 5f);
        _ripples.Clear();
        _wells.Clear();
        Current = g;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (_mesh != null) Destroy(_mesh);
    }

    /// <summary>The whole grid brightens for a moment.</summary>
    public void Pulse(float amount) { _pulse = Mathf.Max(_pulse, amount); }

    /// <summary>A ring wave from a point. Negative strength pulls inward.</summary>
    public static void Ripple(Vector2 c, float strength, float speed = 10f, float life = 1f)
    {
        if (Current == null) return;
        if (_ripples.Count >= 24) _ripples.RemoveAt(0);
        _ripples.Add(new RippleData { C = c, Strength = strength, Speed = speed, Life = Mathf.Max(0.1f, life), Age = 0f });
    }

    /// <summary>Push (positive) or pull (negative) the grid around a point for this frame.</summary>
    public static void Well(Vector2 c, float radius, float strength)
    {
        if (Current == null || _wells.Count >= 200) return;
        _wells.Add(new WellData { C = c, R = radius, S = strength });
    }

    void Resize(int cols, int rows, int ox, int oy)
    {
        int n = cols * rows;
        var nd = new Vector2[n];
        var nv = new Vector2[n];
        if (_disp != null)
        {
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int oi = ox + i - _ox, oj = oy + j - _oy;
                    if (oi >= 0 && oj >= 0 && oi < _cols && oj < _rows)
                    {
                        nd[j * cols + i] = _disp[oj * _cols + oi];
                        nv[j * cols + i] = _vel[oj * _cols + oi];
                    }
                }
        }
        bool topo = cols != _cols || rows != _rows || _verts == null;
        _disp = nd;
        _vel = nv;
        _cols = cols;
        _rows = rows;
        _ox = ox;
        _oy = oy;
        if (topo) BuildTopology();
    }

    // two passes (thin line + wide glow), each: horizontal strips then vertical strips, 2 vertices per point
    int PassVerts => (_rows * _cols + _cols * _rows) * 2;

    void BuildTopology()
    {
        int pv = PassVerts;
        _verts = new Vector3[pv * 2];
        _colors = new Color32[pv * 2];
        _uv = new Vector2[pv * 2];
        var tris = new List<int>((_rows * (_cols - 1) + _cols * (_rows - 1)) * 12);
        for (int pass = 0; pass < 2; pass++)
        {
            int baseV = pass * pv;
            int v = baseV;
            for (int j = 0; j < _rows; j++)
            {
                for (int i = 0; i < _cols; i++)
                {
                    _uv[v] = new Vector2(i, 0f);
                    _uv[v + 1] = new Vector2(i, 1f);
                    if (i < _cols - 1) AddQuad(tris, v);
                    v += 2;
                }
            }
            for (int i = 0; i < _cols; i++)
            {
                for (int j = 0; j < _rows; j++)
                {
                    _uv[v] = new Vector2(j, 0f);
                    _uv[v + 1] = new Vector2(j, 1f);
                    if (j < _rows - 1) AddQuad(tris, v);
                    v += 2;
                }
            }
        }
        _mesh.Clear();
        _mesh.vertices = _verts;
        _mesh.uv = _uv;
        _mesh.colors32 = _colors;
        _mesh.SetTriangles(tris, 0);
    }

    static void AddQuad(List<int> t, int v)
    {
        t.Add(v); t.Add(v + 1); t.Add(v + 3);
        t.Add(v); t.Add(v + 3); t.Add(v + 2);
    }

    Vector2 Point(int i, int j)
    {
        return new Vector2((_ox + i) * Cell, (_oy + j) * Cell) + _disp[j * _cols + i];
    }

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) { _wells.Clear(); return; }
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);

        float hh = _cam.orthographicSize, hw = hh * _cam.aspect;
        Vector2 c = _cam.transform.position;
        int ox = Mathf.FloorToInt((c.x - hw) / Cell) - 2;
        int oy = Mathf.FloorToInt((c.y - hh) / Cell) - 2;
        int cols = Mathf.CeilToInt(hw * 2f / Cell) + 5;
        int rows = Mathf.CeilToInt(hh * 2f / Cell) + 5;
        if (cols != _cols || rows != _rows || ox != _ox || oy != _oy || _disp == null) Resize(cols, rows, ox, oy);

        // ripples age
        for (int r = _ripples.Count - 1; r >= 0; r--)
        {
            var rp = _ripples[r];
            rp.Age += dt;
            if (rp.Age >= rp.Life) _ripples.RemoveAt(r);
            else _ripples[r] = rp;
        }

        // springs toward the pushed / pulled shape
        float maxD = Cell * 0.55f;
        for (int j = 0; j < _rows; j++)
        {
            for (int i = 0; i < _cols; i++)
            {
                Vector2 p = new Vector2((_ox + i) * Cell, (_oy + j) * Cell);
                Vector2 target = Vector2.zero;
                for (int r = 0; r < _ripples.Count; r++)
                {
                    var rp = _ripples[r];
                    Vector2 d = p - rp.C;
                    float dist = d.magnitude;
                    if (dist < 0.0001f) continue;
                    float x = dist - rp.Speed * rp.Age;
                    if (x > 2.5f || x < -2.5f) continue;
                    float env = 1f - rp.Age / rp.Life;
                    target += d / dist * (rp.Strength * env * env * Mathf.Exp(-x * x / 1.1f));
                }
                for (int w = 0; w < _wells.Count; w++)
                {
                    var wl = _wells[w];
                    float dx = p.x - wl.C.x, dy = p.y - wl.C.y;
                    if (dx > wl.R || dx < -wl.R || dy > wl.R || dy < -wl.R) continue;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= wl.R || dist < 0.0001f) continue;
                    float k = 1f - dist / wl.R;
                    target += new Vector2(dx, dy) / dist * (wl.S * k * k);
                }
                if (target.sqrMagnitude > maxD * maxD) target = target.normalized * maxD;
                int idx = j * _cols + i;
                Vector2 acc = (target - _disp[idx]) * Stiff - _vel[idx] * Damp;
                _vel[idx] += acc * dt;
                _disp[idx] += _vel[idx] * dt;
            }
        }
        _wells.Clear();

        // build the strips
        _pulse = Mathf.MoveTowards(_pulse, 0f, Time.unscaledDeltaTime * 1.4f);
        Color gc = SSHeat.Grid;
        float pulse = _pulse * (SSSettings.Flashes ? 1f : 0.4f);
        int pv = PassVerts;
        int v = 0;
        for (int j = 0; j < _rows; j++)
        {
            bool major = ((_oy + j) % Major + Major) % Major == 0;
            for (int i = 0; i < _cols; i++)
            {
                Vector2 a = Point(Mathf.Max(0, i - 1), j), b = Point(Mathf.Min(_cols - 1, i + 1), j);
                WritePoint(v, pv, Point(i, j), b - a, major, _disp[j * _cols + i].magnitude, gc, pulse);
                v += 2;
            }
        }
        for (int i = 0; i < _cols; i++)
        {
            bool major = ((_ox + i) % Major + Major) % Major == 0;
            for (int j = 0; j < _rows; j++)
            {
                Vector2 a = Point(i, Mathf.Max(0, j - 1)), b = Point(i, Mathf.Min(_rows - 1, j + 1));
                WritePoint(v, pv, Point(i, j), b - a, major, _disp[j * _cols + i].magnitude, gc, pulse);
                v += 2;
            }
        }
        _mesh.vertices = _verts;
        _mesh.colors32 = _colors;
        _mesh.bounds = new Bounds(new Vector3(c.x, c.y, 0f), new Vector3(hw * 4f + 10f, hh * 4f + 10f, 10f));
    }

    void WritePoint(int v, int pv, Vector2 p, Vector2 tangent, bool major, float disp, Color gc, float pulse)
    {
        Vector2 n = tangent.sqrMagnitude > 1e-8f ? new Vector2(-tangent.y, tangent.x).normalized : Vector2.up;
        float lit = Mathf.Clamp01(disp / (Cell * 0.3f));
        // thin line
        float w = major ? 0.055f : 0.032f;
        float a = (major ? 0.17f : 0.07f) * (1f + pulse * 1.6f) + lit * 0.4f;
        Color col = Color.Lerp(gc, Color.white, lit * 0.3f + pulse * 0.15f);
        col.a = Mathf.Clamp01(a);
        Color32 c32 = col;
        _verts[v] = p - n * w;
        _verts[v + 1] = p + n * w;
        _colors[v] = c32;
        _colors[v + 1] = c32;
        // wide glow (mostly on the major lines and where the grid is bent)
        float gw = major ? 0.34f : 0.22f;
        float ga = (major ? 0.05f : 0f) * (1f + pulse * 2f) + lit * 0.14f;
        Color gcol = Color.Lerp(gc, Color.white, lit * 0.2f);
        gcol.a = Mathf.Clamp01(ga);
        Color32 g32 = gcol;
        _verts[pv + v] = p - n * gw;
        _verts[pv + v + 1] = p + n * gw;
        _colors[pv + v] = g32;
        _colors[pv + v + 1] = g32;
    }
}
