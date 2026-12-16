using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// POLISH: one object that lives for the whole game (made automatically when the polish is on).
/// It runs the camera shake, hit-stop / slow motion, the black fade between scenes, a white flash, the music,
/// and sets up each scene when it loads:
///  - main menu: the new menu, living grid, depth layers, the attract-mode demo, menu music
///  - game: living grid, depth layers, the new HUD, pause menu, crosshair, camera extras, layered music
/// It also freezes the game during the 3-2-1 countdown and while paused.
/// </summary>
public class SSHost : MonoBehaviour
{
    public static SSHost Instance { get; private set; }

    private CanvasGroup _fade;
    private Image _fadeImage;
    private Image _flash;
    private float _flashAlpha;
    private bool _loading;
    private float _hitStopUntil = -1f;
    private float _lastHitStop = -10f;
    private float _slowUntil = -1f;
    private float _slowScale = 1f;
    private bool _controlTime;

    public static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("SS Polish (runtime)");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SSHost>();
    }

    void Awake()
    {
        Instance = this;
        BuildOverlay();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    private void BuildOverlay()
    {
        var cgo = new GameObject("SS Fade Canvas");
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        cgo.AddComponent<GraphicRaycaster>();

        // white flash (player death)
        var fl = new GameObject("Flash");
        fl.transform.SetParent(cgo.transform, false);
        _flash = fl.AddComponent<Image>();
        Stretch(_flash.rectTransform);
        _flash.color = new Color(1f, 1f, 1f, 0f);
        _flash.raycastTarget = false;

        // black fade between scenes (starts black, fades in when the first scene appears)
        var f = new GameObject("Fade");
        f.transform.SetParent(cgo.transform, false);
        _fadeImage = f.AddComponent<Image>();
        Stretch(_fadeImage.rectTransform);
        _fadeImage.color = new Color(0.02f, 0.02f, 0.04f, 1f);
        _fade = f.AddComponent<CanvasGroup>();
        _fade.alpha = 1f;
        _fade.blocksRaycasts = true;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        _hitStopUntil = -1f;
        _slowUntil = -1f;
        _controlTime = false;
        SSShake.Reset();
        SSUi.Clear();
        _loading = false;
        StopCoroutine("FadeIn");
        StartCoroutine("FadeIn");

        // every (original) button gets hover / press feedback and a click sound
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.GetComponent<SSButtonFx>() == null && b.GetComponent<SSUiButton>() == null) b.gameObject.AddComponent<SSButtonFx>();

        SSHeat.OverrideLevel = -1f;
        SSHeat.RunTime = 0f;
        Cursor.visible = true;

        // the game scene
        var gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            _controlTime = true;
            SSHeat.DebugOffset = 0f;
            SSRun.Reset();
            SSGrid.Create();
            SSBackdrop.Create();
            SSCamFx.Attach(Camera.main);
            SSMusic.PlayGame();
            SSUi.Init(gm);          // HUD (+ countdown), pause menu
            SSCursor.Create();
            return;
        }

        // the main menu
        var menu = FindFirstObjectByType<MainMenu>();
        if (menu != null)
        {
            SSHeat.OverrideLevel = 0f;
            SSGrid.Create();
            SSBackdrop.Create();
            SSMenuDemo.Create();
            SSMenu.Create(menu);
            SSMusic.PlayMenu();
        }
    }

    private IEnumerator FadeIn()
    {
        _fade.blocksRaycasts = true;
        yield return null; // let the scene draw once
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.unscaledDeltaTime;
            _fade.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 0.4f);
            yield return null;
        }
        _fade.alpha = 0f;
        _fade.blocksRaycasts = false;
    }

    public void LoadScene(int index, string name)
    {
        if (_loading) return;
        _loading = true;
        StartCoroutine(FadeOutAndLoad(index, name));
    }

    private IEnumerator FadeOutAndLoad(int index, string name)
    {
        SSAudio.Play("ss_whoosh", 0.6f, 0.05f);
        _fade.blocksRaycasts = true;
        float t = 0f;
        float start = _fade.alpha;
        while (t < 0.3f)
        {
            t += Time.unscaledDeltaTime;
            _fade.alpha = Mathf.Lerp(start, 1f, Mathf.SmoothStep(0f, 1f, t / 0.3f));
            yield return null;
        }
        _fade.alpha = 1f;
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(name)) SceneManager.LoadScene(name);
        else SceneManager.LoadScene(index);
    }

    // ------------------------------------------------------------------ time effects

    /// <summary>Freeze the game for a moment (makes hits feel heavy). Not repeated too often.</summary>
    public void HitStop(float seconds, float minGap = 0.2f)
    {
        if (!_controlTime) return;
        float now = Time.unscaledTime;
        if (now - _lastHitStop < minGap) return;
        _lastHitStop = now;
        _hitStopUntil = Mathf.Max(_hitStopUntil, now + seconds);
    }

    public void SlowMotion(float scale, float seconds)
    {
        if (!_controlTime) return;
        _slowScale = scale;
        _slowUntil = Time.unscaledTime + seconds;
    }

    public void Flash(float alpha)
    {
        _flashAlpha = Mathf.Max(_flashAlpha, alpha * (SSSettings.Flashes ? 1f : 0.2f));
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        SSShake.Tick(dt);
        SSUi.Tick(dt);

        if (_controlTime && !_loading)
        {
            float now = Time.unscaledTime;
            float ts = 1f;
            if (now < _slowUntil) ts = _slowScale;
            if (now < _hitStopUntil) ts = 0.03f;
            if (SSPause.IsOpen || SSHud.Counting) ts = 0f; // FINAL PASS: frozen while paused / counting down
            Time.timeScale = ts;
        }
        SSMusic.Tick(dt);

        _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, dt * 2.5f);
        if (_flash != null) _flash.color = new Color(1f, 1f, 1f, _flashAlpha);
    }
}
