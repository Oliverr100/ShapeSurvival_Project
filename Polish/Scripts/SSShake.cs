using UnityEngine;

/// <summary>
/// POLISH: camera shake. "Trauma" goes up on hits and fades out; the shake is trauma squared so small hits
/// stay subtle and big ones feel big. CameraFollow adds Offset to the camera position.
/// </summary>
public static class SSShake
{
    public static Vector3 Offset { get; private set; }
    public static float MaxOffset = 0.45f;
    public static float MaxAngle = 2.5f;
    public static float Angle { get; private set; }

    private static float _trauma;
    private static Vector2 _kick;
    private static float _seed = 13.7f;

    public static void Add(float trauma)
    {
        if (!SSSettings.Shake) return; // Settings: Screen shake off
        _trauma = Mathf.Clamp01(_trauma + trauma);
    }

    /// <summary>A short push in one direction (recoil), springs back quickly.</summary>
    public static void Kick(Vector2 dir)
    {
        if (!SSSettings.Shake) return;
        _kick += dir;
    }

    public static void Reset()
    {
        _trauma = 0f;
        _kick = Vector2.zero;
        Offset = Vector3.zero;
        Angle = 0f;
    }

    /// <summary>Called every frame by SSHost.</summary>
    public static void Tick(float dt)
    {
        _trauma = Mathf.Max(0f, _trauma - dt * 1.6f);
        _kick = Vector2.Lerp(_kick, Vector2.zero, 1f - Mathf.Exp(-18f * dt));
        float s = _trauma * _trauma;
        float t = Time.unscaledTime * 22f;
        Offset = new Vector3(
            (Mathf.PerlinNoise(_seed, t) * 2f - 1f) * MaxOffset * s + _kick.x,
            (Mathf.PerlinNoise(_seed + 7.1f, t) * 2f - 1f) * MaxOffset * s + _kick.y,
            0f);
        Angle = (Mathf.PerlinNoise(_seed + 3.3f, t) * 2f - 1f) * MaxAngle * s;
    }
}
