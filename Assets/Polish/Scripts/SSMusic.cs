using UnityEngine;

/// <summary>
/// POLISH: music made for this game (Assets/Polish/Resources/SSMusic).
///  - main menu: a calm synth track
///  - in game: one track in 4 layers that play together and fade in as the arena heats up:
///    0 s pads + arpeggio, 15 s drums, 30 s bass, 45 s lead melody
///  - pause: the music goes quiet; death: the music winds down like a tape stopping; results: the calm track
/// </summary>
public static class SSMusic
{
    static readonly string[] Stems = { "ss_music_base", "ss_music_drums", "ss_music_bass", "ss_music_lead" };
    static readonly float[] LayerAt = { 0f, 15f, 30f, 45f };
    const float Level = 0.5f;

    static GameObject _host;
    static AudioSource[] _game;
    static AudioSource _menu;
    static readonly float[] _layer = new float[4];
    static float _menuV, _menuTarget, _master = 1f, _masterTarget = 1f, _duck = 1f, _duckTarget = 1f, _pitch = 1f;
    static float _menuFade = 0.8f, _masterFade = 2f;
    static bool _running, _tape, _gameOn, _pendingGame, _pendingMenu;
    static float _tapeT, _resultsAt = -1f;

    static bool Ensure()
    {
        if (_host != null) return true;
        if (SSHost.Instance == null) return false;
        _host = new GameObject("SS Music");
        _host.transform.SetParent(SSHost.Instance.transform, false);
        _game = new AudioSource[Stems.Length];
        for (int i = 0; i < Stems.Length; i++) _game[i] = MakeSource(Stems[i]);
        _menu = MakeSource("ss_music_menu");
        // web builds decode audio in the background: ask for it early, start only when it is ready
        foreach (var s in _game) if (s.clip != null) s.clip.LoadAudioData();
        if (_menu.clip != null) _menu.clip.LoadAudioData();
        return true;
    }

    static AudioSource MakeSource(string clip)
    {
        var s = _host.AddComponent<AudioSource>();
        s.clip = Resources.Load<AudioClip>("SSMusic/" + clip);
        if (s.clip == null) Debug.LogWarning("[Polish] Missing music SSMusic/" + clip + " - run Tools > Polish > 1 - Set Up Polish.");
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        s.priority = 0;
        return s;
    }

    public static void PlayMenu()
    {
        if (!Ensure()) return;
        _resultsAt = -1f;
        _menuTarget = 1f;
        _menuFade = 0.8f;
        if (_menu.clip != null && !_menu.isPlaying) { _menuV = 0f; _pendingMenu = true; }
        _masterTarget = 0f;
        _masterFade = 1.5f;
        _tape = false;
    }

    /// <summary>The game scene loaded: restart all 4 layers together (only the first one is heard during the countdown).</summary>
    public static void PlayGame()
    {
        if (!Ensure()) return;
        _resultsAt = -1f;
        _menuTarget = 0f;
        _menuFade = 1.2f;
        _tape = false;
        _pitch = 1f;
        _running = false;
        _gameOn = true;
        _master = _masterTarget = 1f;
        _duck = _duckTarget = 1f;
        for (int i = 0; i < _game.Length; i++)
        {
            _layer[i] = 0f;
            _game[i].Stop();
            _game[i].pitch = 1f;
            _game[i].volume = 0f;
        }
        _pendingGame = true; // all 4 layers start together as soon as they are loaded (see Tick)
    }

    static bool Ready(AudioSource s) { return s.clip != null && s.clip.loadState == AudioDataLoadState.Loaded; }

    /// <summary>The countdown finished - the run is on.</summary>
    public static void RunStarted() { _running = true; }

    public static void SetPaused(bool paused) { _duckTarget = paused ? 0.3f : 1f; }

    /// <summary>The player died: the music winds down like a tape stopping.</summary>
    public static void Death()
    {
        if (!_gameOn) return;
        _pendingGame = false;
        _tape = true;
        _tapeT = 0f;
    }

    /// <summary>Results card: the calm track comes in after the tape stop.</summary>
    public static void Results() { _resultsAt = Time.unscaledTime + 1.5f; }

    public static void FadeOut(float seconds)
    {
        _menuTarget = 0f;
        _menuFade = 1f / Mathf.Max(0.05f, seconds);
        _masterTarget = 0f;
        _masterFade = _menuFade;
    }

    /// <summary>Called every frame by SSHost.</summary>
    public static void Tick(float dt)
    {
        if (_host == null) return;
        float vol = SSSettings.Music * Level;

        if (_resultsAt > 0f && Time.unscaledTime >= _resultsAt)
        {
            _resultsAt = -1f;
            _menuTarget = 0.6f;
            _menuFade = 0.5f;
            if (_menu.clip != null && !_menu.isPlaying) { _menuV = 0f; _pendingMenu = true; }
        }
        if (_pendingMenu && Ready(_menu)) { _pendingMenu = false; _menu.Play(); }
        if (_pendingGame)
        {
            bool all = true;
            foreach (var s in _game) if (s.clip != null && !Ready(s)) all = false;
            if (all)
            {
                _pendingGame = false;
                foreach (var s in _game) if (s.clip != null) s.Play();
            }
        }

        _duck = Mathf.MoveTowards(_duck, _duckTarget, dt * 2.5f);
        _menuV = Mathf.MoveTowards(_menuV, _menuTarget, dt * _menuFade);
        _menu.volume = _menuV * vol;
        if (_menuV <= 0f && _menuTarget <= 0f && _menu.isPlaying) _menu.Stop();

        if (!_gameOn) return;
        if (_tape)
        {
            _tapeT += dt;
            float k = Mathf.Clamp01(_tapeT / 1.2f);
            _pitch = Mathf.Lerp(1f, 0.15f, k * k);
            _master = 1f - k;
            if (k >= 1f)
            {
                _tape = false;
                _gameOn = false;
                foreach (var s in _game) s.Stop();
                return;
            }
        }
        else _master = Mathf.MoveTowards(_master, _masterTarget, dt * _masterFade);

        float t = SSHeat.Time;
        for (int i = 0; i < _game.Length; i++)
        {
            float target = i == 0 ? (_running ? 1f : 0.55f) : (_running && t >= LayerAt[i] ? 1f : 0f);
            _layer[i] = Mathf.MoveTowards(_layer[i], target, dt * (target > _layer[i] ? 0.5f : 1.5f));
            _game[i].volume = _layer[i] * _master * _duck * vol;
            _game[i].pitch = _pitch;
        }
        if (_master <= 0f && _masterTarget <= 0f && !_tape)
        {
            _gameOn = false;
            foreach (var s in _game) s.Stop();
        }
    }
}
