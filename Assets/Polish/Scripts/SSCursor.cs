using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// POLISH: a neon crosshair replaces the Windows cursor while you play. It slowly turns, kicks on every shot
/// and goes red when it is over an enemy. The normal cursor comes back in menus, the pause menu and results.
/// </summary>
public class SSCursor : MonoBehaviour
{
    public static SSCursor Current { get; private set; }
    RectTransform _root, _cross;
    Image _ring, _dot, _glow;
    float _punch, _spin, _over;
    bool _shown = true, _cursorHidden;
    static readonly System.Collections.Generic.List<Collider2D> _hits = new System.Collections.Generic.List<Collider2D>();
    static ContactFilter2D _filter = ContactFilter2D.noFilter;

    public static void Create()
    {
        var canvas = SSTheme.MakeCanvas("SS Crosshair", 900, false);
        var c = canvas.gameObject.AddComponent<SSCursor>();
        c._root = (RectTransform)canvas.transform;
        c._cross = SSTheme.Place(SSTheme.Node("Crosshair", c._root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
        c._glow = SSTheme.Img(c._cross, "ui_soft", new Color(1f, 1f, 1f, 0.12f), "Glow");
        SSTheme.Fill(c._glow.rectTransform, -22f);
        c._ring = SSTheme.Img(c._cross, "ui_crosshair", Color.white, "Ring");
        SSTheme.Fill(c._ring.rectTransform);
        c._dot = SSTheme.Img(c._cross, "ui_dot", Color.white, "Dot");
        SSTheme.Fill(c._dot.rectTransform, 16f);
        Current = c;
    }

    public static void Punch()
    {
        if (Current == null) return;
        Current._punch = 1f;
        Current._spin += 45f;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        Cursor.visible = true;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool show = SSPlayerFx.Current != null && !SSPause.IsOpen && !SSResults.Shown && Mouse.current != null;
        if (show != _shown)
        {
            _shown = show;
            _cross.gameObject.SetActive(show);
        }
        if (_cursorHidden != show)
        {
            _cursorHidden = show;
            Cursor.visible = !show;
        }
        if (!show) return;

        Vector2 screen = Mouse.current.position.ReadValue();
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out local);
        _cross.anchoredPosition = local;

        // over an enemy?
        bool over = false;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector2 w = cam.ScreenToWorldPoint(screen);
            _hits.Clear();
            Physics2D.OverlapCircle(w, 0.35f, _filter, _hits);
            for (int i = 0; i < _hits.Count && !over; i++) over = _hits[i] != null && _hits[i].GetComponent<EnemyAI>() != null;
        }
        _over = Mathf.MoveTowards(_over, over ? 1f : 0f, dt * 10f);
        _punch = Mathf.MoveTowards(_punch, 0f, dt * 6f);
        _spin += dt * (25f + _over * 70f);

        Color baseCol = SSSettings.ColorBlind ? new Color(0.6f, 0.95f, 1f) : new Color(0.75f, 1f, 0.85f);
        Color c = Color.Lerp(baseCol, SSTheme.Red, _over);
        float s = (1f + _punch * 0.4f) * (1f - _over * 0.15f);
        _ring.rectTransform.localScale = new Vector3(s, s, 1f);
        _ring.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_spin);
        _ring.color = c;
        _dot.color = Color.Lerp(Color.white, SSTheme.Red, _over);
        _glow.color = new Color(c.r, c.g, c.b, 0.1f + _punch * 0.25f + _over * 0.15f);
    }
}
