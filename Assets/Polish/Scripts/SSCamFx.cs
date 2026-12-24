using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// POLISH: camera extras. When you die the camera zooms in on you during the slow motion; while playing it
/// looks a little toward where you aim (Settings: Camera looks toward aim). CameraFollow asks for the lead.
/// </summary>
[DefaultExecutionOrder(500)]
public class SSCamFx : MonoBehaviour
{
    public static SSCamFx Current { get; private set; }
    Camera _cam;
    float _base = 5f, _zoom = 1f, _deathT = -1f;
    Vector3 _lead;

    public static void Attach(Camera cam)
    {
        if (cam == null) return;
        var fx = cam.GetComponent<SSCamFx>();
        if (fx == null) fx = cam.gameObject.AddComponent<SSCamFx>();
        fx._cam = cam;
        fx._base = cam.orthographicSize;
        fx._zoom = 1f;
        fx._deathT = -1f;
        fx._lead = Vector3.zero;
        Current = fx;
    }

    void OnDestroy() { if (Current == this) Current = null; }

    public static void OnDeath()
    {
        if (Current != null) Current._deathT = Time.unscaledTime;
    }

    /// <summary>How far the camera looks ahead toward the mouse (world units).</summary>
    public static Vector3 Lead()
    {
        var c = Current;
        if (c == null || c._cam == null) return Vector3.zero;
        Vector3 target = Vector3.zero;
        if (SSSettings.CamLean && c._deathT < 0f && Mouse.current != null && !SSPause.IsOpen && !SSHud.Counting)
        {
            Vector2 vp = c._cam.ScreenToViewportPoint(Mouse.current.position.ReadValue());
            vp = new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
            Vector2 off = new Vector2((vp.x - 0.5f) * 2f * c._base * c._cam.aspect, (vp.y - 0.5f) * 2f * c._base) * 0.17f;
            target = Vector2.ClampMagnitude(off, 1.4f);
        }
        c._lead = Vector3.Lerp(c._lead, target, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
        return c._lead;
    }

    void LateUpdate()
    {
        if (_cam == null) return;
        float target = 1f;
        if (_deathT >= 0f)
        {
            float k = Time.unscaledTime - _deathT;
            target = k < 1.0f ? 0.72f : 0.9f;
        }
        _zoom = Mathf.Lerp(_zoom, target, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        _cam.orthographicSize = _base * _zoom;
    }
}
