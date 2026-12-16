using UnityEngine;

/// <summary>
/// POLISH: one switch for the whole polish pass. The asset lives in Assets/Polish/Resources/SSPolishSettings.asset.
/// Tools > Polish > Use New Game / Use Old Game flips it. With Enabled off, the game plays exactly like before.
/// </summary>
public class SSPolishSettings : ScriptableObject
{
    public bool Enabled = true;
}
