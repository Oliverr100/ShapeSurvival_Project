using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POLISH: danger feedback on the HUD.
///  - the screen edges glow red when enemies get close to you (stronger the closer / the more there are)
///  - a soft heartbeat plays while you are in danger
///  - small arrows on the screen edge point at enemies that are off screen (Settings: Off-screen enemy arrows)
/// Only feedback: nothing about the enemies changes.
/// </summary>
public class SSDanger : MonoBehaviour
{
    const int MaxArrows = 14;
    RectTransform _root;
    Image _vignette;
    readonly Image[] _arrows = new Image[MaxArrows];
    float _threat, _beat = 1f;

    public static SSDanger Create(RectTransform hudRoot)
    {
        var rt = SSTheme.Node("Danger", hudRoot);
        SSTheme.Fill(rt);
        rt.SetAsFirstSibling();
        var d = rt.gameObject.AddComponent<SSDanger>();
        d._root = rt;
        d._vignette = SSTheme.Img(rt, "ui_vignette", new Color(1f, 0.1f, 0.15f, 0f), "Vignette");
        d._vignette.type = Image.Type.Simple;
        SSTheme.Fill(d._vignette.rectTransform);
        for (int i = 0; i < MaxArrows; i++)
        {
            var a = SSTheme.Img(rt, "ui_arrow", Color.white, "Arrow " + i);
            a.rectTransform.sizeDelta = new Vector2(40f, 40f);
            a.gameObject.SetActive(false);
            d._arrows[i] = a;
        }
        return d;
    }

    struct Off { public Vector2 dir; public float dist; }
    readonly Off[] _off = new Off[64];

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        var player = SSPlayerFx.Current;
        Camera cam = Camera.main;
        float target = 0f;
        int offCount = 0;
        if (player != null && cam != null)
        {
            Vector2 p = player.transform.position;
            Vector3 cpos = cam.transform.position;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            foreach (var e in SSEnemyFx.All)
            {
                if (e == null || e.Dying) continue;
                Vector2 ep = e.transform.position;
                float d = Vector2.Distance(ep, p);
                float k = Mathf.Clamp01(1f - (d - 0.9f) / 2.8f);
                target += k * k * 0.32f;
                Vector2 rel = ep - (Vector2)cpos;
                if ((Mathf.Abs(rel.x) > hw + 0.3f || Mathf.Abs(rel.y) > hh + 0.3f) && offCount < _off.Length)
                {
                    _off[offCount].dir = rel;
                    _off[offCount].dist = Mathf.Max(Mathf.Abs(rel.x) - hw, Mathf.Abs(rel.y) - hh);
                    offCount++;
                }
            }
        }
        target = Mathf.Clamp01(target);
        bool frozen = SSPause.IsOpen || SSHud.Counting;
        if (!frozen) _threat = Mathf.Lerp(_threat, target, 1f - Mathf.Exp(-(target > _threat ? 10f : 3f) * dt));

        float maxA = SSSettings.Flashes ? 0.32f : 0.2f;
        float throb = _threat > 0.45f ? 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * (6f + _threat * 6f)) : 1f;
        _vignette.color = new Color(1f, 0.1f, 0.16f, _threat * maxA * throb);

        // heartbeat
        if (!frozen && _threat > 0.3f && player != null)
        {
            _beat -= dt;
            if (_beat <= 0f)
            {
                SSAudio.Play("ss_heartbeat", 0.25f + 0.55f * _threat, 0f, 1f, 0.2f);
                _beat = Mathf.Lerp(0.95f, 0.5f, _threat);
            }
        }
        else _beat = Mathf.Min(_beat, 0.15f);

        // off-screen arrows (nearest first)
        int shown = 0;
        if (SSSettings.EdgeArrows && cam != null && player != null)
        {
            System.Array.Sort(_off, 0, offCount, Cmp);
            Rect r = _root.rect;
            float hx = r.width * 0.5f - 34f, hy = r.height * 0.5f - 34f;
            Color ec = SSHeat.Enemy;
            for (int i = 0; i < offCount && shown < MaxArrows; i++)
            {
                Vector2 dir = _off[i].dir;
                // scale the direction (in world units, camera-space) to the screen edge
                float aspectX = dir.x / (cam.orthographicSize * cam.aspect);
                float aspectY = dir.y / cam.orthographicSize;
                float m = Mathf.Max(Mathf.Abs(aspectX), Mathf.Abs(aspectY));
                Vector2 edge = new Vector2(aspectX / m * hx, aspectY / m * hy);
                var a = _arrows[shown++];
                if (!a.gameObject.activeSelf) a.gameObject.SetActive(true);
                a.rectTransform.anchoredPosition = edge;
                a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aspectY * hy, aspectX * hx) * Mathf.Rad2Deg);
                float near = Mathf.Clamp01(1f - _off[i].dist / 8f);
                float s = 0.7f + 0.5f * near + 0.08f * Mathf.Sin(Time.unscaledTime * 8f + i);
                a.rectTransform.localScale = new Vector3(s, s, 1f);
                a.color = new Color(ec.r, ec.g, ec.b, 0.35f + 0.6f * near);
            }
        }
        for (int i = shown; i < MaxArrows; i++)
            if (_arrows[i].gameObject.activeSelf) _arrows[i].gameObject.SetActive(false);
    }

    static readonly OffCompare Cmp = new OffCompare();

    class OffCompare : System.Collections.Generic.IComparer<Off>
    {
        public int Compare(Off a, Off b) { return a.dist.CompareTo(b.dist); }
    }
}
