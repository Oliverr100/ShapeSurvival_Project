using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>POLISH: a neon volume slider for the Settings panel (click or drag).</summary>
public class SSSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public float Value;
    public System.Action<float> Changed;

    RectTransform _track;
    Image _fill, _knob, _knobGlow;
    TextMeshProUGUI _pct;
    float _hover, _shown;
    bool _over, _drag;
    Color _accent;
    int _lastStep = -1;

    public static SSSlider Make(Transform parent, float value, Color accent, System.Action<float> changed)
    {
        var root = SSTheme.Node("Slider", parent);
        root.sizeDelta = new Vector2(380f, 44f);
        var s = root.gameObject.AddComponent<SSSlider>();
        s._accent = accent;
        s.Value = Mathf.Clamp01(value);
        s._shown = s.Value;
        s.Changed = changed;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        hit.raycastTarget = true;

        s._track = SSTheme.Node("Track", root);
        SSTheme.Place(s._track, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(270f, 10f));
        var bg = SSTheme.Img(s._track, "ui_pill", new Color(1f, 1f, 1f, 0.12f), "Bg");
        SSTheme.Fill(bg.rectTransform);
        s._fill = SSTheme.Img(s._track, "ui_pill", accent, "Fill");
        s._fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        s._fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        s._fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        s._fill.rectTransform.anchoredPosition = Vector2.zero;
        s._knobGlow = SSTheme.Img(s._track, "ui_soft", SSTheme.A(accent, 0.35f), "Knob Glow");
        SSTheme.Place(s._knobGlow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
        s._knob = SSTheme.Img(s._track, "ui_pill", Color.white, "Knob");
        SSTheme.Place(s._knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
        s._pct = SSTheme.Label(root, "", SSTheme.Bold, 20f, SSTheme.Text, TextAlignmentOptions.Right, "Percent");
        SSTheme.Place(s._pct.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-300f, 0f), new Vector2(70f, 40f));
        s.Refresh();
        return s;
    }

    void SetFrom(PointerEventData e)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_track, e.position, e.pressEventCamera, out local)) return;
        float w = _track.rect.width;
        float v = Mathf.Clamp01((local.x + w * _track.pivot.x) / w);
        v = Mathf.Round(v * 20f) / 20f; // steps of 5%
        if (!Mathf.Approximately(v, Value))
        {
            Value = v;
            int step = Mathf.RoundToInt(v * 20f);
            if (step != _lastStep) { _lastStep = step; SSAudio.Play("ss_tally", 0.6f, 0f, 0.8f + v * 0.6f, 0.02f); }
            if (Changed != null) Changed(Value);
        }
    }

    public void OnPointerDown(PointerEventData e) { _drag = true; SetFrom(e); }
    public void OnDrag(PointerEventData e) { SetFrom(e); }
    public void OnPointerUp(PointerEventData e) { _drag = false; }
    public void OnPointerEnter(PointerEventData e) { _over = true; }
    public void OnPointerExit(PointerEventData e) { _over = false; }

    void Update() { Refresh(); }

    void Refresh()
    {
        float dt = Time.unscaledDeltaTime;
        _hover = Mathf.MoveTowards(_hover, (_over || _drag) ? 1f : 0f, dt * 8f);
        _shown = Mathf.Lerp(_shown, Value, 1f - Mathf.Exp(-18f * dt));
        if (_track == null) return;
        float w = _track.rect.width;
        _fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(10f, w * _shown), 0f);
        Vector2 kp = new Vector2(w * _shown, 0f);
        _knob.rectTransform.anchoredPosition = kp;
        _knobGlow.rectTransform.anchoredPosition = kp;
        float s = 1f + _hover * 0.2f;
        _knob.rectTransform.localScale = new Vector3(s, s, 1f);
        _knobGlow.color = SSTheme.A(_accent, 0.15f + 0.35f * _hover);
        _pct.text = Mathf.RoundToInt(Value * 100f) + "%";
    }
}
