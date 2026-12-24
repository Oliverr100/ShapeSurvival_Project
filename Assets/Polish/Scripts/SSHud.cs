using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POLISH: the new in-game HUD (replaces the plain "Time:" / "Best:" texts while the polish is on).
///  - top centre: big survival timer in a neon panel, a bar that fills toward your best time, your current medal
///  - top left: the arena stage (it heats up every 15 s) with 5 pips
///  - top right: kills and the kill combo (kills less than 1.5 s apart)
///  - centre: 3-2-1 countdown, milestone banners, combo pop-ups, "NEW RECORD!" chip
/// The timer still pulses every second (big pulse every 10 s) like the first polish pass.
/// </summary>
public class SSHud : MonoBehaviour
{
    public static SSHud Current { get; private set; }
    public static bool Counting => Current != null && Current._counting;
    public float BestAtStart => _bestAtStart;

    static readonly int[] Milestones = { 15, 30, 45, 60, 90, 120, 150, 180, 240, 300 };

    GameManager _gm;
    RectTransform _root;
    CanvasGroup _group;
    float _score, _bestAtStart, _born;
    bool _recordShown, _counting, _hidden;
    int _lastSecond = -1, _medal = -1, _stage, _milestoneIdx;
    float _tick, _bigPulse, _killPunch, _stagePunch, _medalPunch;
    float _countStart = -10f;
    int _countStep = -1;
    float _surviveT = -10f;

    SSPanelRefs _timerPanel, _stagePanel, _killPanel;
    RectTransform _timerRt, _stageRt, _killRt, _bestRt, _medalRt, _recordRt, _comboRt, _hintRt, _bannerRt, _countRt;
    TextMeshProUGUI _timeText, _timeLabel, _bestLeft, _bestRight, _medalName, _stageNum, _stageName, _killNum, _killLabel,
                    _comboText, _comboSub, _bannerTitle, _bannerSub, _countText, _countHint, _recordText;
    Image _bestFill, _bestTrack, _medalHex, _medalLine, _medalStar, _medalGlow, _comboFill, _comboBg, _bannerBand, _bannerStripes, _countRing, _killIcon;
    readonly Image[] _pips = new Image[5];
    readonly Image[] _pipFill = new Image[5];
    CanvasGroup _hintGroup, _comboGroup, _bannerGroup, _countGroup, _recordGroup;
    float _comboShow, _recordT = -10f, _bannerT = -10f, _comboPop;
    int _comboShownValue;

    RectTransform _floatRoot;
    bool _surviveFired;
    readonly TextMeshProUGUI[] _floaters = new TextMeshProUGUI[8];
    readonly Vector3[] _floatWorld = new Vector3[8];
    readonly float[] _floatT = { -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f };
    int _floatNext;

    // ------------------------------------------------------------------ setup

