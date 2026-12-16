using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// POLISH: pause menu (ESC or P while playing, and automatically when the game window loses focus).
/// The game is frozen while it is open; the music goes quiet. RESUME / RESTART / SETTINGS / MAIN MENU.
/// Pausing does not change anything about the run.
/// </summary>
public class SSPause : MonoBehaviour
{
    public static SSPause Current { get; private set; }
    public static bool IsOpen => Current != null && Current._open;

    GameManager _gm;
    bool _open;
    float _k, _openedAt;
    RectTransform _root, _card;
    CanvasGroup _group;
    Image _dim;
    SSPanelRefs _panel;
    TextMeshProUGUI _title, _info;
    SSUiButton[] _buttons;

    public static SSPause Create(GameManager gm)
    {
        var canvas = SSTheme.MakeCanvas("SS Pause", 700, true);
        var p = canvas.gameObject.AddComponent<SSPause>();
        p._gm = gm;
        p._root = (RectTransform)canvas.transform;
        Current = p;
        p.Build();
        return p;
    }

    void OnDestroy() { if (Current == this) Current = null; }

    void Build()
    {
        _group = gameObject.AddComponent<CanvasGroup>();
        _dim = SSTheme.Img(_root, "ui_round", new Color(0.02f, 0.025f, 0.05f, 0.7f), "Dim");
        _dim.type = Image.Type.Simple;
        _dim.sprite = null;
        _dim.raycastTarget = true;
        SSTheme.Fill(_dim.rectTransform);

        _card = SSTheme.Place(SSTheme.Node("Card", _root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 640f));
        _panel = SSTheme.Panel(_card, "Panel", SSTheme.Cyan, true, false, 0.4f);
        SSTheme.Fill(_panel.Root);
        _panel.Fill.color = new Color(0.03f, 0.04f, 0.075f, 0.95f);

        var icon = SSTheme.Img(_card, "ic_pause", SSTheme.Cyan, "Icon");
        SSTheme.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(46f, 46f));
        _title = SSTheme.Label(_card, "PAUSED", SSTheme.Heavy, 74f, Color.white, TextAlignmentOptions.Center, "Title");
        if (SSTheme.GlowCyan != null) _title.fontSharedMaterial = SSTheme.GlowCyan;
        SSTheme.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(520f, 90f));
        _info = SSTheme.Label(_card, "", SSTheme.Bold, 20f, SSTheme.Dim, TextAlignmentOptions.Center, "Info");
        _info.characterSpacing = 14f;
        SSTheme.Place(_info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(520f, 28f));

        _buttons = new SSUiButton[4];
        _buttons[0] = SSTheme.Button(_card, "RESUME", "ic_play", new Vector2(440f, 80f), true, SSTheme.Green, "ESC", Close);
        _buttons[1] = SSTheme.Button(_card, "RESTART", "ic_retry", new Vector2(440f, 70f), false, SSTheme.Cyan, "R", Restart);
        _buttons[2] = SSTheme.Button(_card, "SETTINGS", "ic_gear", new Vector2(440f, 70f), false, SSTheme.Cyan, null, OpenSettings);
        _buttons[3] = SSTheme.Button(_card, "MAIN MENU", "ic_home", new Vector2(440f, 70f), false, SSTheme.Cyan, null, Menu);
        float y = -268f;
        for (int i = 0; i < _buttons.Length; i++)
        {
            var rt = (RectTransform)_buttons[i].transform;
            float h = i == 0 ? 80f : 70f;
            SSTheme.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(440f, h));
            y -= h * 0.5f + 16f + (i + 1 < _buttons.Length ? 35f : 0f);
        }
        gameObject.SetActive(true);
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _card.gameObject.SetActive(false);
        _dim.gameObject.SetActive(false);
    }

    bool CanPause()
    {
        return SSPlayerFx.Current != null && !SSHud.Counting && !SSResults.Shown && !SSSettingsPanel.IsOpen;
    }

    public void Open()
    {
        if (_open || !CanPause()) return;
        _open = true;
        _openedAt = Time.unscaledTime;
        _card.gameObject.SetActive(true);
        _dim.gameObject.SetActive(true);
        _group.blocksRaycasts = true;
        SSAudio.Play("ss_pause", 0.7f, 0f);
        SSMusic.SetPaused(true);
        _info.text = "TIME " + SSHeat.RunTime.ToString("F1", CultureInfo.InvariantCulture) + "   ·   KILLS " + SSRun.Kills + "   ·   " + SSRank.Name(SSRank.Of(SSHeat.RunTime));
        foreach (var b in _buttons) b.Appear = 0f;
    }

    public void Close()
    {
        if (!_open) return;
        _open = false;
        _group.blocksRaycasts = false;
        SSAudio.Play("ss_resume", 0.7f, 0f);
        SSMusic.SetPaused(false);
    }

    void Restart()
    {
        if (_gm != null) _gm.RestartGame();
    }

    void Menu()
    {
        if (_gm != null) _gm.GoToMainMenu();
    }

    void OpenSettings()
    {
        SSSettingsPanel.Open(null);
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && CanPause()) Open();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && !SSSettingsPanel.IsOpen && SSSettingsPanel.ClosedFrame != Time.frameCount)
        {
            bool toggle = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
            if (toggle)
            {
                if (_open) { if (Time.unscaledTime - _openedAt > 0.1f) Close(); }
                else Open();
            }
            else if (_open && kb.rKey.wasPressedThisFrame) Restart();
        }

        float dt = Time.unscaledDeltaTime;
        _k = Mathf.MoveTowards(_k, _open ? 1f : 0f, dt * (_open ? 5f : 7f));
        _group.alpha = SSTheme.EaseOut(_k);
        if (_k <= 0f && !_open)
        {
            if (_card.gameObject.activeSelf) { _card.gameObject.SetActive(false); _dim.gameObject.SetActive(false); }
            return;
        }
        float cs = _open ? SSTheme.BackOut(_k) : SSTheme.EaseOut(_k);
        _card.localScale = new Vector3(cs, cs, 1f);
        _card.anchoredPosition = new Vector2(0f, (1f - _k) * -40f);
        float t = Time.unscaledTime - _openedAt;
        for (int i = 0; i < _buttons.Length; i++)
            _buttons[i].Appear = _open ? SSTheme.BackOut(SSTheme.Step(t, 0.1f + i * 0.06f, 0.3f)) : _buttons[i].Appear;
        _panel.SetAccent(SSHeat.Accent, 0.3f + 0.08f * Mathf.Sin(Time.unscaledTime * 2f));
    }
}
