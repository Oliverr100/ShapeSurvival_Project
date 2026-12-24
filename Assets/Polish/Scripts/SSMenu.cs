using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// POLISH: the new main menu (built at runtime; the original menu objects are only hidden, the scene file is untouched).
///  - animated "SHAPE SURVIVOR" title, tagline and neon buttons (PLAY / SETTINGS / QUIT)
///  - your best run with its medal, and the medal ladder (10 / 20 / 30 / 45 / 60 s)
///  - the controls, and a live demo of the game playing itself behind the menu (SSMenuDemo)
/// PLAY calls the menu's own MainMenu.PlayGame(). QUIT is hidden in the web build (browsers can't close the tab).
/// </summary>
public class SSMenu : MonoBehaviour
{
    MainMenu _menu;
    RectTransform _root, _titleRt, _bestRt, _ladderRt, _controlsRt, _creditRt;
    TextMeshProUGUI _title1, _title2, _tagline, _bestTime, _bestMedal, _bestNext;
    Image _shade, _rule, _bestHex, _bestHexLine, _bestStar;
    SSPanelRefs _bestPanel;
    SSUiButton _play, _settings, _quit;
    CanvasGroup _taglineGroup, _controlsGroup, _creditGroup, _bestGroup;
    readonly RectTransform[] _ladder = new RectTransform[5];
    float _born, _leaveT = -1f;
    float _best;

    public static void Create(MainMenu menu)
    {
        // hide the original menu UI and its particle effect (only at runtime)
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.GetComponentInParent<SSHost>() == null) c.gameObject.SetActive(false);
        foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (ps.GetComponentInParent<SSHost>() == null) ps.gameObject.SetActive(false);