    public static SSHud Create(GameManager gm)
    {
        var canvas = SSTheme.MakeCanvas("SS HUD", 100, false);
        var hud = canvas.gameObject.AddComponent<SSHud>();
        hud._gm = gm;
        hud._root = (RectTransform)canvas.transform;
        hud._group = canvas.gameObject.AddComponent<CanvasGroup>();
        hud._group.blocksRaycasts = false;
        hud._group.interactable = false;
        Current = hud;
        hud.Build();
        return hud;
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void Build()
    {
        _born = Time.unscaledTime;
        _bestAtStart = PlayerPrefs.GetFloat("BestTime", 0f);

        // the original texts stay in the scene (GameManager still writes to them) but are hidden
        if (_gm.scoreText != null) _gm.scoreText.enabled = false;
        if (_gm.bestTimeText != null) _gm.bestTimeText.enabled = false;

        SSDanger.Create(_root); // red edge glow + off-screen arrows, drawn under everything else

        Color acc = SSHeat.AccentOf(0);

        // ---------------- timer (top centre)
        _timerPanel = SSTheme.Panel(_root, "Timer", acc, true, false, 0.4f);
        _timerRt = SSTheme.Place(_timerPanel.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(340f, 122f));
        _timeLabel = SSTheme.Label(_timerRt, "SURVIVED", SSTheme.Bold, 17f, SSTheme.Dim, TextAlignmentOptions.Center, "Caption");
        _timeLabel.characterSpacing = 30f;
        SSTheme.Place(_timeLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(300f, 24f));
        _timeText = SSTheme.Label(_timerRt, "0.0", SSTheme.Heavy, 74f, SSTheme.Text, TextAlignmentOptions.Center, "Time");
        if (SSTheme.GlowWhite != null) _timeText.fontSharedMaterial = SSTheme.GlowWhite;
        SSTheme.Place(_timeText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(320f, 84f));

        // best-time bar under the timer
        _bestRt = SSTheme.Place(SSTheme.Node("Best Bar", _root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(340f, 40f));
        _bestTrack = SSTheme.Img(_bestRt, "ui_pill", new Color(1f, 1f, 1f, 0.12f), "Track");
        SSTheme.Place(_bestTrack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(340f, 8f));
        _bestFill = SSTheme.Img(_bestTrack.rectTransform, "ui_pill", acc, "Fill");
        _bestFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        _bestFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        _bestFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        _bestFill.rectTransform.anchoredPosition = Vector2.zero;
        _bestLeft = SSTheme.Label(_bestRt, "", SSTheme.Bold, 16f, SSTheme.Dim, TextAlignmentOptions.Left, "Best");
        _bestLeft.characterSpacing = 8f;
        SSTheme.Place(_bestLeft.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -12f), new Vector2(200f, 24f));
        _bestRight = SSTheme.Label(_bestRt, "", SSTheme.Bold, 16f, SSTheme.Text, TextAlignmentOptions.Right, "To Beat");
        _bestRight.characterSpacing = 8f;
        SSTheme.Place(_bestRight.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -12f), new Vector2(200f, 24f));

        // medal (to the right of the timer)
        _medalRt = SSTheme.Place(SSTheme.Node("Medal", _root), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(226f, -70f), new Vector2(70f, 70f));
        _medalGlow = SSTheme.Img(_medalRt, "ui_soft", SSTheme.A(SSRank.None, 0f), "Glow");
        SSTheme.Fill(_medalGlow.rectTransform, -40f);
        _medalHex = SSTheme.Img(_medalRt, "ui_hex", SSTheme.A(SSRank.None, 0.15f), "Hex");
        SSTheme.Fill(_medalHex.rectTransform);
        _medalLine = SSTheme.Img(_medalRt, "ui_hex_line", SSTheme.A(SSRank.None, 0.8f), "Line");
        SSTheme.Fill(_medalLine.rectTransform);
        _medalStar = SSTheme.Img(_medalRt, "ui_star", SSTheme.A(SSRank.None, 0.6f), "Star");
        SSTheme.Fill(_medalStar.rectTransform, 20f);
        _medalName = SSTheme.Label(_root, "NO MEDAL", SSTheme.Bold, 15f, SSTheme.Dim, TextAlignmentOptions.Center, "Medal Name");
        _medalName.characterSpacing = 10f;
        SSTheme.Place(_medalName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(226f, -110f), new Vector2(160f, 22f));

        // NEW RECORD chip
        _recordRt = SSTheme.Place(SSTheme.Node("Record Chip", _root), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -232f), new Vector2(330f, 58f));
        _recordGroup = _recordRt.gameObject.AddComponent<CanvasGroup>();
        var rp = SSTheme.Panel(_recordRt, "Panel", SSTheme.Gold, true, true, 0.6f);
        SSTheme.Fill(rp.Root);
        rp.Fill.color = SSTheme.Gold;
        rp.Line.color = SSTheme.A(Color.white, 0.6f);
        var rstar = SSTheme.Img(_recordRt, "ui_star", SSTheme.DarkText, "Star");
        SSTheme.Place(rstar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(36f, 0f), new Vector2(30f, 30f));
        _recordText = SSTheme.Label(_recordRt, "NEW RECORD!", SSTheme.Heavy, 30f, SSTheme.DarkText, TextAlignmentOptions.Center, "Text");
        _recordText.characterSpacing = 6f;
        SSTheme.Fill(_recordText.rectTransform);
        _recordText.rectTransform.offsetMin = new Vector2(40f, 0f);
        _recordGroup.alpha = 0f;

