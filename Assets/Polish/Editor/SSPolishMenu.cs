using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// POLISH (editor only): Tools > Polish menu for Shape Survival.
///  1 - Set Up Polish: imports the effect textures / sounds and makes the effect materials + the on/off switch.
///  Use New Game / Use Old Game: turns the whole polish on or off (the old game is untouched).
///  Test > ...: play-mode helpers (god mode, screenshots, spawn enemies, record test, skip ahead 15 s).
///  FINAL PASS: Set Up also imports the UI sprites, music, the Oxanium font (TextMeshPro assets + glow materials),
///  the living-grid material, and switches the web page template.
///  WebGL Test Build: builds to Builds/WebGL-Test (does not touch FINAL_WEB_BUILD).
///  FINAL Web Build: rebuilds the FINAL_WEB_BUILD folder (asks first).
/// </summary>
public static class SSPolishMenu
{
    const string Root = "Assets/Polish";
    const string Fx = Root + "/Resources/SSFx";
    const string Audio = Root + "/Resources/SSAudio";
    const string Ui = Root + "/Resources/SSUI";
    const string Music = Root + "/Resources/SSMusic";
    const string Fonts = Root + "/Fonts";
    const string SettingsPath = Root + "/Resources/SSPolishSettings.asset";
    const string WebTemplate = "PROJECT:ShapeSurvival";
    const string DefaultTemplate = "APPLICATION:Default";
    const string Chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·×—…°";

