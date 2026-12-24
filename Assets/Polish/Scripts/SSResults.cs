using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// POLISH: the new game over screen - a results card that builds itself up piece by piece:
/// title (GAME OVER or NEW RECORD!), the time counting up, how close you were to your best, a medal that
/// stamps down, then kills / shots / accuracy / best combo, then TRY AGAIN [R] and MAIN MENU [ESC].
/// Click or press any key to skip the build-up. The buttons call the game's own RestartGame / GoToMainMenu.
/// </summary>
public class SSResults : MonoBehaviour
{
    public static SSResults Current { get; private set; }
    public static bool Shown => Current != null && Current._shown;

    GameManager _gm;
    bool _shown, _record, _skipped;
    float _t0, _score, _oldBest;
    int _medal;
    RectTransform _root, _card;
    CanvasGroup _group, _cardGroup;
    Image _dim, _flat;
    SSPanelRefs _panel;
    TextMeshProUGUI _title, _sub, _time, _compare, _medalName, _medalNext;
    RectTransform _medalRt;
    Image _medalHex, _medalLine, _medalStar, _medalGlow, _titleBar;
    readonly RectTransform[] _tiles = new RectTransform[4];
    readonly TextMeshProUGUI[] _tileVal = new TextMeshProUGUI[4];
    readonly float[] _tileTarget = new float[4];
    readonly string[] _tileFmt = new string[4];
    SSUiButton _retry, _menu;
    int _lastTally = -1;
    bool _stamped, _shownTitleSound;
    readonly bool[] _tileSound = new bool[4];

    public static void Show(GameManager gm, float score, float oldBest, bool record)
    {
        if (Current != null) return;
        var canvas = SSTheme.MakeCanvas("SS Results", 600, true);
        var r = canvas.gameObject.AddComponent<SSResults>();
        Current = r;
        r._gm = gm;
        r._score = score;
        r._oldBest = oldBest;
        r._record = record;
        r._medal = SSRank.Of(score);
        r._root = (RectTransform)canvas.transform;
        r._t0 = Time.unscaledTime;
        r._shown = true;
        r.Build();
    }

    void OnDestroy() { if (Current == this) Current = null; }

    static string Fmt(float s) { return s.ToString("F1", CultureInfo.InvariantCulture); }

