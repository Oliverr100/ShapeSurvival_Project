using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// POLISH: the Settings panel (from the main menu and the pause menu). Volume sliders and on/off switches;
/// everything applies immediately and is saved. Nothing here changes the rules of the game.
/// </summary>
public class SSSettingsPanel : MonoBehaviour
{
    public static SSSettingsPanel Current { get; private set; }
    public static bool IsOpen => Current != null && Current._open;

    bool _open;
    float _k, _openedAt;
    RectTransform _root, _card;
    CanvasGroup _group;
    System.Action _onClose;
    readonly System.Collections.Generic.List<RectTransform> _rows = new System.Collections.Generic.List<RectTransform>();
    readonly System.Collections.Generic.List<CanvasGroup> _rowGroups = new System.Collections.Generic.List<CanvasGroup>();
    /// <summary>The frame the panel closed on (so the same ESC press does not also close the pause menu).</summary>
    public static int ClosedFrame = -1;
    SSUiButton _done;

    public static void Open(System.Action onClose)
    {
        if (Current == null)
        {
            var canvas = SSTheme.MakeCanvas("SS Settings", 800, true);
            Current = canvas.gameObject.AddComponent<SSSettingsPanel>();
            Current._root = (RectTransform)canvas.transform;
            Current.Build();
        }
        Current._onClose = onClose;
        Current.Show();
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void Build()
    {
        _group = gameObject.AddComponent<CanvasGroup>();
        var dim = SSTheme.Img(_root, "ui_round", new Color(0.02f, 0.025f, 0.05f, 0.75f), "Dim");
        dim.type = Image.Type.Simple;
        dim.sprite = null;
        dim.raycastTarget = true;
        SSTheme.Fill(dim.rectTransform);

        _card = SSTheme.Place(SSTheme.Node("Card", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 860f));
        var panel = SSTheme.Panel(_card, "Panel", SSTheme.Cyan, true, false, 0.4f);
        SSTheme.Fill(panel.Root);
        panel.Fill.color = new Color(0.03f, 0.04f, 0.075f, 0.97f);
        var icon = SSTheme.Img(_card, "ic_gear", SSTheme.Cyan, "Icon");
        SSTheme.Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(70f, -66f), new Vector2(44f, 44f));
        var title = SSTheme.Label(_card, "SETTINGS", SSTheme.Heavy, 56f, Color.white, TextAlignmentOptions.Left, "Title");
        if (SSTheme.GlowCyan != null) title.fontSharedMaterial = SSTheme.GlowCyan;
        SSTheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(110f, -66f), new Vector2(600f, 70f));

        float y = -150f;
        AddHeader("SOUND", ref y);
        AddSlider("MUSIC", SSSettings.Music, v => { SSSettings.Music = v; SSSettings.Apply(); }, ref y);
        AddSlider("SOUND EFFECTS", SSSettings.Sfx, v => { SSSettings.Sfx = v; SSSettings.Apply(); }, ref y);
        AddHeader("SCREEN", ref y);
        AddToggle("SCREEN SHAKE", SSSettings.Shake, v => { SSSettings.Shake = v; SSSettings.Apply(); }, ref y);
        AddToggle("SCREEN FLASHES", SSSettings.Flashes, v => { SSSettings.Flashes = v; SSSettings.Apply(); }, ref y);
        AddToggle("COLOUR-BLIND PLAYER (BLUE)", SSSettings.ColorBlind, v => { SSSettings.ColorBlind = v; SSSettings.Apply(); }, ref y);
        AddHeader("HELP", ref y);
        AddToggle("3-2-1 COUNTDOWN AT START", SSSettings.Countdown, v => { SSSettings.Countdown = v; SSSettings.Apply(); }, ref y);
        AddToggle("CAMERA LOOKS TOWARD AIM", SSSettings.CamLean, v => { SSSettings.CamLean = v; SSSettings.Apply(); }, ref y);
        AddToggle("OFF-SCREEN ENEMY ARROWS", SSSettings.EdgeArrows, v => { SSSettings.EdgeArrows = v; SSSettings.Apply(); }, ref y);

