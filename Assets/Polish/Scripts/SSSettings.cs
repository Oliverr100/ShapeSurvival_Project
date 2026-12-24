using System;
using UnityEngine;

/// <summary>
/// POLISH: the player's options from the Settings panel (main menu and pause menu), saved in PlayerPrefs.
/// None of them change the rules of the game - they only change sound, screen effects and extra help.
/// </summary>
public static class SSSettings
{
    public static float Music = 0.8f;
    public static float Sfx = 1f;
    public static bool Shake = true;
    public static bool Flashes = true;
    public static bool ColorBlind = false;
    public static bool Countdown = true;
    public static bool CamLean = false; // off by default: the camera follows exactly like the original
    public static bool EdgeArrows = true;

    public static event Action Changed;

    public static void Load()
    {
        Music = PlayerPrefs.GetFloat("SS_Music", 0.8f);
        Sfx = PlayerPrefs.GetFloat("SS_Sfx", 1f);
        Shake = PlayerPrefs.GetInt("SS_Shake", 1) == 1;
        Flashes = PlayerPrefs.GetInt("SS_Flashes", 1) == 1;
        ColorBlind = PlayerPrefs.GetInt("SS_ColorBlind", 0) == 1;
        Countdown = PlayerPrefs.GetInt("SS_Countdown", 1) == 1;
        CamLean = PlayerPrefs.GetInt("SS_CamLean", 0) == 1;
        EdgeArrows = PlayerPrefs.GetInt("SS_EdgeArrows", 1) == 1;
        SSAudio.Volume = Sfx;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("SS_Music", Music);
        PlayerPrefs.SetFloat("SS_Sfx", Sfx);
        PlayerPrefs.SetInt("SS_Shake", Shake ? 1 : 0);
        PlayerPrefs.SetInt("SS_Flashes", Flashes ? 1 : 0);
        PlayerPrefs.SetInt("SS_ColorBlind", ColorBlind ? 1 : 0);
        PlayerPrefs.SetInt("SS_Countdown", Countdown ? 1 : 0);
        PlayerPrefs.SetInt("SS_CamLean", CamLean ? 1 : 0);
        PlayerPrefs.SetInt("SS_EdgeArrows", EdgeArrows ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>Call after changing a value: applies it right away and saves.</summary>
    public static void Apply()
    {
        SSAudio.Volume = Sfx;
        Save();
        if (Changed != null) Changed();
    }

    /// <summary>The player's colour: its normal neon colour, or a strong blue with the colour-blind option
    /// (blue against red stays easy to tell apart with every common kind of colour blindness).</summary>
    public static Color PlayerColor(Color original)
    {
        return ColorBlind ? new Color(0.3f, 0.55f, 1f, original.a) : original;
    }
}
