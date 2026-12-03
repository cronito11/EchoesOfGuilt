/*
 * Program:        Echoes of Guilt
 * File:           DifficultySettings.cs
 * Author:         Chiayi Lin
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Stores the selected difficulty for the whole game and saves it between sessions.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-02  Chiayi Lin  Add difficulty selection
 */
using System;
using UnityEngine;

/// <summary>
/// The current difficulty, shared by every scene (registered as a singleton in RootLifetimeScope).
/// Saved in PlayerPrefs so the choice is kept after the game closes.
/// </summary>
public sealed class DifficultySettings
{
    private const string PrefsKey = "Difficulty";
    private const Difficulty DefaultDifficulty = Difficulty.Medium;

    public Difficulty Current { get; private set; }

    /// <summary>Raised after the difficulty changes.</summary>
    public event Action<Difficulty> Changed;

    /// <summary>Loads the saved difficulty (Medium if none or invalid).</summary>
    public DifficultySettings()
    {
        int saved = PlayerPrefs.GetInt(PrefsKey, (int)DefaultDifficulty);
        Current = Enum.IsDefined(typeof(Difficulty), saved) ? (Difficulty)saved : DefaultDifficulty;
    }

    /// <summary>Changes and saves the difficulty.</summary>
    public void Set(Difficulty difficulty)
    {
        if (difficulty == Current)
            return;

        Current = difficulty;
        PlayerPrefs.SetInt(PrefsKey, (int)difficulty);
        PlayerPrefs.Save();

        Changed?.Invoke(difficulty);
    }
}
