using UnityEngine;

/// <summary>
/// POLISH: "the arena heats up". Purely visual stages by time survived: the grid, background, HUD accents and
/// music change every 15 seconds (calm blue -> violet -> magenta -> red -> melting amber). The player and the
/// enemies always keep their original neon colours, and the spawn rate and speeds are not touched.
/// </summary>
public static class SSHeat
{
    public static readonly float[] Starts = { 0f, 15f, 30f, 45f, 60f };
    public static readonly string[] Names = { "CALM", "WARMING UP", "HEATED", "BOILING", "MELTDOWN" };

    static readonly Color[] GridCols =
    {
        new Color(0.25f, 0.72f, 1f), new Color(0.42f, 0.48f, 1f), new Color(0.72f, 0.36f, 1f),
        new Color(1f, 0.3f, 0.72f), new Color(1f, 0.32f, 0.3f)
    };
    static readonly Color[] AccentCols =
    {
        new Color(0.36f, 0.86f, 1f), new Color(0.55f, 0.62f, 1f), new Color(0.82f, 0.5f, 1f),
        new Color(1f, 0.45f, 0.8f), new Color(1f, 0.5f, 0.38f)
    };
    /// <summary>The enemies' original neon red (NeonRed material) - it never changes.</summary>
    static readonly Color EnemyRed = new Color(1f, 0f, 0f);
    // stage 1 is the game's original background colour; later stages only tint it a little
    static readonly Color[] BgCols =
    {
        new Color(0.0876f, 0.0939f, 0.1038f), new Color(0.085f, 0.087f, 0.118f), new Color(0.098f, 0.08f, 0.118f),
        new Color(0.112f, 0.076f, 0.102f), new Color(0.118f, 0.08f, 0.078f)
    };

    /// <summary>Seconds survived in this run (set by the HUD every frame). The menu drives it on its own.</summary>
    public static float RunTime;
    /// <summary>Editor test only: pretend more time has passed (Tools > Polish > Test > Skip ahead 15 s).</summary>
    public static float DebugOffset;
    /// <summary>When set (menu), this level is used instead of the run time.</summary>
    public static float OverrideLevel = -1f;

    public static float Time => RunTime + DebugOffset;

    /// <summary>0..4, smooth (each change blends over 1.5 s).</summary>
    public static float Level
    {
        get
        {
            if (OverrideLevel >= 0f) return Mathf.Clamp(OverrideLevel, 0f, 4f);
            float t = Time;
            float lvl = 0f;
            for (int i = 1; i < Starts.Length; i++)
                lvl += Mathf.Clamp01((t - Starts[i]) / 1.5f);
            return lvl;
        }
    }

    public static int Stage
    {
        get
        {
            float t = Time;
            int s = 0;
            for (int i = 1; i < Starts.Length; i++) if (t >= Starts[i]) s = i;
            return s;
        }
    }

    /// <summary>0..1 progress through the current stage (1 in the last stage).</summary>
    public static float StageProgress
    {
        get
        {
            int s = Stage;
            if (s >= Starts.Length - 1) return 1f;
            return Mathf.Clamp01((Time - Starts[s]) / (Starts[s + 1] - Starts[s]));
        }
    }

    static Color Sample(Color[] cols)
    {
        float l = Level;
        int a = Mathf.Clamp(Mathf.FloorToInt(l), 0, cols.Length - 1);
        int b = Mathf.Min(a + 1, cols.Length - 1);
        return Color.Lerp(cols[a], cols[b], l - a);
    }

    public static Color Grid => Sample(GridCols);
    public static Color Accent => Sample(AccentCols);
    public static Color Enemy => EnemyRed;
    public static Color Background => Sample(BgCols);
    public static Color AccentOf(int stage) { return AccentCols[Mathf.Clamp(stage, 0, AccentCols.Length - 1)]; }
}