        var canvas = SSTheme.MakeCanvas("SS Main Menu", 50, true);
        var m = canvas.gameObject.AddComponent<SSMenu>();
        m._menu = menu;
        m._root = (RectTransform)canvas.transform;
        m.Build();
    }

    static string Fmt(float s) { return s.ToString("F1", CultureInfo.InvariantCulture); }

    void Build()
    {
        _born = Time.unscaledTime;
        _best = PlayerPrefs.GetFloat("BestTime", 0f);

        // dark shade on the left so the text reads over the live demo
        _shade = SSTheme.Img(_root, "ui_hgrad", SSTheme.A(SSTheme.InkSolid, 0.95f), "Shade");
        _shade.type = Image.Type.Simple;
        _shade.rectTransform.anchorMin = new Vector2(0f, 0f);
        _shade.rectTransform.anchorMax = new Vector2(0f, 1f);
        _shade.rectTransform.pivot = new Vector2(0f, 0.5f);
        _shade.rectTransform.sizeDelta = new Vector2(1250f, 0f);
        _shade.rectTransform.anchoredPosition = Vector2.zero;

        // ---------------- title
        _titleRt = SSTheme.Place(SSTheme.Node("Title", _root), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(128f, 250f), new Vector2(1100f, 330f));
        _title1 = SSTheme.Label(_titleRt, "SHAPE", SSTheme.Heavy, 150f, Color.white, TextAlignmentOptions.Left, "Shape");
        if (SSTheme.GlowWhite != null) _title1.fontSharedMaterial = SSTheme.GlowWhite;
        _title1.characterSpacing = 8f;
        SSTheme.Place(_title1.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1100f, 160f));
        var fx1 = _title1.gameObject.AddComponent<SSTitleFx>();
        fx1.Delay = 0.25f;
        _title2 = SSTheme.Label(_titleRt, "SURVIVOR", SSTheme.Heavy, 150f, SSTheme.Cyan, TextAlignmentOptions.Left, "Survivor");
        if (SSTheme.GlowCyan != null) _title2.fontSharedMaterial = SSTheme.GlowCyan;
        _title2.characterSpacing = 8f;
        SSTheme.Place(_title2.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -140f), new Vector2(1100f, 160f));
        var fx2 = _title2.gameObject.AddComponent<SSTitleFx>();
        fx2.Delay = 0.5f;
        fx2.Phase = 2f;

        _rule = SSTheme.Img(_root, "ui_hgrad", SSTheme.A(SSTheme.Cyan, 0.8f), "Rule");
        _rule.type = Image.Type.Simple;
        SSTheme.Place(_rule.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, 76f), new Vector2(680f, 3f));
        _tagline = SSTheme.Label(_root, "SURVIVE THE SWARM   ·   ONE HIT AND YOU'RE OUT", SSTheme.Bold, 22f, SSTheme.Dim, TextAlignmentOptions.Left, "Tagline");
        _tagline.characterSpacing = 14f;
        SSTheme.Place(_tagline.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, 46f), new Vector2(1000f, 32f));
        _taglineGroup = _tagline.gameObject.AddComponent<CanvasGroup>();

        // ---------------- buttons
        _play = SSTheme.Button(_root, "PLAY", "ic_play", new Vector2(470f, 100f), true, SSTheme.Green, "ENTER", Play);
        SSTheme.Place((RectTransform)_play.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, -60f), new Vector2(470f, 100f));
        _settings = SSTheme.Button(_root, "SETTINGS", "ic_gear", new Vector2(470f, 76f), false, SSTheme.Cyan, null, () => SSSettingsPanel.Open(null));
        SSTheme.Place((RectTransform)_settings.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, -170f), new Vector2(470f, 76f));
        _quit = SSTheme.Button(_root, "QUIT", "ic_exit", new Vector2(470f, 76f), false, SSTheme.Cyan, null, Quit);
        SSTheme.Place((RectTransform)_quit.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(136f, -262f), new Vector2(470f, 76f));
        if (Application.platform == RuntimePlatform.WebGLPlayer) _quit.gameObject.SetActive(false);
        _play.Appear = _settings.Appear = _quit.Appear = 0f;

        // ---------------- best run card (top right)
        _bestRt = SSTheme.Place(SSTheme.Node("Best Run", _root), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -80f), new Vector2(440f, 220f));
        _bestGroup = _bestRt.gameObject.AddComponent<CanvasGroup>();
        int medal = SSRank.Of(_best);
        Color mc = SSRank.Col(medal);
        _bestPanel = SSTheme.Panel(_bestRt, "Panel", medal >= 0 ? mc : SSTheme.Cyan, true, false, 0.3f);
        SSTheme.Fill(_bestPanel.Root);
        var cap = SSTheme.Label(_bestRt, "BEST RUN", SSTheme.Bold, 18f, SSTheme.Dim, TextAlignmentOptions.Left, "Caption");
        cap.characterSpacing = 26f;
        SSTheme.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -22f), new Vector2(300f, 26f));
        _bestTime = SSTheme.Label(_bestRt, _best > 0f ? Fmt(_best) + "<size=45%> S</size>" : "—", SSTheme.Heavy, 84f, Color.white, TextAlignmentOptions.Left, "Time");
        if (SSTheme.GlowWhite != null) _bestTime.fontSharedMaterial = SSTheme.GlowWhite;
        SSTheme.Place(_bestTime.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -46f), new Vector2(300f, 96f));
        _bestNext = SSTheme.Label(_bestRt, _best > 0f ? SSRank.NextHint(_best) : "NO RUNS YET  ·  10 S FOR BRONZE", SSTheme.Bold, 15f, SSTheme.Dim, TextAlignmentOptions.Left, "Next");
        _bestNext.characterSpacing = 10f;
        SSTheme.Place(_bestNext.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 22f), new Vector2(400f, 22f));
        var hexRt = SSTheme.Place(SSTheme.Node("Medal", _bestRt), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-82f, -98f), new Vector2(104f, 104f));
        var glow = SSTheme.Img(hexRt, "ui_soft", SSTheme.A(mc, medal >= 0 ? 0.35f : 0f), "Glow");
        SSTheme.Fill(glow.rectTransform, -40f);
        _bestHex = SSTheme.Img(hexRt, "ui_hex", SSTheme.A(mc, medal >= 0 ? 1f : 0.12f), "Hex");
        SSTheme.Fill(_bestHex.rectTransform);
        _bestHexLine = SSTheme.Img(hexRt, "ui_hex_line", Color.Lerp(mc, Color.white, 0.45f), "Line");
        SSTheme.Fill(_bestHexLine.rectTransform, -6f);
        _bestStar = SSTheme.Img(hexRt, "ui_star", medal >= 0 ? SSTheme.A(SSTheme.DarkText, 0.7f) : SSTheme.A(mc, 0.5f), "Star");
        SSTheme.Fill(_bestStar.rectTransform, 30f);
        _bestMedal = SSTheme.Label(_bestRt, SSRank.Name(medal), SSTheme.Bold, 15f, mc, TextAlignmentOptions.Center, "Medal Name");
        _bestMedal.characterSpacing = 10f;
        SSTheme.Place(_bestMedal.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-82f, -168f), new Vector2(160f, 22f));

        // medal ladder
        _ladderRt = SSTheme.Place(SSTheme.Node("Medal Ladder", _root), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -324f), new Vector2(440f, 96f));
        for (int i = 0; i < 5; i++)
        {
            bool got = _best >= SSRank.At[i];
            var cell = SSTheme.Place(SSTheme.Node("Rank " + i, _ladderRt), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(44f + i * 88f, -30f), new Vector2(58f, 58f));
            var h = SSTheme.Img(cell, "ui_hex", SSTheme.A(SSRank.Cols[i], got ? 1f : 0.1f), "Hex");
            SSTheme.Fill(h.rectTransform);
            var hl = SSTheme.Img(cell, "ui_hex_line", SSTheme.A(SSRank.Cols[i], got ? 0.9f : 0.45f), "Line");
            SSTheme.Fill(hl.rectTransform);
            var st = SSTheme.Img(cell, "ui_star", got ? SSTheme.A(SSTheme.DarkText, 0.7f) : SSTheme.A(SSRank.Cols[i], 0.35f), "Star");
            SSTheme.Fill(st.rectTransform, 16f);
            var lab = SSTheme.Label(_ladderRt, SSRank.At[i].ToString("0") + " s", SSTheme.Bold, 15f, got ? SSRank.Cols[i] : SSTheme.Dim, TextAlignmentOptions.Center, "At " + i);
            SSTheme.Place(lab.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(44f + i * 88f, -78f), new Vector2(80f, 22f));
            _ladder[i] = cell;
            cell.localScale = Vector3.zero;
        }

        // ---------------- controls (bottom left)
        _controlsRt = SSTheme.Place(SSTheme.Node("Controls", _root), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(136f, 56f), new Vector2(1100f, 44f));
        _controlsGroup = _controlsRt.gameObject.AddComponent<CanvasGroup>();
        float x = 0f;
        x = AddKeys(x, new[] { "W", "A", "S", "D" }, "MOVE");
        x = AddKeys(x, new[] { "MOUSE" }, "AIM");
        x = AddKeys(x, new[] { "CLICK" }, "SHOOT");
        AddKeys(x, new[] { "ESC" }, "PAUSE");

        // ---------------- credit (bottom right)
        _creditRt = SSTheme.Place(SSTheme.Node("Credit", _root), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 50f), new Vector2(600f, 54f));
        _creditGroup = _creditRt.gameObject.AddComponent<CanvasGroup>();
        var c1 = SSTheme.Label(_creditRt, "A GAME BY OLIVER TONG", SSTheme.Bold, 17f, SSTheme.Text, TextAlignmentOptions.Right, "By");
        c1.characterSpacing = 16f;
        SSTheme.Place(c1.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(600f, 26f));
        var c2 = SSTheme.Label(_creditRt, "FINAL POLISH EDITION", SSTheme.Bold, 14f, SSTheme.Dim, TextAlignmentOptions.Right, "Edition");
        c2.characterSpacing = 16f;
        SSTheme.Place(c2.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(600f, 22f));
    }

    float AddKeys(float x, string[] keys, string action)
    {
        foreach (var k in keys)
        {
            var cap = SSTheme.KeyCap(_controlsRt, k, SSTheme.Text, 38f);
            cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(0f, 0.5f);
            cap.anchoredPosition = new Vector2(x, 0f);
            x += cap.sizeDelta.x + 6f;
        }
        var t = SSTheme.Label(_controlsRt, action, SSTheme.Bold, 17f, SSTheme.Dim, TextAlignmentOptions.Left, action);
        t.characterSpacing = 14f;
        SSTheme.Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x + 6f, 0f), new Vector2(200f, 30f));
        return x + 6f + t.preferredWidth + 40f;
    }

    void Play()
    {
        if (_leaveT >= 0f) return;
        _leaveT = Time.unscaledTime;
        SSAudio.Play("ss_go", 0.6f, 0f);
        SSMusic.FadeOut(0.45f);
        if (SSGrid.Current != null) SSGrid.Ripple(new Vector2(3.2f, 0f), 2f, 16f, 1.4f);
        if (_menu != null) _menu.PlayGame();
        else SSPolish.LoadScene(1);
    }

    void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        Debug.Log("[Polish] QUIT pressed (the editor keeps running).");
