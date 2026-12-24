using UnityEngine;

/// <summary>
/// POLISH: depth behind the grid - three layers of drifting dust that move at different speeds as the camera
/// follows you (parallax), a few huge soft colour clouds, and a background colour that heats up with the arena.
/// </summary>
public class SSBackdrop : MonoBehaviour
{
    class Dot
    {
        public Transform T;
        public SpriteRenderer Sr;
        public Vector2 Base;
        public float Twinkle, Size, Alpha;
    }

    static readonly float[] Parallax = { 0.12f, 0.3f, 0.55f };
    static readonly int[] Counts = { 46, 30, 16 };
    static readonly float[] Sizes = { 0.16f, 0.24f, 0.36f };
    const float W = 30f, H = 18f;

    Dot[][] _layers;
    SpriteRenderer[] _blobs;
    Vector2[] _blobBase;
    Camera _cam;

    public static void Create()
    {
        var go = new GameObject("SS Backdrop");
        go.AddComponent<SSBackdrop>();
    }

    void Awake()
    {
        Sprite soft = SSVisual.Soft;
        Material add = SSVisual.Additive;
        _layers = new Dot[Parallax.Length][];
        for (int l = 0; l < Parallax.Length; l++)
        {
            _layers[l] = new Dot[Counts[l]];
            for (int i = 0; i < Counts[l]; i++)
            {
                var g = new GameObject("Dust");
                g.transform.SetParent(transform, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = soft;
                if (add != null) sr.sharedMaterial = add;
                sr.sortingOrder = -105 + l;
                var d = new Dot
                {
                    T = g.transform, Sr = sr,
                    Base = new Vector2(Random.Range(-W, W) * 0.5f, Random.Range(-H, H) * 0.5f),
                    Twinkle = Random.Range(0f, 10f),
                    Size = Sizes[l] * Random.Range(0.6f, 1.4f),
                    Alpha = Random.Range(0.25f, 0.6f) * (0.5f + l * 0.25f)
                };
                g.transform.localScale = Vector3.one * d.Size;
                _layers[l][i] = d;
            }
        }
        _blobs = new SpriteRenderer[4];
        _blobBase = new Vector2[4];
        for (int i = 0; i < _blobs.Length; i++)
        {
            var g = new GameObject("Colour Cloud");
            g.transform.SetParent(transform, false);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = soft;
            if (add != null) sr.sharedMaterial = add;
            sr.sortingOrder = -110;
            g.transform.localScale = Vector3.one * Random.Range(12f, 18f);
            _blobs[i] = sr;
            _blobBase[i] = new Vector2(Random.Range(-10f, 10f), Random.Range(-6f, 6f));
        }
    }

    static float Wrap(float v, float size) { return Mathf.Repeat(v + size * 0.5f, size) - size * 0.5f; }

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;
        Vector2 c = _cam.transform.position;
        float t = Time.unscaledTime;
        Color heat = SSHeat.Grid;
        Color dustCol = Color.Lerp(Color.white, heat, 0.55f);

        _cam.clearFlags = CameraClearFlags.SolidColor;
        _cam.backgroundColor = Color.Lerp(_cam.backgroundColor, SSHeat.Background, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));

        for (int l = 0; l < _layers.Length; l++)
        {
            float par = Parallax[l];
            Vector2 drift = new Vector2(t * 0.08f * (l + 1), t * 0.03f);
            foreach (var d in _layers[l])
            {
                Vector2 rel = d.Base + drift - c * par;
                d.T.position = new Vector3(c.x + Wrap(rel.x, W), c.y + Wrap(rel.y, H), 6f);
                float tw = 0.65f + 0.35f * Mathf.Sin(t * 1.7f + d.Twinkle);
                d.Sr.color = new Color(dustCol.r, dustCol.g, dustCol.b, d.Alpha * tw * 0.55f);
            }
        }
        Color enemyCol = SSHeat.Enemy;
        for (int i = 0; i < _blobs.Length; i++)
        {
            Vector2 drift = new Vector2(Mathf.Sin(t * 0.05f + i * 1.7f) * 3f, Mathf.Cos(t * 0.04f + i) * 2f);
            Vector2 rel = _blobBase[i] + drift - c * 0.06f;
            _blobs[i].transform.position = new Vector3(c.x + Wrap(rel.x, 28f), c.y + Wrap(rel.y, 18f), 7f);
            Color bc = i % 2 == 0 ? heat : Color.Lerp(heat, enemyCol, 0.5f);
            _blobs[i].color = new Color(bc.r, bc.g, bc.b, 0.045f + 0.015f * Mathf.Sin(t * 0.3f + i));
        }
    }
}