        // ---------------- stage (top left)
        _stagePanel = SSTheme.Panel(_root, "Stage", acc, true, false, 0.25f);
        _stageRt = SSTheme.Place(_stagePanel.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -26f), new Vector2(330f, 106f));
        _stageNum = SSTheme.Label(_stageRt, "STAGE 1 / 5", SSTheme.Bold, 17f, SSTheme.Dim, TextAlignmentOptions.Left, "Stage");
        _stageNum.characterSpacing = 18f;
        SSTheme.Place(_stageNum.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(290f, 24f));
        _stageName = SSTheme.Label(_stageRt, "CALM", SSTheme.Heavy, 34f, acc, TextAlignmentOptions.Left, "Name");
        _stageName.characterSpacing = 4f;
        SSTheme.Place(_stageName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -38f), new Vector2(290f, 40f));
        for (int i = 0; i < 5; i++)
        {
            _pips[i] = SSTheme.Img(_stageRt, "ui_pill", new Color(1f, 1f, 1f, 0.12f), "Pip " + i);
            SSTheme.Place(_pips[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(24f + i * 58f, 20f), new Vector2(50f, 8f));
            _pipFill[i] = SSTheme.Img(_pips[i].rectTransform, "ui_pill", acc, "Fill");
            _pipFill[i].rectTransform.anchorMin = new Vector2(0f, 0f);
            _pipFill[i].rectTransform.anchorMax = new Vector2(0f, 1f);
            _pipFill[i].rectTransform.pivot = new Vector2(0f, 0.5f);
            _pipFill[i].rectTransform.anchoredPosition = Vector2.zero;
        }

        // ---------------- kills + combo (top right)
        _killPanel = SSTheme.Panel(_root, "Kills", acc, true, false, 0.25f);
        _killRt = SSTheme.Place(_killPanel.Root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -26f), new Vector2(260f, 106f));
        _killIcon = SSTheme.Img(_killRt, "ic_kill", SSHeat.Enemy, "Icon");
        SSTheme.Place(_killIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50f, -4f), new Vector2(46f, 46f));
        _killLabel = SSTheme.Label(_killRt, "KILLS", SSTheme.Bold, 17f, SSTheme.Dim, TextAlignmentOptions.Right, "Caption");
        _killLabel.characterSpacing = 18f;
        SSTheme.Place(_killLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -14f), new Vector2(160f, 24f));
        _killNum = SSTheme.Label(_killRt, "0", SSTheme.Heavy, 56f, SSTheme.Text, TextAlignmentOptions.Right, "Number");
        SSTheme.Place(_killNum.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 8f), new Vector2(170f, 64f));

        _comboRt = SSTheme.Place(SSTheme.Node("Combo", _root), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -146f), new Vector2(260f, 64f));
        _comboGroup = _comboRt.gameObject.AddComponent<CanvasGroup>();
        var cp = SSTheme.Panel(_comboRt, "Panel", SSTheme.Gold, true, true, 0.5f);
        SSTheme.Fill(cp.Root);
        _comboBg = cp.Fill;
        _comboBg.color = SSTheme.A(SSTheme.Gold, 0.95f);
        cp.Line.color = SSTheme.A(Color.white, 0.5f);
        _comboText = SSTheme.Label(_comboRt, "x2", SSTheme.Heavy, 40f, SSTheme.DarkText, TextAlignmentOptions.Left, "Combo");
        SSTheme.Place(_comboText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 4f), new Vector2(120f, 56f));
        _comboSub = SSTheme.Label(_comboRt, "COMBO", SSTheme.Bold, 20f, SSTheme.DarkText, TextAlignmentOptions.Right, "Label");
        _comboSub.characterSpacing = 16f;
        SSTheme.Place(_comboSub.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 6f), new Vector2(140f, 30f));
        _comboFill = SSTheme.Img(_comboRt, "ui_pill", SSTheme.A(SSTheme.DarkText, 0.55f), "Drain");
        _comboFill.rectTransform.anchorMin = new Vector2(0f, 0f);
        _comboFill.rectTransform.anchorMax = new Vector2(0f, 0f);
        _comboFill.rectTransform.pivot = new Vector2(0f, 0f);
        _comboFill.rectTransform.anchoredPosition = new Vector2(20f, 9f);
        _comboFill.rectTransform.sizeDelta = new Vector2(220f, 6f);
        _comboGroup.alpha = 0f;

        // ---------------- pause hint (bottom left)
        _hintRt = SSTheme.Place(SSTheme.Node("Pause Hint", _root), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 26f), new Vector2(260f, 40f));
        _hintGroup = _hintRt.gameObject.AddComponent<CanvasGroup>();
        var k1 = SSTheme.KeyCap(_hintRt, "ESC", SSTheme.Dim, 34f);
        k1.anchorMin = k1.anchorMax = k1.pivot = new Vector2(0f, 0.5f);
        k1.anchoredPosition = Vector2.zero;
        var hl = SSTheme.Label(_hintRt, "PAUSE", SSTheme.Bold, 17f, SSTheme.Dim, TextAlignmentOptions.Left, "Text");
        hl.characterSpacing = 18f;
        SSTheme.Place(hl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(k1.sizeDelta.x + 14f, 0f), new Vector2(160f, 30f));

        // ---------------- milestone banner (centre)
        _bannerRt = SSTheme.Place(SSTheme.Node("Banner", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1920f, 170f));
        _bannerGroup = _bannerRt.gameObject.AddComponent<CanvasGroup>();
        _bannerBand = SSTheme.Img(_bannerRt, "ui_band", SSTheme.A(acc, 0.3f), "Band");
        _bannerBand.type = Image.Type.Simple;
        SSTheme.Fill(_bannerBand.rectTransform);
        _bannerStripes = SSTheme.Img(_bannerRt, "ui_stripes", SSTheme.A(Color.white, 0.05f), "Stripes");
        _bannerStripes.type = Image.Type.Tiled;
        SSTheme.Fill(_bannerStripes.rectTransform);
        _bannerStripes.rectTransform.offsetMin = new Vector2(560f, 8f);
        _bannerStripes.rectTransform.offsetMax = new Vector2(-560f, -8f);
        _bannerTitle = SSTheme.Label(_bannerRt, "", SSTheme.Heavy, 86f, Color.white, TextAlignmentOptions.Center, "Title");
        if (SSTheme.GlowWhite != null) _bannerTitle.fontSharedMaterial = SSTheme.GlowWhite;
        SSTheme.Place(_bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(1600f, 100f));
        _bannerSub = SSTheme.Label(_bannerRt, "", SSTheme.Bold, 26f, SSTheme.Text, TextAlignmentOptions.Center, "Sub");
        _bannerSub.characterSpacing = 26f;
        SSTheme.Place(_bannerSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1600f, 36f));
        _bannerGroup.alpha = 0f;

        // ---------------- countdown (centre)
        _countRt = SSTheme.Place(SSTheme.Node("Countdown", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 255f), new Vector2(600f, 400f));
        _countGroup = _countRt.gameObject.AddComponent<CanvasGroup>();
        _countRing = SSTheme.Img(_countRt, "ui_hex_line", SSTheme.A(SSTheme.Cyan, 0f), "Ring");
        SSTheme.Place(_countRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(260f, 260f));
        _countText = SSTheme.Label(_countRt, "", SSTheme.Heavy, 210f, Color.white, TextAlignmentOptions.Center, "Number");
        if (SSTheme.GlowCyan != null) _countText.fontSharedMaterial = SSTheme.GlowCyan;
        SSTheme.Place(_countText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1400f, 260f));
        _countHint = SSTheme.Label(_root, "WASD  MOVE     MOUSE  AIM     CLICK  SHOOT", SSTheme.Bold, 22f, SSTheme.Dim, TextAlignmentOptions.Center, "Controls");
        _countHint.characterSpacing = 14f;
        SSTheme.Place(_countHint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(1400f, 34f));
        _countGroup.alpha = 0f;
        _countHint.alpha = 0f;

        // combo / medal pop-up texts that follow the world
        var fl = SSTheme.Node("Floaters", _root);
        SSTheme.Fill(fl);
        _floatRoot = fl;
        for (int i = 0; i < _floaters.Length; i++)
        {
            _floaters[i] = SSTheme.Label(fl, "", SSTheme.Heavy, 40f, SSTheme.Gold, TextAlignmentOptions.Center, "Floater " + i);
            _floaters[i].rectTransform.sizeDelta = new Vector2(300f, 60f);
            _floaters[i].gameObject.SetActive(false);
        }

        // start: countdown (option) or straight in
        if (SSSettings.Countdown)
        {
            _counting = true;
            _countStart = Time.unscaledTime;
            Time.timeScale = 0f;
        }
        else _surviveT = Time.unscaledTime + 0.15f;

        RefreshKills();
        RefreshBest(0f);
    }

    // ------------------------------------------------------------------ events from the game

    /// <summary>GameManager (through SSUi) calls this every frame with the time survived.</summary>
    public void OnTimer(float score)
    {
        _score = score;
        SSHeat.RunTime = score;
        int sec = Mathf.FloorToInt(score);
        if (sec != _lastSecond)
        {
            if (_lastSecond >= 0)
            {
                _tick = 1f;
                if (sec > 0 && sec % 10 == 0)
                {
                    _bigPulse = 1f;
                    SSAudio.Play("ss_tick", 0.55f, 0f);
                    if (SSGrid.Current != null) SSGrid.Current.Pulse(0.8f);
                }
            }
            _lastSecond = sec;
        }
        if (!_recordShown && _bestAtStart > 0f && score > _bestAtStart)
        {
            _recordShown = true;
            _recordT = Time.unscaledTime;
            SSAudio.Play("ss_record", 0.7f, 0f);
            if (SSGrid.Current != null && SSPlayerFx.Current != null) SSGrid.Ripple(SSPlayerFx.Current.transform.position, 1.2f, 12f, 1.4f);
        }
        int m = SSRank.Of(score);
        if (m > _medal)
        {
            _medal = m;
            _medalPunch = 1f;
            SSAudio.Play("ss_medal", 0.45f, 0f);
            Float(_medalRt, SSRank.Names[m] + "!", SSRank.Cols[m], 34f);
        }
        RefreshBest(score);
    }

    public void OnKill()
    {
        _killPunch = 1f;
        RefreshKills();
    }

    /// <summary>"x3" pop-up at the kill.</summary>
    public void ComboPopup(Vector2 world, int combo)
    {
        Color c = Color.Lerp(SSTheme.Gold, SSTheme.Red, Mathf.Clamp01((combo - 2) / 6f));
        string s = "x" + combo + (combo >= 5 ? "!" : "");
        SpawnFloater(world, s, c, 44f + Mathf.Min(combo, 8) * 3f);
        _comboPop = 1f;
    }

    /// <summary>The game is over: the HUD fades back so the results card can take over.</summary>
    public void Hide() { _hidden = true; }

    // ------------------------------------------------------------------ helpers

    void RefreshKills()
    {
        if (_killNum != null) _killNum.text = SSRun.Kills.ToString();
    }

    static string Fmt(float s) { return s.ToString("F1", CultureInfo.InvariantCulture); }

    void RefreshBest(float score)
    {
        if (_bestLeft == null) return;
        if (_bestAtStart <= 0f)
        {
            int next = Mathf.Min(SSRank.Of(score) + 1, SSRank.At.Length - 1);
            _bestLeft.text = "FIRST RUN";
            _bestRight.text = SSRank.Names[next] + " AT " + SSRank.At[next].ToString("0") + " S";
            _bestRight.color = SSRank.Cols[next];
        }
        else if (score <= _bestAtStart)
        {
            _bestLeft.text = "BEST " + Fmt(_bestAtStart);
            _bestRight.text = Fmt(_bestAtStart - score) + " TO BEAT";
            _bestRight.color = SSTheme.Text;
        }
        else
        {
            _bestLeft.text = "OLD BEST " + Fmt(_bestAtStart);
            _bestRight.text = "NEW BEST +" + Fmt(score - _bestAtStart);
            _bestRight.color = SSTheme.Gold;
        }
    }

    void SpawnFloater(Vector3 world, string text, Color c, float size)
    {
        int i = _floatNext;
        _floatNext = (_floatNext + 1) % _floaters.Length;
        var f = _floaters[i];
        f.gameObject.SetActive(true);
        f.text = text;
        f.color = c;
        f.fontSize = size;
        f.fontSharedMaterial = SSTheme.Heavy != null ? SSTheme.Heavy.material : f.fontSharedMaterial;
        _floatWorld[i] = world;
        _floatT[i] = Time.unscaledTime;
        f.rectTransform.SetParent(_floatRoot, false);
        f.rectTransform.anchorMin = f.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    }

    /// <summary>A pop-up that starts on a HUD element instead of the world.</summary>
    void Float(RectTransform at, string text, Color c, float size)
    {
        int i = _floatNext;
        _floatNext = (_floatNext + 1) % _floaters.Length;
        var f = _floaters[i];
        f.gameObject.SetActive(true);
        f.text = text;
        f.color = c;
        f.fontSize = size;
        _floatWorld[i] = new Vector3(float.NaN, 0f, 0f);
        _floatT[i] = Time.unscaledTime;
        f.rectTransform.SetParent(at, false);
        f.rectTransform.anchorMin = f.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        f.rectTransform.anchoredPosition = new Vector2(0f, -40f);
    }

    void StartBanner(string title, string sub, Color c)
    {
        _bannerTitle.text = title;
        _bannerSub.text = sub;
        _bannerBand.color = SSTheme.A(c, 0.32f);
        _bannerSub.color = Color.Lerp(c, Color.white, 0.4f);
        _bannerT = Time.unscaledTime;
        SSAudio.Play("ss_milestone", 0.7f, 0f);
        if (SSGrid.Current != null)
        {
            SSGrid.Current.Pulse(1f);
            if (SSPlayerFx.Current != null) SSGrid.Ripple(SSPlayerFx.Current.transform.position, 1.6f, 14f, 1.6f);
        }
    }

    // ------------------------------------------------------------------ every frame

    void Update()
    {
        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        float life = now - _born;
        Color acc = SSHeat.Accent;
        SSRun.Tick();

        // fade the HUD back for the results card
        _group.alpha = Mathf.MoveTowards(_group.alpha, _hidden ? 0f : 1f, dt * 2.5f);

        // panels slide in at the start
        float inT = SSTheme.EaseOut(SSTheme.Step(life, 0.1f, 0.6f));
        _timerRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(160f, -26f, inT));
        _stageRt.anchoredPosition = new Vector2(Mathf.Lerp(-420f, 30f, SSTheme.EaseOut(SSTheme.Step(life, 0.2f, 0.6f))), -26f);
        _killRt.anchoredPosition = new Vector2(Mathf.Lerp(420f, -30f, SSTheme.EaseOut(SSTheme.Step(life, 0.28f, 0.6f))), -26f);
        _bestRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(40f, -160f, SSTheme.EaseOut(SSTheme.Step(life, 0.25f, 0.6f))));
        _medalRt.localScale = Vector3.one * SSTheme.BackOut(SSTheme.Step(life, 0.45f, 0.4f)) * (1f + Mathf.Sin(_medalPunch * Mathf.PI) * 0.45f);

        // ---------------- timer
        _tick = Mathf.MoveTowards(_tick, 0f, dt * 5f);
        _bigPulse = Mathf.MoveTowards(_bigPulse, 0f, dt * 1.6f);
        string[] parts = Fmt(_score).Split('.');
        _timeText.text = "<mspace=0.62em>" + parts[0] + "</mspace><size=55%>." + (parts.Length > 1 ? parts[1] : "0") + "</size>";
        float ts = 1f + _tick * 0.06f + Mathf.Sin(_bigPulse * Mathf.PI) * 0.35f * _bigPulse;
        _timeText.rectTransform.localScale = new Vector3(ts, ts, 1f);
        Color timeBase = _recordShown ? SSTheme.Gold : SSTheme.Text;
        _timeText.color = Color.Lerp(timeBase, acc, _bigPulse);
        _timerPanel.SetAccent(_recordShown ? SSTheme.Gold : acc, 0.32f + _bigPulse * 0.5f + _tick * 0.08f);

        // best bar
        float prog = _bestAtStart > 0f ? Mathf.Clamp01(_score / _bestAtStart)
                                       : Mathf.Clamp01(_score / SSRank.At[Mathf.Min(SSRank.Of(_score) + 1, SSRank.At.Length - 1)]);
        float w = _bestTrack.rectTransform.rect.width;
        _bestFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(8f, w * prog), 0f);
        _bestFill.color = _recordShown ? Color.Lerp(SSTheme.Gold, Color.white, 0.25f + 0.25f * Mathf.Sin(now * 8f)) : acc;

        // medal
        _medalPunch = Mathf.MoveTowards(_medalPunch, 0f, dt * 2.2f);
        Color mc = SSRank.Col(_medal);
        bool hasMedal = _medal >= 0;
        _medalHex.color = SSTheme.A(mc, hasMedal ? 0.95f : 0.12f);
        _medalLine.color = SSTheme.A(hasMedal ? Color.Lerp(mc, Color.white, 0.5f) : mc, 0.9f);
        _medalStar.color = hasMedal ? SSTheme.A(SSTheme.DarkText, 0.75f) : SSTheme.A(mc, 0.5f);
        _medalGlow.color = SSTheme.A(mc, hasMedal ? 0.25f + 0.45f * _medalPunch : 0f);
        _medalRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_medalPunch * Mathf.PI * 2f) * 12f * _medalPunch);
        _medalName.text = SSRank.Name(_medal);
        _medalName.color = hasMedal ? mc : SSTheme.Dim;

        // record chip
        float rk = now - _recordT;
        if (rk < 3.2f)
        {
            _recordGroup.alpha = rk < 2.7f ? 1f : 1f - (rk - 2.7f) / 0.5f;
            float pop = SSTheme.BackOut(Mathf.Clamp01(rk / 0.35f));
            _recordRt.localScale = new Vector3(pop, pop, 1f) * (1f + Mathf.Sin(now * 10f) * 0.025f);
        }
        else _recordGroup.alpha = 0f;

        // ---------------- stage
        int stage = SSHeat.Stage;
        if (stage != _stage)
        {
            _stage = stage;
            _stagePunch = 1f;
        }
        _stagePunch = Mathf.MoveTowards(_stagePunch, 0f, dt * 1.5f);
        _stageNum.text = "STAGE " + (stage + 1) + " / 5";
        _stageName.text = SSHeat.Names[stage];
        _stageName.color = Color.Lerp(acc, Color.white, _stagePunch * 0.7f);
        _stageName.rectTransform.anchoredPosition = new Vector2(24f + Mathf.Sin(_stagePunch * Mathf.PI) * 14f, -38f);
        _stagePanel.SetAccent(acc, 0.22f + _stagePunch * 0.6f);
        for (int i = 0; i < 5; i++)
        {
            float f = i < stage ? 1f : (i == stage ? SSHeat.StageProgress : 0f);
            float pw = _pips[i].rectTransform.rect.width;
            _pipFill[i].rectTransform.sizeDelta = new Vector2(f <= 0f ? 0f : Mathf.Max(8f, pw * f), 0f);
            _pipFill[i].color = SSTheme.A(SSHeat.AccentOf(i), i == stage ? 0.75f + 0.25f * Mathf.Sin(now * 6f) : 1f);
        }

        // ---------------- kills + combo
        _killPunch = Mathf.MoveTowards(_killPunch, 0f, dt * 5f);
        float kp = 1f + _killPunch * 0.28f;
        _killNum.rectTransform.localScale = new Vector3(kp, kp, 1f);
        _killNum.color = Color.Lerp(SSTheme.Text, SSHeat.Enemy, _killPunch * 0.8f);
        _killIcon.color = SSHeat.Enemy;
        _killIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _killPunch * -25f);
        _killPanel.SetAccent(acc, 0.22f + _killPunch * 0.35f);

        bool comboOn = SSRun.Combo >= 2;
        _comboShow = Mathf.MoveTowards(_comboShow, comboOn ? 1f : 0f, dt * (comboOn ? 9f : 3f));
        _comboPop = Mathf.MoveTowards(_comboPop, 0f, dt * 4f);
        if (comboOn) _comboShownValue = SSRun.Combo;
        _comboGroup.alpha = _comboShow;
        float cs = SSTheme.BackOut(_comboShow) * (1f + _comboPop * 0.15f);
        _comboRt.localScale = new Vector3(cs, cs, 1f);
        _comboText.text = "x" + _comboShownValue;
        Color comboCol = Color.Lerp(SSTheme.Gold, SSTheme.Red, Mathf.Clamp01((_comboShownValue - 2) / 6f));
        _comboBg.color = SSTheme.A(comboCol, 0.95f);
        _comboFill.rectTransform.sizeDelta = new Vector2(220f * SSRun.ComboLeft, 6f);

        // ---------------- hint
        _hintGroup.alpha = Mathf.Lerp(1f, 0.35f, SSTheme.Step(life, 6f, 1f)) * SSTheme.Step(life, 0.5f, 0.5f);

        // ---------------- milestones
        if (!_counting && _milestoneIdx < Milestones.Length && SSHeat.Time >= Milestones[_milestoneIdx])
        {
            int m = Milestones[_milestoneIdx];
            _milestoneIdx++;
            int st = SSHeat.Stage;
            string sub = m <= 60 ? "STAGE " + (st + 1) + "  ·  " + SSHeat.Names[st] : "KEEP GOING  ·  " + SSRank.Name(SSRank.Of(_score));
            StartBanner(m + " SECONDS", sub, SSHeat.AccentOf(st));
        }
        float bk = now - _bannerT;
        if (bk < 2.4f)
        {
            float a = SSTheme.Step(bk, 0f, 0.2f) * (1f - SSTheme.Step(bk, 1.9f, 0.5f));
            _bannerGroup.alpha = a;
            float band = SSTheme.EaseOut(SSTheme.Step(bk, 0f, 0.25f)) * (1f - SSTheme.EaseInOut(SSTheme.Step(bk, 1.95f, 0.45f)));
            _bannerBand.rectTransform.localScale = new Vector3(1f, Mathf.Max(0.001f, band), 1f);
            float slideIn = 1f - SSTheme.EaseOut(SSTheme.Step(bk, 0.05f, 0.45f));
            float slideOut = SSTheme.EaseInOut(SSTheme.Step(bk, 1.9f, 0.5f));
            _bannerTitle.rectTransform.anchoredPosition = new Vector2(slideIn * 500f - slideOut * 500f, 16f);
            _bannerSub.rectTransform.anchoredPosition = new Vector2(-slideIn * 350f + slideOut * 350f, -50f);
            _bannerTitle.characterSpacing = Mathf.Lerp(4f, 40f, slideIn + slideOut);
            _bannerStripes.rectTransform.anchoredPosition = new Vector2(Mathf.Repeat(now * 60f, 64f), 0f);
        }
        else _bannerGroup.alpha = 0f;

        // ---------------- countdown / SURVIVE
        UpdateCountdown(now);

        // ---------------- floaters
        Camera cam = Camera.main;
        for (int i = 0; i < _floaters.Length; i++)
        {
            var f = _floaters[i];
            if (!f.gameObject.activeSelf) continue;
            float k = (now - _floatT[i]) / 0.9f;
            if (k >= 1f) { f.gameObject.SetActive(false); continue; }
            float rise = SSTheme.EaseOut(k) * 70f;
            if (!float.IsNaN(_floatWorld[i].x))
            {
                if (cam == null) continue;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_floatRoot, cam.WorldToScreenPoint(_floatWorld[i]), null, out local);
                f.rectTransform.anchoredPosition = local + new Vector2(0f, 40f + rise);
            }
            else f.rectTransform.anchoredPosition = new Vector2(0f, -40f - rise * 0.6f);
            float pop = SSTheme.BackOut(Mathf.Clamp01(k / 0.25f));
            f.rectTransform.localScale = new Vector3(pop, pop, 1f);
            f.alpha = 1f - SSTheme.Step(k, 0.6f, 0.4f);
        }
    }

    void UpdateCountdown(float now)
    {
        if (_counting)
        {
            float e = now - _countStart;
            int step = e < 0.15f ? -1 : (e < 0.75f ? 0 : (e < 1.35f ? 1 : (e < 1.95f ? 2 : 3)));
            if (step != _countStep)
            {
                _countStep = step;
                if (step >= 0 && step <= 2)
                {
                    SSAudio.Play("ss_count", 0.75f, 0f, 1f + step * 0.06f);
                    if (SSPlayerFx.Current != null) SSGrid.Ripple(SSPlayerFx.Current.transform.position, 0.5f, 9f, 0.9f);
                }
                if (step == 3)
                {
                    _counting = false;   // the run starts now
                    _surviveT = now;
                }
            }
            _countGroup.alpha = step >= 0 ? 1f : 0f;
            _countHint.alpha = SSTheme.Step(e, 0.2f, 0.4f);
            if (step >= 0 && step <= 2)
            {
                float k = (e - 0.15f - step * 0.6f) / 0.6f;
                _countText.text = (3 - step).ToString();
                _countText.color = Color.white;
                if (SSTheme.GlowCyan != null) _countText.fontSharedMaterial = SSTheme.GlowCyan;
                float s = Mathf.Lerp(1.7f, 1f, SSTheme.EaseOut(Mathf.Clamp01(k / 0.35f))) * (1f - 0.12f * SSTheme.Step(k, 0.6f, 0.4f));
                _countText.rectTransform.localScale = new Vector3(s, s, 1f);
                _countText.alpha = 1f - SSTheme.Step(k, 0.75f, 0.25f);
                float rs = Mathf.Lerp(0.5f, 1.5f, SSTheme.EaseOut(k));
                _countRing.rectTransform.localScale = new Vector3(rs, rs, 1f);
                _countRing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 60f);
                _countRing.color = SSTheme.A(SSTheme.Cyan, 0.8f * (1f - k));
            }
            return;
        }

        float sk = now - _surviveT;
        if (sk >= 0f && sk < 1.3f)
        {
            if (!_surviveFired)
            {
                _surviveFired = true;
                SSAudio.Play("ss_go", 0.8f, 0f);
                SSMusic.RunStarted();
                if (SSPlayerFx.Current != null) SSGrid.Ripple(SSPlayerFx.Current.transform.position, 1.4f, 13f, 1.3f);
                SSShake.Add(0.25f);
            }
            _countGroup.alpha = 1f - SSTheme.Step(sk, 0.85f, 0.45f);
            _countText.text = "SURVIVE!";
            _countText.color = Color.white;
            if (SSTheme.GlowCyan != null) _countText.fontSharedMaterial = SSTheme.GlowCyan;
            float s = Mathf.Lerp(0.6f, 1f, SSTheme.BackOut(Mathf.Clamp01(sk / 0.3f))) * (1f + SSTheme.Step(sk, 0.85f, 0.45f) * 0.25f);
            _countText.rectTransform.localScale = new Vector3(s * 0.62f, s * 0.62f, 1f);
            _countText.characterSpacing = Mathf.Lerp(20f, 4f, SSTheme.EaseOut(Mathf.Clamp01(sk / 0.4f)));
            _countText.alpha = 1f;
            float rs = Mathf.Lerp(0.6f, 3f, SSTheme.EaseOut(sk / 0.8f));
            _countRing.rectTransform.localScale = new Vector3(rs, rs, 1f);
            _countRing.color = SSTheme.A(SSTheme.Cyan, 0.7f * (1f - Mathf.Clamp01(sk / 0.8f)));
            _countHint.alpha = 1f - SSTheme.Step(sk, 0.4f, 0.6f);
        }
        else if (sk >= 1.3f)
        {
            _countGroup.alpha = 0f;
            _countHint.alpha = 0f;
        }
    }
}
