using UnityEngine;

/// <summary>
/// POLISH: connects GameManager to the new UI.
///  - Init: builds the HUD (timer, best bar, medal, stage, kills / combo, countdown, banners) and the pause menu
///  - OnTimer: every frame with the time survived (timer pulse every second, big pulse every 10 s, NEW RECORD! chip)
///  - OnGameOver: hides the original game over text / buttons and shows the new results card
/// The first pass's timer pulse, record pop and game-over pop-in now live in SSHud and SSResults.
/// </summary>
public static class SSUi
{
    private static GameManager _gm;
    private static float _lastScore;

    /// <summary>Forget the previous scene's UI (SSHost calls this on every scene load).</summary>
    public static void Clear()
    {
        _gm = null;
        _lastScore = 0f;
    }

    public static void Init(GameManager gm)
    {
        _gm = gm;
        _lastScore = 0f;
        SSHud.Create(gm);
        SSPause.Create(gm);
    }

    /// <summary>GameManager calls this every frame with the time survived.</summary>
    public static void OnTimer(float score)
    {
        _lastScore = score;
        if (SSHud.Current != null) SSHud.Current.OnTimer(score);
    }

    public static void OnGameOver(bool newRecord)
    {
        if (_gm == null) return;
        // GameManager has just switched its own game over text and buttons on - the results card replaces them
        if (_gm.gameOverText != null) _gm.gameOverText.gameObject.SetActive(false);
        if (_gm.restartButton != null) _gm.restartButton.SetActive(false);
        if (_gm.homeButton != null) _gm.homeButton.SetActive(false);
        float oldBest = SSHud.Current != null ? SSHud.Current.BestAtStart : PlayerPrefs.GetFloat("BestTime", 0f);
        if (SSHud.Current != null) SSHud.Current.Hide();
        SSResults.Show(_gm, _lastScore, oldBest, newRecord);
        SSMusic.Results();
    }

    /// <summary>Called every frame by SSHost (the new screens animate themselves).</summary>
    public static void Tick(float dt) { }
}
