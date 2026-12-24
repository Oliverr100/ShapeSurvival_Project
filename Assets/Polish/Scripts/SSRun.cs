using UnityEngine;

/// <summary>
/// POLISH: numbers about the current run for the HUD and the results card (shots, hits, kills, combo).
/// Only counted and shown - the score is still the time survived.
/// </summary>
public static class SSRun
{
    public static int Shots, Hits, Kills, Combo, BestCombo;
    public static float LastKillTime = -100f;
    public const float ComboWindow = 1.5f;

    public static float Accuracy => Shots > 0 ? Mathf.Clamp01((float)Hits / Shots) : 0f;

    /// <summary>0..1 time left before the combo runs out.</summary>
    public static float ComboLeft => Combo >= 2 ? Mathf.Clamp01(1f - (Time.time - LastKillTime) / ComboWindow) : 0f;

    public static void Reset()
    {
        Shots = Hits = Kills = Combo = BestCombo = 0;
        LastKillTime = -100f;
    }

    public static void Shot() { Shots++; }
    public static void Hit() { Hits++; }

    /// <summary>Counts a kill and returns the combo (kills less than 1.5 s apart chain together).</summary>
    public static int Kill(Vector2 pos)
    {
        Combo = Time.time - LastKillTime <= ComboWindow ? Combo + 1 : 1;
        LastKillTime = Time.time;
        Kills++;
        if (Combo > BestCombo) BestCombo = Combo;
        if (Combo >= 2)
        {
            SSAudio.PlayAt("ss_combo", pos, 0.42f, 0f, 1f + 0.07f * Mathf.Min(Combo - 2, 10), 0.02f);
            if (SSHud.Current != null) SSHud.Current.ComboPopup(pos, Combo);
        }
        if (SSHud.Current != null) SSHud.Current.OnKill();
        return Combo;
    }

    public static void Tick()
    {
        if (Combo > 0 && Time.time - LastKillTime > ComboWindow) Combo = 0;
    }
}
