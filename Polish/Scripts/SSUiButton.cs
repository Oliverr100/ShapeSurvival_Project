using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// POLISH: the new neon button. On hover it lights up (glow + brighter line), slides its icon, and a light
/// sweep runs across it; it squashes when pressed and plays the hover / click sounds.
/// "Appear" (0..1) is used by the screens' pop-in animations.
/// </summary>
public class SSUiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float Appear = 1f;
    public bool Primary;
    public Color Accent = SSTheme.Cyan;
    public TextMeshProUGUI Text;
    public Button Btn;

    SSPanelRefs _panel;
    Image _icon, _sweep;
    RectTransform _iconRt, _content;
    float _hover, _press, _sweepT = 2f;
    bool _over, _down;
    Vector2 _iconBase;
    System.Action _onClick;

    public void Build(string label, string icon, bool primary, Color accent, string key, System.Action onClick)
    {
        Primary = primary;
        Accent = accent;
        _onClick = onClick;
        var rt = (RectTransform)transform;
        Vector2 size = rt.sizeDelta;

        _panel = SSTheme.Panel(rt, "Panel", accent, true, true, 0f);
        SSTheme.Fill(_panel.Root);
        _panel.Fill.color = primary ? accent : SSTheme.Ink;
        _panel.Fill.raycastTarget = true;
        _panel.Line.color = primary ? SSTheme.A(Color.white, 0.55f) : SSTheme.A(accent, 0.75f);

        // light sweep (masked to the button)
        var mask = SSTheme.Node("Sweep Mask", rt);
        SSTheme.Fill(mask, 3f);
        mask.gameObject.AddComponent<RectMask2D>();
        _sweep = SSTheme.Img(mask, "ui_band", SSTheme.A(Color.white, 0f), "Sweep");
        _sweep.type = Image.Type.Simple;
        _sweep.rectTransform.anchorMin = new Vector2(0f, 0f);
        _sweep.rectTransform.anchorMax = new Vector2(0f, 1f);
        _sweep.rectTransform.sizeDelta = new Vector2(size.y * 1.4f, 0f);
        _sweep.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 0f);

        Color textCol = primary ? SSTheme.DarkText : SSTheme.Text;
        _content = SSTheme.Node("Content", rt);
        SSTheme.Fill(_content);
        float iconSize = Mathf.Min(size.y * 0.42f, 40f);
        float left = size.y * 0.42f;
        if (!string.IsNullOrEmpty(icon))
        {
            _icon = SSTheme.Img(_content, icon, primary ? SSTheme.DarkText : accent, "Icon");
            _icon.preserveAspect = true;
            _iconRt = SSTheme.Place(_icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(left + iconSize * 0.5f, 0f), Vector2.one * iconSize);
            _iconBase = _iconRt.anchoredPosition;
            left += iconSize + size.y * 0.25f;
        }
        Text = SSTheme.Label(_content, label, SSTheme.Bold, Mathf.Min(size.y * 0.4f, 38f), textCol, TextAlignmentOptions.Left, "Text");
        Text.characterSpacing = 6f;
        var trt = Text.rectTransform;
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(left, 0f);
        trt.offsetMax = new Vector2(-size.y * 0.4f, 0f);
        if (!string.IsNullOrEmpty(key))
        {
            var k = SSTheme.KeyCap(_content, key, primary ? SSTheme.DarkText : SSTheme.Dim, Mathf.Min(size.y * 0.42f, 34f));
            k.anchorMin = k.anchorMax = new Vector2(1f, 0.5f);
            k.pivot = new Vector2(1f, 0.5f);
            k.anchoredPosition = new Vector2(-size.y * 0.3f, 0f);
        }

        Btn = gameObject.AddComponent<Button>();
        Btn.transition = Selectable.Transition.None;
        Btn.targetGraphic = _panel.Fill;
        var nav = Btn.navigation;
        nav.mode = Navigation.Mode.None;
        Btn.navigation = nav;
        Btn.onClick.AddListener(Click);
    }

    public void SetLabel(string s) { if (Text != null) Text.text = s; }

    void Click()
    {
        SSAudio.Play("ss_click", 0.8f, 0.04f);
        if (_onClick != null) _onClick();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        _over = true;
        _sweepT = 0f;
        SSAudio.Play("ss_hover", 0.45f, 0.05f, 1f, 0.05f);
    }

    public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
    public void OnPointerDown(PointerEventData e) { _down = true; }
    public void OnPointerUp(PointerEventData e) { _down = false; }

    void OnDisable() { _over = _down = false; _hover = _press = 0f; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _hover = Mathf.MoveTowards(_hover, _over ? 1f : 0f, dt * 7f);
        _press = Mathf.MoveTowards(_press, _down ? 1f : 0f, dt * 14f);
        float s = (1f + SSTheme.EaseOut(_hover) * 0.045f - _press * 0.06f) * Appear;
        transform.localScale = new Vector3(s, s, 1f);

        if (_panel != null)
        {
            if (_panel.Glow != null) _panel.Glow.color = SSTheme.A(Accent, _hover * 0.55f + (Primary ? 0.22f : 0f));
            if (Primary) _panel.Fill.color = Color.Lerp(Accent, Color.white, _hover * 0.25f - _press * 0.1f);
            else
            {
                _panel.Fill.color = Color.Lerp(SSTheme.Ink, SSTheme.A(Color.Lerp(SSTheme.InkSolid, Accent, 0.22f), 0.95f), _hover);
                _panel.Line.color = SSTheme.A(Accent, 0.6f + 0.4f * _hover);
            }
        }
        if (_iconRt != null) _iconRt.anchoredPosition = _iconBase + new Vector2(SSTheme.EaseOut(_hover) * 6f, 0f);
        if (Text != null) Text.characterSpacing = 6f + SSTheme.EaseOut(_hover) * 4f;

        if (_sweep != null)
        {
            _sweepT += dt;
            float k = Mathf.Clamp01(_sweepT / 0.45f);
            var prt = (RectTransform)_sweep.rectTransform.parent;
            float w = prt.rect.width + _sweep.rectTransform.sizeDelta.x * 2f;
            _sweep.rectTransform.anchoredPosition = new Vector2(-_sweep.rectTransform.sizeDelta.x + w * SSTheme.EaseInOut(k), 0f);
            _sweep.color = SSTheme.A(Color.white, k < 1f ? Mathf.Sin(k * Mathf.PI) * (Primary ? 0.45f : 0.18f) : 0f);
        }
    }
}