        _done = SSTheme.Button(_card, "DONE", "ic_play", new Vector2(320f, 76f), true, SSTheme.Cyan, "ESC", Close);
        SSTheme.Place((RectTransform)_done.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(320f, 76f));
        _card.gameObject.SetActive(false);
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
    }

    void AddHeader(string text, ref float y)
    {
        y -= 8f;
        var t = SSTheme.Label(_card, text, SSTheme.Bold, 16f, SSTheme.Cyan, TextAlignmentOptions.Left, "Header " + text);
        t.characterSpacing = 30f;
        SSTheme.Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(64f, y), new Vector2(400f, 24f));
        var line = SSTheme.Img(_card, "ui_hgrad", SSTheme.A(SSTheme.Cyan, 0.35f), "Rule");
        line.type = Image.Type.Simple;
        SSTheme.Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(64f + t.preferredWidth + 18f, y), new Vector2(560f - t.preferredWidth, 2f));
        AddRow(t.rectTransform);
        AddRow(line.rectTransform);
        y -= 36f;
    }

    RectTransform Row(string label, ref float y)
    {
        var row = SSTheme.Place(SSTheme.Node("Row " + label, _card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(700f, 56f));
        var bg = SSTheme.Img(row, "ui_chip", new Color(1f, 1f, 1f, 0.035f), "Bg");
        SSTheme.Fill(bg.rectTransform);
        var t = SSTheme.Label(row, label, SSTheme.Bold, 21f, SSTheme.Text, TextAlignmentOptions.Left, "Label");
        t.characterSpacing = 6f;
        SSTheme.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(420f, 40f));
        AddRow(row);
        y -= 64f;
        return row;
    }

    void AddRow(RectTransform rt)
    {
        _rows.Add(rt);
        _rowGroups.Add(rt.gameObject.AddComponent<CanvasGroup>());
    }

    void AddSlider(string label, float value, System.Action<float> changed, ref float y)
    {
        var row = Row(label, ref y);
        var s = SSSlider.Make(row, value, SSTheme.Cyan, changed);
        var rt = (RectTransform)s.transform;
        SSTheme.Place(rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(380f, 44f));
    }

    void AddToggle(string label, bool value, System.Action<bool> changed, ref float y)
    {
        var row = Row(label, ref y);
        var t = SSToggle.Make(row, value, SSTheme.Cyan, changed);
        var rt = (RectTransform)t.transform;
        SSTheme.Place(rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(170f, 44f));
    }

    void Show()
    {
        _open = true;
        _openedAt = Time.unscaledTime;
        _card.gameObject.SetActive(true);
        _group.blocksRaycasts = true;
        SSAudio.Play("ss_panel", 0.6f, 0f);
    }

    public void Close()
    {
        if (!_open) return;
        _open = false;
        _group.blocksRaycasts = false;
        ClosedFrame = Time.frameCount;
        SSAudio.Play("ss_resume", 0.5f, 0f);
        if (_onClose != null) _onClose();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (_open && kb != null && kb.escapeKey.wasPressedThisFrame && Time.unscaledTime - _openedAt > 0.1f) Close();
        float dt = Time.unscaledDeltaTime;
        _k = Mathf.MoveTowards(_k, _open ? 1f : 0f, dt * (_open ? 5f : 7f));
        _group.alpha = SSTheme.EaseOut(_k);
        if (!_open && _k <= 0f)
        {
            if (_card.gameObject.activeSelf) _card.gameObject.SetActive(false);
            return;
        }
        float cs = _open ? SSTheme.BackOut(_k) : SSTheme.EaseOut(_k);
        _card.localScale = new Vector3(cs, cs, 1f);
        float t = Time.unscaledTime - _openedAt;
        for (int i = 0; i < _rows.Count; i++)
        {
            float k = _open ? SSTheme.EaseOut(SSTheme.Step(t, 0.08f + i * 0.025f, 0.3f)) : 1f;
            var rt = _rows[i];
            if (rt.name.StartsWith("Row")) rt.anchoredPosition = new Vector2((1f - k) * 60f, rt.anchoredPosition.y);
            _rowGroups[i].alpha = k;
        }
        _done.Appear = _open ? SSTheme.BackOut(SSTheme.Step(t, 0.35f, 0.3f)) : 1f;
    }
}