#endif
    }

    void Update()
    {
        float t = Time.unscaledTime - _born;
        float now = Time.unscaledTime;
        SSHeat.OverrideLevel = 0.8f - 0.8f * Mathf.Cos(t * 0.1f); // the menu slowly drifts cyan -> violet -> back

        var kb = Keyboard.current;
        if (kb != null && !SSSettingsPanel.IsOpen && t > 0.8f && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            Play();

        _shade.color = SSTheme.A(SSTheme.InkSolid, 0.95f * SSTheme.Step(t, 0f, 0.6f));
        _rule.rectTransform.localScale = new Vector3(SSTheme.EaseOut(SSTheme.Step(t, 0.9f, 0.6f)), 1f, 1f);
        _rule.color = SSTheme.A(SSHeat.Accent, 0.8f);
        _taglineGroup.alpha = SSTheme.Step(t, 1.0f, 0.5f);
        _tagline.characterSpacing = Mathf.Lerp(40f, 14f, SSTheme.EaseOut(SSTheme.Step(t, 1.0f, 0.8f)));

        float leave = _leaveT >= 0f ? SSTheme.EaseInOut((now - _leaveT) / 0.4f) : 0f;
        _play.Appear = SSTheme.BackOut(SSTheme.Step(t, 1.05f, 0.4f));
        _settings.Appear = SSTheme.BackOut(SSTheme.Step(t, 1.15f, 0.4f));
        _quit.Appear = SSTheme.BackOut(SSTheme.Step(t, 1.25f, 0.4f));
        SlideX(_play, 136f, t, 1.05f, leave);
        SlideX(_settings, 136f, t, 1.15f, leave);
        SlideX(_quit, 136f, t, 1.25f, leave);

        float bk = SSTheme.EaseOut(SSTheme.Step(t, 0.8f, 0.6f));
        _bestRt.anchoredPosition = new Vector2(Mathf.Lerp(520f, -80f, bk) + leave * 600f, -80f);
        _bestGroup.alpha = bk;
        for (int i = 0; i < 5; i++)
        {
            float k = SSTheme.BackOut(SSTheme.Step(t, 1.2f + i * 0.08f, 0.35f));
            float wob = _best >= SSRank.At[i] ? 1f + 0.05f * Mathf.Sin(now * 3f + i) : 1f;
            _ladder[i].localScale = new Vector3(k * wob, k * wob, 1f);
        }
        _controlsGroup.alpha = SSTheme.Step(t, 1.5f, 0.6f) * (1f - leave);
        _creditGroup.alpha = SSTheme.Step(t, 1.7f, 0.6f) * (1f - leave);
        _bestPanel.SetAccent(_best > 0f ? SSRank.Col(SSRank.Of(_best)) : SSHeat.Accent, 0.25f + 0.1f * Mathf.Sin(now * 1.6f));
        _titleRt.anchoredPosition = new Vector2(128f - leave * 80f, 250f);
        _title2.color = Color.Lerp(SSTheme.Cyan, SSHeat.Accent, 0.5f);
    }

    static void SlideX(SSUiButton b, float x, float t, float start, float leave)
    {
        var rt = (RectTransform)b.transform;
        float k = SSTheme.EaseOut(SSTheme.Step(t, start, 0.45f));
        rt.anchoredPosition = new Vector2(Mathf.Lerp(x - 260f, x, k) - leave * 700f, rt.anchoredPosition.y);
    }
}
