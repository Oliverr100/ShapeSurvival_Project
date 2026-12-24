using System.Collections.Generic;
using UnityEngine;

/// <summary>POLISH: plays the polish sounds (Assets/Polish/Resources/SSAudio) from a small pool of audio sources.</summary>
public static class SSAudio
{
    public static float Volume = 1f;
    private static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
    private static AudioSource[] _pool;
    private static int _next;
    private static readonly Dictionary<string, float> _lastPlay = new Dictionary<string, float>();

    private static void EnsurePool()
    {
        if (_pool != null && _pool.Length > 0 && _pool[0] != null) return;
        Transform host = SSHost.Instance != null ? SSHost.Instance.transform : null;
        var go = new GameObject("SS Audio");
        if (host != null) go.transform.SetParent(host, false);
        else Object.DontDestroyOnLoad(go);
        _pool = new AudioSource[20];
        for (int i = 0; i < _pool.Length; i++)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            _pool[i] = s;
        }
    }

    public static AudioClip Clip(string name)
    {
        if (_clips.TryGetValue(name, out AudioClip c) && c != null) return c;
        c = Resources.Load<AudioClip>("SSAudio/" + name);
        if (c == null) Debug.LogWarning("[Polish] Missing sound SSAudio/" + name);
        _clips[name] = c;
        return c;
    }

    /// <summary>FINAL PASS: like Play, but the sound comes from the left or right depending on where it happens on screen.</summary>
    public static void PlayAt(string name, Vector2 worldPos, float volume = 1f, float pitchVariation = 0.05f, float pitch = 1f, float minGap = 0.03f)
    {
        float pan = 0f;
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float hw = cam.orthographicSize * cam.aspect;
            pan = Mathf.Clamp((worldPos.x - cam.transform.position.x) / Mathf.Max(0.1f, hw), -1f, 1f) * 0.65f;
        }
        Play(name, volume, pitchVariation, pitch, minGap, pan);
    }

    /// <param name="minGap">the same sound is not repeated faster than this (stops ear-splitting stacks)</param>
    public static void Play(string name, float volume = 1f, float pitchVariation = 0.05f, float pitch = 1f, float minGap = 0.03f, float pan = 0f)
    {
        AudioClip clip = Clip(name);
        if (clip == null) return;
        float now = Time.unscaledTime;
        if (_lastPlay.TryGetValue(name, out float last) && now - last < minGap) return;
        _lastPlay[name] = now;
        EnsurePool();
        AudioSource s = _pool[_next];
        _next = (_next + 1) % _pool.Length;
        s.pitch = pitch * (1f + Random.Range(-pitchVariation, pitchVariation));
        s.panStereo = pan;
        s.PlayOneShot(clip, volume * Volume);
    }
}