    [MenuItem("Tools/Polish/1 - Set Up Polish (effects, sounds, switch)")]
    public static void Setup()
    {
        var log = new StringBuilder();
        AssetDatabase.Refresh();

        // textures -> sprites
        SetupSprite(Fx + "/ss_soft.png", 128, false);
        SetupSprite(Fx + "/ss_ring.png", 128, false);
        SetupSprite(Fx + "/ss_streak.png", 64, false);
        SetupSprite(Fx + "/ss_shard.png", 32, false);
        SetupSprite(Fx + "/ss_nose.png", 32, false);
        SetupSprite(Fx + "/ss_grid.png", 32, true);
        SetupSprite(Fx + "/ss_line.png", 32, false);

        // sounds
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Audio }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ai = AssetImporter.GetAtPath(p) as AudioImporter;
            if (ai == null) continue;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            ai.defaultSampleSettings = s;
            ai.forceToMono = true;
            ai.SaveAndReimport();
        }

        // materials (built-in render pipeline, additive for glow)
        Shader add = FirstShader(log, "Legacy Shaders/Particles/Additive", "Mobile/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default");
        Shader alpha = FirstShader(log, "Legacy Shaders/Particles/Alpha Blended", "Mobile/Particles/Alpha Blended", "Sprites/Default");
        MakeMat(Fx + "/ss_add.mat", add, Fx + "/ss_soft.png");
        MakeMat(Fx + "/ss_add_sprite.mat", add, Fx + "/ss_soft.png");
        MakeMat(Fx + "/ss_add_streak.mat", add, Fx + "/ss_streak.png");
        MakeMat(Fx + "/ss_add_ring.mat", add, Fx + "/ss_ring.png");
        MakeMat(Fx + "/ss_add_line.mat", add, Fx + "/ss_line.png");
        MakeMat(Fx + "/ss_alpha_shard.mat", alpha, Fx + "/ss_shard.png");

        // ---------------- FINAL PASS
        // living grid material
        SetupSprite(Fx + "/ss_gridline.png", 32, false);
        MakeMat(Fx + "/ss_grid.mat", add, Fx + "/ss_gridline.png");

        // UI sprites (9-slice borders for the panels / chips / pills)
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Ui }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(p);
            Vector4 border = Vector4.zero;
            if (n == "ui_panel" || n == "ui_panel_line") border = new Vector4(20, 20, 20, 20);
            else if (n == "ui_chip" || n == "ui_chip_line") border = new Vector4(14, 14, 14, 14);
            else if (n == "ui_panel_glow") border = new Vector4(48, 48, 48, 48);
            else if (n == "ui_round" || n == "ui_round_line") border = new Vector4(10, 10, 10, 10);
            else if (n == "ui_pill") border = new Vector4(16, 15, 16, 15);
            float ppu = (n == "ss_square" || n == "ss_circle") ? 64f : 100f;
            SetupSprite(p, ppu, n == "ui_stripes", border);
        }
        log.AppendLine("UI sprites: " + AssetDatabase.FindAssets("t:Texture2D", new[] { Ui }).Length);

        // music (stereo, compressed)
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Music }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ai = AssetImporter.GetAtPath(p) as AudioImporter;
            if (ai == null) continue;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.55f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = false;
            ai.loadInBackground = false;
            ai.SaveAndReimport();
        }

        // fonts: Oxanium -> TextMeshPro font assets (+ glow materials for the big titles)
        TMP_FontAsset heavy = null;
        MakeFont(log, Fonts + "/Oxanium-Medium.ttf", Ui + "/OxaniumMedium.asset");
        MakeFont(log, Fonts + "/Oxanium-Bold.ttf", Ui + "/OxaniumBold.asset");
        heavy = MakeFont(log, Fonts + "/Oxanium-ExtraBold.ttf", Ui + "/OxaniumHeavy.asset");
        if (heavy != null)
        {
            MakeGlowMat(heavy, Ui + "/OxaniumHeavy Glow White.mat", new Color(1f, 1f, 1f, 0.32f));
            MakeGlowMat(heavy, Ui + "/OxaniumHeavy Glow Cyan.mat", new Color(0.3f, 0.85f, 1f, 0.6f));
            MakeGlowMat(heavy, Ui + "/OxaniumHeavy Glow Gold.mat", new Color(1f, 0.72f, 0.15f, 0.6f));
            MakeGlowMat(heavy, Ui + "/OxaniumHeavy Glow Red.mat", new Color(1f, 0.22f, 0.3f, 0.6f));
        }

        // the on/off switch
        var settings = AssetDatabase.LoadAssetAtPath<SSPolishSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<SSPolishSettings>();
            settings.Enabled = true;
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        ApplyWebTemplate(settings.Enabled, log);
        log.AppendLine("polish is " + (settings.Enabled ? "ON (new game)" : "OFF (old game)"));
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/SSSetup.txt", log.ToString());
        Debug.Log("[Polish] Set up done.\n" + log);
    }

    static void SetupSprite(string path, float ppu, bool repeat) { SetupSprite(path, ppu, repeat, Vector4.zero); }

    static void SetupSprite(string path, float ppu, bool repeat, Vector4 border)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("[Polish] Missing " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        var ts = new TextureImporterSettings();
        ti.ReadTextureSettings(ts);
        ts.spriteMeshType = SpriteMeshType.FullRect;
        ts.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(ts);
        ti.spriteBorder = border;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    static Shader FirstShader(StringBuilder log, params string[] names)
    {
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null) { log.AppendLine("shader: " + n); return s; }
        }
        log.AppendLine("WARNING: none of these shaders found: " + string.Join(", ", names));
        return Shader.Find("Sprites/Default");
    }

    static void MakeMat(string path, Shader shader, string texPath)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(m);
    }

    static TMP_FontAsset MakeFont(StringBuilder log, string ttfPath, string outPath)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
        if (existing != null) { log.AppendLine("font ok: " + outPath); return existing; }
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null) { log.AppendLine("WARNING: missing font file " + ttfPath); return null; }
        var fa = TMP_FontAsset.CreateFontAsset(font, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        if (fa == null) { log.AppendLine("WARNING: could not make a font asset from " + ttfPath); return null; }
        fa.name = Path.GetFileNameWithoutExtension(outPath);
        AssetDatabase.CreateAsset(fa, outPath);
        fa.atlasTextures[0].name = fa.name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = fa.name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        string missing;
        fa.TryAddCharacters(Chars, out missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        log.AppendLine("font made: " + outPath + (string.IsNullOrEmpty(missing) ? "" : " (missing: " + missing + ")"));
        return fa;
    }

    static void MakeGlowMat(TMP_FontAsset fa, string path, Color glow)
    {
        Shader sdf = Shader.Find("TextMeshPro/Distance Field");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(fa.material);
            AssetDatabase.CreateAsset(m, path);
        }
        else m.CopyPropertiesFromMaterial(fa.material);
        if (sdf != null) m.shader = sdf;
        m.SetTexture("_MainTex", fa.atlasTexture);
        m.EnableKeyword("GLOW_ON");
        m.SetColor("_GlowColor", glow);
        m.SetFloat("_GlowOffset", 0f);
        m.SetFloat("_GlowInner", 0.05f);
        m.SetFloat("_GlowOuter", 0.5f);
        m.SetFloat("_GlowPower", 0.8f);
        ShaderUtilities.GetShaderPropertyIDs();
        ShaderUtilities.UpdateShaderRatios(m);
        EditorUtility.SetDirty(m);
    }

    /// <summary>The custom web page (Assets/WebGLTemplates/ShapeSurvival) goes with the new game; Unity's default with the old one.</summary>
    static void ApplyWebTemplate(bool on, StringBuilder log)
    {
        bool exists = Directory.Exists("Assets/WebGLTemplates/ShapeSurvival");
        string t = on && exists ? WebTemplate : DefaultTemplate;
        PlayerSettings.WebGL.template = t;
        if (log != null) log.AppendLine("web page template: " + t);
    }

    // ------------------------------------------------------------------ switch

    [MenuItem("Tools/Polish/Use New Game")]
    public static void UseNew() { SetOn(true); }

    [MenuItem("Tools/Polish/Use Old Game")]
    public static void UseOld() { SetOn(false); }

    static void SetOn(bool on)
    {
        var settings = AssetDatabase.LoadAssetAtPath<SSPolishSettings>(SettingsPath);
        if (settings == null)
        {
            if (!on) { Debug.Log("[Polish] The polish is not set up, so the old game is already in use."); return; }
            Setup();
            settings = AssetDatabase.LoadAssetAtPath<SSPolishSettings>(SettingsPath);
        }
        settings.Enabled = on;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        ApplyWebTemplate(on, null);
        Debug.Log("[Polish] Now using the " + (on ? "NEW (polished)" : "OLD (original)") + " game.");
    }

    // ------------------------------------------------------------------ build

    [MenuItem("Tools/Polish/FINAL Web Build (FINAL_WEB_BUILD folder)")]
    public static void BuildFinalWeb()
    {
        if (!EditorUtility.DisplayDialog("Final web build",
                "Rebuild the FINAL_WEB_BUILD folder with the current game?\n\n(The previous one is backed up in _Backup_Before_FinalPolish_2026-12-10.)",
                "Build", "Cancel")) return;
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = "FINAL_WEB_BUILD", target = BuildTarget.WebGL, options = BuildOptions.None };
        BuildReport r = BuildPipeline.BuildPlayer(opts);
        string msg = "FINAL web build: " + r.summary.result + " (" + r.summary.totalErrors + " errors, " + r.summary.totalWarnings + " warnings, "
                     + (r.summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)";
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/SSBuild.txt", msg);
        Debug.Log("[Polish] " + msg);
    }

    [MenuItem("Tools/Polish/WebGL Test Build")]
    public static void BuildWebGL()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = "Builds/WebGL-Test", target = BuildTarget.WebGL, options = BuildOptions.None };
        BuildReport r = BuildPipeline.BuildPlayer(opts);
        string msg = "WebGL test build: " + r.summary.result + " (" + r.summary.totalErrors + " errors, " + r.summary.totalWarnings + " warnings, "
                     + (r.summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)";
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/SSBuild.txt", msg);
        Debug.Log("[Polish] " + msg);
    }

    // ------------------------------------------------------------------ play-mode tests

    [MenuItem("Tools/Polish/Test/God mode on-off")]
    static void God()
    {
        SSPolish.GodMode = !SSPolish.GodMode;
        Debug.Log("[Polish test] God mode " + (SSPolish.GodMode ? "ON" : "OFF"));
    }

    static int _shot;

    [MenuItem("Tools/Polish/Test/Save screenshot _F9")]
    static void Screenshot()
    {
        Directory.CreateDirectory("Temp/Shots");
        string path = "Temp/Shots/ss_" + (++_shot) + ".png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[Polish test] screenshot " + path);
    }

    [MenuItem("Tools/Polish/Test/Spawn 8 enemies around me _F6")]
    static void SpawnRing()
    {
        if (!Application.isPlaying) return;
        var sp = Object.FindFirstObjectByType<EnemySpawner>();
        var p = Object.FindFirstObjectByType<PlayerAction>();
        if (sp == null || p == null || sp.enemyPrefab == null) return;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            Vector3 pos = p.transform.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 4.5f;
            Object.Instantiate(sp.enemyPrefab, pos, Quaternion.identity);
        }
    }

    [MenuItem("Tools/Polish/Test/Destroy every enemy _F7")]
    static void KillAll()
    {
        if (!Application.isPlaying) return;
        foreach (var e in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.TakeDamage();
    }

    [MenuItem("Tools/Polish/Test/Lose now (game over)")]
    static void LoseNow()
    {
        if (!Application.isPlaying) return;
        bool god = SSPolish.GodMode;
        SSPolish.GodMode = false;
        var p = Object.FindFirstObjectByType<PlayerAction>();
        if (p != null) p.TakeDamage();
        SSPolish.GodMode = god;
    }

    [MenuItem("Tools/Polish/Test/Skip ahead 15 s (stage, music, banners) _F8")]
    static void SkipAhead()
    {
        if (!Application.isPlaying) return;
        SSHeat.DebugOffset += 15f;
        Debug.Log("[Polish test] Arena time +" + SSHeat.DebugOffset + " s (only the look and music - the timer and score are real).");
    }

    [MenuItem("Tools/Polish/Test/Reset the Settings panel options")]
    static void ResetOptions()
    {
        foreach (string k in new[] { "SS_Music", "SS_Sfx", "SS_Shake", "SS_Flashes", "SS_ColorBlind", "SS_Countdown", "SS_CamLean", "SS_EdgeArrows" })
            PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        SSSettings.Load();
        Debug.Log("[Polish test] Settings options back to default.");
    }

    const string RealBestKey = "SSPolish_RealBestTime";

    [MenuItem("Tools/Polish/Test/Pretend my best time is 5 s (keeps the real one)")]
    static void FakeBest()
    {
        if (!EditorPrefs.HasKey(RealBestKey)) EditorPrefs.SetFloat(RealBestKey, PlayerPrefs.GetFloat("BestTime", 0f));
        PlayerPrefs.SetFloat("BestTime", 5f);
        PlayerPrefs.Save();
        Debug.Log("[Polish test] Best time set to 5 s for testing. Real best (" + EditorPrefs.GetFloat(RealBestKey) + ") is kept - use Restore my real best time.");
    }

    [MenuItem("Tools/Polish/Test/Restore my real best time")]
    static void RestoreBest()
    {
        if (!EditorPrefs.HasKey(RealBestKey)) { Debug.Log("[Polish test] Nothing to restore."); return; }
        float real = EditorPrefs.GetFloat(RealBestKey);
        if (real > 0f) PlayerPrefs.SetFloat("BestTime", real);
        else PlayerPrefs.DeleteKey("BestTime");
        PlayerPrefs.Save();
        EditorPrefs.DeleteKey(RealBestKey);
        Debug.Log("[Polish test] Best time restored to " + real);
    }
}
