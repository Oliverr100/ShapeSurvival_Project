using UnityEngine;

/// <summary>
/// POLISH helpers for sprites: move a sprite onto a child "Visual" object (so it can turn, pop and recoil
/// without moving the physics body), and add a soft neon glow behind a shape.
/// </summary>
public static class SSVisual
{
    private static Sprite _soft, _nose;
    private static Material _add, _spriteDefault;

    /// <summary>FINAL PASS: the normal sprite material (it uses the sprite's colour, so flashes and tints show).</summary>
    public static Material SpriteDefault
    {
        get
        {
            if (_spriteDefault == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh != null) _spriteDefault = new Material(sh) { name = "SS Sprite Default" };
            }
            return _spriteDefault;
        }
    }

    /// <summary>True when the renderer uses a lit / emissive material (like NeonBlue / NeonRed) that ignores the sprite colour.</summary>
    static bool UsesNonSpriteMaterial(SpriteRenderer sr)
    {
        var m = sr.sharedMaterial;
        return m != null && m.shader != null && !m.shader.name.StartsWith("Sprites/") && !m.shader.name.Contains("2D");
    }

    /// <summary>The colour the shape really shows: for the neon materials that is their emission colour.</summary>
    public static Color SourceColor(SpriteRenderer sr)
    {
        if (UsesNonSpriteMaterial(sr))
        {
            var m = sr.sharedMaterial;
            if (m.HasProperty("_EmissionColor"))
            {
                Color e = m.GetColor("_EmissionColor");
                if (e.maxColorComponent > 0.05f) return new Color(Mathf.Clamp01(e.r), Mathf.Clamp01(e.g), Mathf.Clamp01(e.b), 1f);
            }
            if (m.HasProperty("_Color")) { Color c = m.GetColor("_Color"); c.a = 1f; return c; }
        }
        return sr.color;
    }

    public static Sprite Soft => _soft != null ? _soft : (_soft = Resources.Load<Sprite>("SSFx/ss_soft"));
    public static Sprite Nose => _nose != null ? _nose : (_nose = Resources.Load<Sprite>("SSFx/ss_nose"));
    public static Material Additive => _add != null ? _add : (_add = Resources.Load<Material>("SSFx/ss_add_sprite"));

    /// <summary>Copies the sprite to a child and hides the original renderer. Returns the child's renderer.</summary>
    public static SpriteRenderer Split(SpriteRenderer sr)
    {
        var go = new GameObject("Visual");
        go.transform.SetParent(sr.transform, false);
        var v = go.AddComponent<SpriteRenderer>();
        v.sprite = sr.sprite;
        v.color = sr.color;
        // FINAL PASS: the neon (Standard) materials ignore the sprite colour, so the copy uses the sprite material
        // with the same colour - then hit flashes, pop-ins and colour changes actually show
        if (UsesNonSpriteMaterial(sr) && SpriteDefault != null) { v.sharedMaterial = SpriteDefault; v.color = SourceColor(sr); }
        else v.sharedMaterial = sr.sharedMaterial;
        v.flipX = sr.flipX;
        v.flipY = sr.flipY;
        v.sortingLayerID = sr.sortingLayerID;
        v.sortingOrder = sr.sortingOrder + 2;
        v.drawMode = sr.drawMode;
        if (sr.drawMode != SpriteDrawMode.Simple) v.size = sr.size;
        sr.enabled = false;
        return v;
    }

    /// <summary>A soft additive glow behind a shape.</summary>
    public static SpriteRenderer Glow(Transform parent, Color c, float size, float alpha, int order)
    {
        if (Soft == null) return null;
        var go = new GameObject("Glow");
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * size;
        var g = go.AddComponent<SpriteRenderer>();
        g.sprite = Soft;
        if (Additive != null) g.sharedMaterial = Additive;
        g.color = new Color(c.r, c.g, c.b, alpha);
        g.sortingOrder = order;
        return g;
    }

    public static float Angle(Vector2 dir) { return Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; }

    public static float BackOut(float x)
    {
        x = Mathf.Clamp01(x);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
