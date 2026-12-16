using UnityEngine;

/// <summary>
/// POLISH: a glowing bullet with a short light trail.
/// FINAL PASS: leaves a small wake in the living grid, and a bullet that hits nothing shrinks and fizzles out at
/// the end of its life instead of vanishing (its lifetime is not changed).
/// </summary>
public class SSBulletFx : MonoBehaviour
{
    private float _age, _life = 3f;
    private bool _fizzled;
    private Color _col = new Color(1f, 0.95f, 0.2f);
    private Vector3 _scale;

    void Start()
    {
        var b = GetComponent<Bullet>();
        if (b != null) _life = b.lifeTime;
        _scale = transform.localScale;
    }

    void Update()
    {
        _age += Time.deltaTime;
        SSGrid.Well(transform.position, 0.9f, 0.12f);
        float left = _life - _age;
        if (left < 0.3f)
        {
            float k = Mathf.Clamp01(left / 0.3f);
            transform.localScale = _scale * Mathf.Max(0.05f, k);
            if (!_fizzled && left < 0.04f)
            {
                _fizzled = true;
                SSFx.Fizzle(transform.position, _col);
            }
        }
    }

    void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        Color c = sr != null ? sr.color : new Color(1f, 0.95f, 0.2f);
        _col = c;
        if (sr != null)
        {
            sr.color = Color.Lerp(c, Color.white, 0.35f);
            sr.sortingOrder += 3;
            SSVisual.Glow(transform, c, 3.6f, 0.55f, sr.sortingOrder - 1);
        }
        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.12f;
        trail.minVertexDistance = 0.05f;
        trail.widthMultiplier = 0.26f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        trail.startColor = new Color(c.r, c.g, c.b, 0.9f);
        trail.endColor = new Color(c.r, c.g, c.b, 0f);
        Material line = Resources.Load<Material>("SSFx/ss_add_line");
        if (line != null) trail.sharedMaterial = line;
        trail.sortingOrder = sr != null ? sr.sortingOrder - 1 : 0;
        trail.numCapVertices = 2;
    }
}
