using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>POLISH: an animated ON / OFF switch for the Settings panel.</summary>
public class SSToggle : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public bool Value;
    public System.Action<bool> Changed;

    Image _track, _knob, _line;
    TextMeshProUGUI _state;
    float _k, _hover;
    bool _over;
    Color _accent;

    public static SSToggle Make(Transform parent, bool value, Color accent, System.Action<bool> changed)
    {
        var root = SSTheme.Node("Toggle", parent);
        root.sizeDelta = new Vector2(170f, 44f);
        var t = root.gameObject.AddComponent<SSToggle>();
        t._accent = accent;
        t.Value = value;
        t._k = value ? 1f : 0f;
        t.Changed = changed;
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        hit.raycastTarget = true;

        var track = SSTheme.Node("Track", root);
        SSTheme.Place(track, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(86f, 42f));
        t._track = SSTheme.Img(track, "ui_pill", Color.white, "Fill");
        SSTheme.Fill(t._track.rectTransform);
        t._knob = SSTheme.Img(track, "ui_pill", Color.white, "Knob");
        SSTheme.Place(t._knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
        t._state = SSTheme.Label(root, "", SSTheme.Bold, 20f, SSTheme.Dim, TextAlignmentOptions.Right, "State");
        SSTheme.Place(t._state.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-100f, 0f), new Vector2(70f, 40f));
        t.Refresh();
        return t;
    }

    public void OnPointerClick(PointerEventData e)
    {
        Value = !Value;
        SSAudio.Play("ss_toggle", 0.8f, 0.05f, Value ? 1.15f : 0.9f);
        if (Changed != null) Changed(Value);
    }

    public void OnPointerEnter(PointerEventData e) { _over = true; SSAudio.Play("ss_hover", 0.35f, 0.05f, 1f, 0.05f); }
    public void OnPointerExit(PointerEventData e) { _over = false; }

    void Update() { Refresh(); }

    void Refresh()
    {
        float dt = Time.unscaledDeltaTime;
        _k = Mathf.MoveTowards(_k, Value ? 1f : 0f, dt * 7f);
        _hover = Mathf.MoveTowards(_hover, _over ? 1f : 0f, dt * 8f);
        float e = SSTheme.EaseInOut(_k);
        if (_track != null) _track.color = Color.Lerp(new Color(1f, 1f, 1f, 0.12f + _hover * 0.08f), SSTheme.A(_accent, 0.9f), e);
        if (_knob != null)
        {
            _knob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(21f, 65f, e), 0f);
            _knob.color = Color.Lerp(new Color(0.75f, 0.8f, 0.88f), Color.white, e);
            float s = 1f + _hover * 0.08f;
            _knob.rectTransform.localScale = new Vector3(s, s, 1f);
        }
        if (_state != null)
        {
            _state.text = Value ? "ON" : "OFF";
            _state.color = Value ? _accent : SSTheme.Dim;
        }
    }
}
