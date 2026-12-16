using UnityEngine;

/// <summary>POLISH: medals for time survived (shown on the HUD, results card and main menu). Score is still just time.</summary>
public static class SSRank
{
    public static readonly float[] At = { 10f, 20f, 30f, 45f, 60f };
    public static readonly string[] Names = { "BRONZE", "SILVER", "GOLD", "DIAMOND", "LEGEND" };
    public static readonly Color[] Cols =
    {
        new Color(0.9f, 0.56f, 0.32f), new Color(0.78f, 0.86f, 0.96f), new Color(1f, 0.82f, 0.25f),
        new Color(0.42f, 0.95f, 1f), new Color(1f, 0.42f, 0.9f)
    };
    public static readonly Color None = new Color(0.4f, 0.47f, 0.56f);

    /// <summary>-1 = no medal yet.</summary>
    public static int Of(float seconds)
    {
        int r = -1;
        for (int i = 0; i < At.Length; i++) if (seconds >= At[i]) r = i;
        return r;
    }

    public static string Name(int r) { return r < 0 ? "NO MEDAL" : Names[r]; }
    public static Color Col(int r) { return r < 0 ? None : Cols[r]; }

    /// <summary>"NEXT: GOLD AT 30 S" style hint, or a final message for the top medal.</summary>
    public static string NextHint(float seconds)
    {
        int r = Of(seconds);
        if (r >= At.Length - 1) return "TOP MEDAL REACHED";
        return "NEXT: " + Names[r + 1] + " AT " + At[r + 1].ToString("0") + " S";
    }
}
