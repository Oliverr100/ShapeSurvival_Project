using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>POLISH: buttons grow a little when the mouse is over them, squash when pressed, and click.</summary>
public class SSButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>Extra scale used by pop-in animations (0 = hidden, 1 = normal).</summary>
    public float Appear = 1f;

    private Vector3 _base;
    private float _hover, _press, _shown;
    private bool _over, _down;
    private Button _button;
    private Graphic _graphic;
    private Color _baseColor;

    void Awake()
    {
        _base = transform.localScale;
        _button = GetComponent<Button>();
        _graphic = _button != null ? _button.targetGraphic : GetComponent<Graphic>();
        if (_graphic != null) _baseColor = _graphic.color;
        if (_button != null) _button.onClick.AddListener(() => SSAudio.Play("ss_click", 0.8f, 0.04f));
    }

    public void OnPointerEnter(PointerEventData e)
    {
        _over = true;
        if (_button == null || _button.interactable) SSAudio.Play("ss_hover", 0.5f, 0.05f, 1f, 0.06f);
    }

    public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
    public void OnPointerDown(PointerEventData e) { _down = true; }
    public void OnPointerUp(PointerEventData e) { _down = false; }

    void OnDisable()
    {
        _over = _down = false;
        _hover = _press = 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        _hover = Mathf.MoveTowards(_hover, _over ? 1f : 0f, dt * 8f);
        _press = Mathf.MoveTowards(_press, _down ? 1f : 0f, dt * 14f);
        float s = (1f + _hover * 0.08f - _press * 0.08f) * Appear;
        transform.localScale = _base * s;
        if (_graphic != null)
        {
            // a little brighter on hover
            Color c = Color.Lerp(_baseColor, Color.white, _hover * 0.18f);
            c.a = _baseColor.a;
            _graphic.color = c;
        }
    }
}