    void Build()
    {
        _group = gameObject.AddComponent<CanvasGroup>();
        _dim = SSTheme.Img(_root, "ui_vignette", new Color(0.02f, 0.025f, 0.05f, 0f), "Dim");
        _dim.type = Image.Type.Simple;
        SSTheme.Fill(_dim.rectTransform);
        _flat = SSTheme.Img(_root, "ui_round", new Color(0.02f, 0.025f, 0.05f, 0f), "Dim Flat");
        _flat.type = Image.Type.Simple;
        _flat.sprite = null;
        SSTheme.Fill(_flat.rectTransform);
        _flat.raycastTarget = true; // blocks clicks to the game while the card is up

        Color accent = _record ? SSTheme.Gold : SSTheme.Red;
        _card = SSTheme.Place(SSTheme.Node("Card", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(860f, 700f));
        _cardGroup = _card.gameObject.AddComponent<CanvasGroup>();
        _panel = SSTheme.Panel(_card, "Panel", accent, true, false, 0.45f);
        SSTheme.Fill(_panel.Root);
        _panel.Fill.color = new Color(0.03f, 0.04f, 0.075f, 1f);

        // title strip
        _titleBar = SSTheme.Img(_card, "ui_band", SSTheme.A(accent, 0.22f), "Title Band");
        _titleBar.type = Image.Type.Simple;
        SSTheme.Place(_titleBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(820f, 96f));
        _title = SSTheme.Label(_card, _record ? "NEW RECORD!" : "GAME OVER", SSTheme.Heavy, 70f, _record ? SSTheme.Gold : Color.white, TextAlignmentOptions.Center, "Title");
        var gm = _record ? SSTheme.GlowGold : SSTheme.GlowRed;
        if (gm != null) _title.fontSharedMaterial = gm;
        _title.characterSpacing = 6f;
        SSTheme.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(820f, 90f));
        _sub = SSTheme.Label(_card, _record ? "YOU BEAT YOUR BEST TIME" : "YOU WERE CAUGHT", SSTheme.Bold, 20f, SSTheme.Dim, TextAlignmentOptions.Center, "Sub");
        _sub.characterSpacing = 26f;
        SSTheme.Place(_sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(820f, 28f));

        // medal (left)
        _medalRt = SSTheme.Place(SSTheme.Node("Medal", _card), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(170f, -262f), new Vector2(150f, 150f));
        Color mc = SSRank.Col(_medal);
        _medalGlow = SSTheme.Img(_medalRt, "ui_soft", SSTheme.A(mc, 0f), "Glow");
        SSTheme.Fill(_medalGlow.rectTransform, -70f);
        _medalHex = SSTheme.Img(_medalRt, "ui_hex", SSTheme.A(mc, _medal >= 0 ? 1f : 0.12f), "Hex");
        SSTheme.Fill(_medalHex.rectTransform);
        _medalLine = SSTheme.Img(_medalRt, "ui_hex_line", Color.Lerp(mc, Color.white, 0.5f), "Line");
        SSTheme.Fill(_medalLine.rectTransform, -8f);
        _medalStar = SSTheme.Img(_medalRt, "ui_star", _medal >= 0 ? SSTheme.A(SSTheme.DarkText, 0.7f) : SSTheme.A(mc, 0.6f), "Star");
        SSTheme.Fill(_medalStar.rectTransform, 42f);
        _medalName = SSTheme.Label(_card, SSRank.Name(_medal), SSTheme.Heavy, 30f, mc, TextAlignmentOptions.Center, "Medal Name");
        _medalName.characterSpacing = 10f;
        SSTheme.Place(_medalName.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(170f, -350f), new Vector2(300f, 36f));
        _medalNext = SSTheme.Label(_card, SSRank.NextHint(_score), SSTheme.Bold, 15f, SSTheme.Dim, TextAlignmentOptions.Center, "Next");
        _medalNext.characterSpacing = 8f;
        SSTheme.Place(_medalNext.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(170f, -388f), new Vector2(320f, 22f));

        // time (right)
        var cap = SSTheme.Label(_card, "TIME SURVIVED", SSTheme.Bold, 18f, SSTheme.Dim, TextAlignmentOptions.Left, "Time Caption");
        cap.characterSpacing = 24f;
        SSTheme.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(330f, -184f), new Vector2(480f, 26f));
        _time = SSTheme.Label(_card, "0.0", SSTheme.Heavy, 120f, _record ? SSTheme.Gold : Color.white, TextAlignmentOptions.Left, "Time");
        var tm = _record ? SSTheme.GlowGold : SSTheme.GlowWhite;
        if (tm != null) _time.fontSharedMaterial = tm;
        SSTheme.Place(_time.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(326f, -206f), new Vector2(500f, 130f));
        _compare = SSTheme.Label(_card, CompareText(), SSTheme.Bold, 22f, _record ? SSTheme.Gold : SSTheme.Text, TextAlignmentOptions.Left, "Compare");
        _compare.characterSpacing = 4f;
        SSTheme.Place(_compare.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -344f), new Vector2(500f, 30f));

        // stat tiles
        string[] icons = { "ic_kill", "ic_bullet", "ic_target", "ic_bolt" };
        string[] names = { "KILLS", "SHOTS", "ACCURACY", "BEST COMBO" };
        _tileTarget[0] = SSRun.Kills; _tileFmt[0] = "{0}";
        _tileTarget[1] = SSRun.Shots; _tileFmt[1] = "{0}";
        _tileTarget[2] = SSRun.Accuracy * 100f; _tileFmt[2] = "{0}%";
        _tileTarget[3] = SSRun.BestCombo; _tileFmt[3] = "x{0}";
        for (int i = 0; i < 4; i++)
        {
            var tile = SSTheme.Place(SSTheme.Node("Tile " + names[i], _card), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(120f + i * 206f, 230f), new Vector2(188f, 112f));
            var tp = SSTheme.Panel(tile, "Panel", SSHeat.AccentOf(Mathf.Min(SSHeat.Stage, 4)), false, true);
            SSTheme.Fill(tp.Root);
            tp.Fill.color = new Color(1f, 1f, 1f, 0.04f);
            tp.Line.color = new Color(1f, 1f, 1f, 0.14f);
            var ic = SSTheme.Img(tile, icons[i], SSTheme.A(i == 0 ? SSHeat.Enemy : SSTheme.Cyan, 0.9f), "Icon");
            SSTheme.Place(ic.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(26f, 26f));
            var nm = SSTheme.Label(tile, names[i], SSTheme.Bold, 14f, SSTheme.Dim, TextAlignmentOptions.Left, "Name");
            nm.characterSpacing = 12f;
            SSTheme.Place(nm.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -16f), new Vector2(140f, 22f));
            _tileVal[i] = SSTheme.Label(tile, "0", SSTheme.Heavy, 46f, Color.white, TextAlignmentOptions.Left, "Value");
            SSTheme.Place(_tileVal[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 8f), new Vector2(170f, 60f));
            _tiles[i] = tile;
            tile.localScale = Vector3.zero;
        }

        // buttons
        _retry = SSTheme.Button(_card, "TRY AGAIN", "ic_retry", new Vector2(390f, 84f), true, _record ? SSTheme.Gold : SSTheme.Green, "R", Retry);
        SSTheme.Place((RectTransform)_retry.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-202f, 70f), new Vector2(390f, 84f));
        _menu = SSTheme.Button(_card, "MAIN MENU", "ic_home", new Vector2(390f, 84f), false, SSTheme.Cyan, "ESC", Menu);
        SSTheme.Place((RectTransform)_menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(202f, 70f), new Vector2(390f, 84f));
        _retry.Appear = 0f;
        _menu.Appear = 0f;

        _cardGroup.alpha = 0f;
        _card.localScale = Vector3.zero;
    }

    string CompareText()
    {
        if (_record)
            return _oldBest > 0f ? "BEAT YOUR BEST BY " + Fmt(_score - _oldBest) + " S" : "FIRST RECORD SET!";
        float best = Mathf.Max(_oldBest, PlayerPrefs.GetFloat("BestTime", 0f));
        if (best <= 0f) return "";
        float diff = best - _score;
        if (diff < 0.05f) return "TIED YOUR BEST (" + Fmt(best) + " S)";
        return Fmt(diff) + " S SHORT OF YOUR BEST (" + Fmt(best) + ")";
    }

    void Retry()
    {
        if (_gm != null) _gm.RestartGame();
        else SSPolish.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void Menu()
    {
        if (_gm != null) _gm.GoToMainMenu();
        else SSPolish.LoadScene(0);
    }

    void Update()
    {
        float t = Time.unscaledTime - _t0;
        if (_skipped) t += 10f;
        float dt = Time.unscaledDeltaTime;

        // skip the build-up / keyboard shortcuts
        var kb = Keyboard.current;
        bool buttonsUp = t > 3.1f;
        if (kb != null)
        {
            if (buttonsUp && kb.rKey.wasPressedThisFrame) { SSAudio.Play("ss_click", 0.8f); Retry(); }
            else if (buttonsUp && kb.escapeKey.wasPressedThisFrame) { SSAudio.Play("ss_click", 0.8f); Menu(); }
            else if (!buttonsUp && t > 1.0f && kb.anyKey.wasPressedThisFrame) _skipped = true;
        }
        if (!buttonsUp && t > 1.0f && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) _skipped = true;

        // dim + card
        float dimK = SSTheme.Step(t, 0.3f, 0.6f);
        _dim.color = new Color(0.02f, 0.025f, 0.05f, dimK * 0.85f);
        _flat.color = new Color(0.02f, 0.025f, 0.05f, dimK * 0.45f);
        float ck = SSTheme.Step(t, 0.75f, 0.45f);
        _cardGroup.alpha = Mathf.Clamp01(ck * 3f);
        float cs = SSTheme.BackOut(ck);
        _card.localScale = new Vector3(cs, cs, 1f);
        _card.anchoredPosition = new Vector2(0f, 10f - (1f - SSTheme.EaseOut(ck)) * 60f);
        if (!_shownTitleSound && t >= 0.75f)
        {
            _shownTitleSound = true;
            SSAudio.Play("ss_panel", 0.7f, 0f);
            if (_record)
            {
                SSAudio.Play("ss_record", 0.8f, 0f);
                Camera cam = Camera.main;
                if (cam != null) SSFx.Confetti(cam.transform.position + Vector3.down * (cam.orthographicSize + 0.5f), cam.orthographicSize * cam.aspect);
            }
            else SSAudio.Play("ss_gameover", 0.7f, 0f);
        }
        Color accent = _record ? SSTheme.Gold : SSTheme.Red;
        _panel.SetAccent(accent, 0.35f + 0.15f * Mathf.Sin(Time.unscaledTime * (_record ? 5f : 2f)));
        float ts = 1f + Mathf.Sin(Time.unscaledTime * (_record ? 6f : 2.4f)) * (_record ? 0.03f : 0.012f);
        _title.rectTransform.localScale = new Vector3(ts, ts, 1f);
        _title.characterSpacing = Mathf.Lerp(30f, 6f, SSTheme.EaseOut(SSTheme.Step(t, 0.8f, 0.6f)));
        _titleBar.rectTransform.localScale = new Vector3(SSTheme.EaseOut(SSTheme.Step(t, 0.85f, 0.5f)), 1f, 1f);

        // time counts up
        float tk = SSTheme.EaseOut(SSTheme.Step(t, 1.0f, 0.9f));
        float shownTime = _score * tk;
        _time.text = Fmt(shownTime) + "<size=45%> S</size>";
        int tally = Mathf.FloorToInt(shownTime * 4f);
        if (tk > 0f && tk < 1f && tally != _lastTally) { _lastTally = tally; SSAudio.Play("ss_tally", 0.35f, 0.05f, 0.9f + tk * 0.5f, 0.04f); }
        _compare.alpha = SSTheme.Step(t, 1.9f, 0.4f);

        // medal stamps down
        float mk = SSTheme.Step(t, 2.05f, 0.28f);
        float ms = Mathf.Lerp(2.4f, 1f, SSTheme.EaseOut(mk));
        _medalRt.localScale = new Vector3(ms, ms, 1f) * (mk > 0f ? 1f : 0f);
        _medalRt.localRotation = Quaternion.Euler(0f, 0f, (1f - mk) * -25f);
        if (!_stamped && mk >= 1f)
        {
            _stamped = true;
            if (_medal >= 0) { SSAudio.Play("ss_medal", 0.85f, 0f); SSShake.Add(0.2f); }
            else SSAudio.Play("ss_tally", 0.6f, 0f, 0.6f);
        }
        float after = Time.unscaledTime - (_t0 + 2.33f) + (_skipped ? 10f : 0f);
        float glow = _medal >= 0 ? (after > 0f ? 0.35f + 0.25f * Mathf.Exp(-after * 2f) + 0.08f * Mathf.Sin(Time.unscaledTime * 3f) : 0f) : 0f;
        _medalGlow.color = SSTheme.A(SSRank.Col(_medal), glow);
        _medalName.alpha = SSTheme.Step(t, 2.3f, 0.3f);
        _medalNext.alpha = SSTheme.Step(t, 2.45f, 0.3f);

        // stat tiles pop in one after another and count up
        for (int i = 0; i < 4; i++)
        {
            float start = 2.4f + i * 0.13f;
            float k = SSTheme.Step(t, start, 0.3f);
            float s = SSTheme.BackOut(k);
            _tiles[i].localScale = new Vector3(s, s, 1f);
            float v = _tileTarget[i] * SSTheme.EaseOut(SSTheme.Step(t, start + 0.1f, 0.5f));
            _tileVal[i].text = (i == 2 && SSRun.Shots == 0) ? "—" : string.Format(_tileFmt[i], Mathf.RoundToInt(v));
            if (!_tileSound[i] && k > 0f) { _tileSound[i] = true; SSAudio.Play("ss_hover", 0.5f, 0f, 1f + i * 0.08f); }
        }

        // buttons
        _retry.Appear = SSTheme.BackOut(SSTheme.Step(t, 3.0f, 0.35f));
        _menu.Appear = SSTheme.BackOut(SSTheme.Step(t, 3.12f, 0.35f));
        _retry.Btn.interactable = _menu.Btn.interactable = t > 3.0f;
    }
}
