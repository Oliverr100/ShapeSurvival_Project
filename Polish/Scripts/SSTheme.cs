using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A panel made of three layers: soft glow, dark fill and a thin neon line (chamfered corners).</summary>
public class SSPanelRefs
{
    public RectTransform Root;
    public Image Glow, Fill, Line;

    public void SetAccent(Color c, float glowAlpha = 0.35f)
    {
        if (Line != null) Line.color = new Color(c.r, c.g, c.b, Line.color.a);
        if (Glow != null) Glow.color = new Color(c.r, c.g, c.b, glowAlpha);
    }
}

/// <summary>
/// POLISH: the look of the new UI in one place - colours, the Oxanium font (3 weights), the UI sprites
/// (Assets/Polish/Resources/SSUI) and small helpers that build panels, labels and buttons from code.
/// Every screen uses these, so the whole game shares one style: dark glass panels with cut corners and neon lines.
/// </summary>
public static class SSTheme
{
    public static readonly Color Ink = new Color(0.03f, 0.04f, 0.075f, 0.88f);
    public static readonly Color InkSolid = new Color(0.025f, 0.033f, 0.06f, 1f);
    public static readonly Color Cyan = new Color(0.33f, 0.86f, 1f);
    public static readonly Color Gold = new Color(1f, 0.82f, 0.26f);
    public static readonly Color Red = new Color(1f, 0.27f, 0.33f);
    public static readonly Color Green = new Color(0.22f, 0.95f, 0.5f);
    public static readonly Color Text = new Color(0.93f, 0.97f, 1f);
    public static readonly Color Dim = new Color(0.56f, 0.65f, 0.76f);
    public static readonly Color DarkText = new Color(0.03f, 0.04f, 0.07f);

    static TMP_FontAsset _medium, _bold, _heavy;
    static Material _glowWhite, _glowCyan, _glowGold, _glowRed;
    static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

    public static TMP_FontAsset Medium => _medium != null ? _medium : (_medium = LoadFont("OxaniumMedium"));
    public static TMP_FontAsset Bold => _bold != null ? _bold : (_bold = LoadFont("OxaniumBold"));
    public static TMP_FontAsset Heavy => _heavy != null ? _heavy : (_heavy = LoadFont("OxaniumHeavy"));

    /// <summary>Heavy font with a soft neon glow baked into the material (white / cyan / gold / red).</summary>
    public static Material GlowWhite => _glowWhite != null ? _glowWhite : (_glowWhite = Resources.Load<Material>("SSUI/OxaniumHeavy Glow White"));
    public static Material GlowCyan => _glowCyan != null ? _glowCyan : (_glowCyan = Resources.Load<Material>("SSUI/OxaniumHeavy Glow Cyan"));
    public static Material GlowGold => _glowGold != null ? _glowGold : (_glowGold = Resources.Load<Material>("SSUI/OxaniumHeavy Glow Gold"));
    public static Material GlowRed => _glowRed != null ? _glowRed : (_glowRed = Resources.Load<Material>("SSUI/OxaniumHeavy Glow Red"));

    static TMP_FontAsset LoadFont(string name)
    {
        var f = Resources.Load<TMP_FontAsset>("SSUI/" + name);
        if (f == null)
        {
            Debug.LogWarning("[Polish] Missing font SSUI/" + name + " - run Tools > Polish > 1 - Set Up Polish.");
            f = TMP_Settings.defaultFontAsset;
        }
        return f;
    }

    public static Sprite Sp(string name)
    {
        if (_sprites.TryGetValue(name, out Sprite s) && s != null) return s;
        s = Resources.Load<Sprite>("SSUI/" + name);
        if (s == null) Debug.LogWarning("[Polish] Missing UI sprite SSUI/" + name + " - run Tools > Polish > 1 - Set Up Polish.");
        _sprites[name] = s;
        return s;
    }

    // ------------------------------------------------------------------ building blocks

    public static Canvas MakeCanvas(string name, int order, bool raycast = true)
    {
        var go = new GameObject(name);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        if (raycast) go.AddComponent<GraphicRaycaster>();
        return c;
    }

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>Stretch to the parent, optionally inset (negative = bigger than the parent).</summary>
    public static RectTransform Fill(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    public static Image Img(Transform parent, string sprite, Color c, string name = null)
    {
        var rt = Node(name ?? sprite, parent);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = Sp(sprite);
        im.color = c;
        im.raycastTarget = false;
        if (im.sprite != null && im.sprite.border.sqrMagnitude > 0f) im.type = Image.Type.Sliced;
        return im;
    }

    public static TextMeshProUGUI Label(Transform parent, string text, TMP_FontAsset font, float size, Color c,
                                        TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Label")
    {
        var rt = Node(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.color = c;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.text = text;
        return t;
    }

    public static SSPanelRefs Panel(Transform parent, string name, Color accent, bool glow = true, bool small = false, float glowAlpha = 0.35f)
    {
        var r = new SSPanelRefs { Root = Node(name, parent) };
        if (glow)
        {
            r.Glow = Img(r.Root, "ui_panel_glow", new Color(accent.r, accent.g, accent.b, glowAlpha), "Glow");
            Fill(r.Glow.rectTransform, -32f);
        }
        r.Fill = Img(r.Root, small ? "ui_chip" : "ui_panel", Ink, "Fill");
        Fill(r.Fill.rectTransform);
        r.Line = Img(r.Root, small ? "ui_chip_line" : "ui_panel_line", new Color(accent.r, accent.g, accent.b, 0.9f), "Line");
        Fill(r.Line.rectTransform);
        return r;
    }

    /// <summary>A key cap like [ESC] or [R].</summary>
    public static RectTransform KeyCap(Transform parent, string key, Color c, float height = 34f)
    {
        float w = Mathf.Max(height, 14f + key.Length * height * 0.36f);
        var root = Node("Key " + key, parent);
        root.sizeDelta = new Vector2(w, height);
        var bg = Img(root, "ui_round", new Color(c.r, c.g, c.b, 0.12f), "Bg");
        Fill(bg.rectTransform);
        var line = Img(root, "ui_round_line", new Color(c.r, c.g, c.b, 0.8f), "Line");
        Fill(line.rectTransform);
        var t = Label(root, key, Bold, height * 0.5f, c);
        Fill(t.rectTransform);
        return root;
    }

    /// <summary>A neon button: panel + icon + label (+ key cap). Primary buttons are filled with the accent colour.</summary>
    public static SSUiButton Button(Transform parent, string label, string icon, Vector2 size, bool primary, Color accent,
                                    string key, System.Action onClick)
    {
        var root = Node("Button " + label, parent);
        root.sizeDelta = size;
        var b = root.gameObject.AddComponent<SSUiButton>();
        b.Build(label, icon, primary, accent, key, onClick);
        return b;
    }

    // ------------------------------------------------------------------ small maths for animations

    public static float BackOut(float x) { return SSVisual.BackOut(x); }

    public static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

    public static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    /// <summary>0 before `start`, rises to 1 over `dur` seconds.</summary>
    public static float Step(float t, float start, float dur) { return Mathf.Clamp01((t - start) / Mathf.Max(0.0001f, dur)); }

    public static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
}
