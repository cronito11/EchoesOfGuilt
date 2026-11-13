/*
 * Program:        Echoes of Guilt
 * File:           ScoringManager.cs
 * Author:         Siying Li
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-11
 * Description:    Calculates and stores the encounter score (boss clear, time bonus, fragments, panic, bonus).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Siying Li                   Add Scoring
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 */
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Tracks every score category and the total, using the GDD scoring formula.</summary>
public sealed class ScoringManager : IScoreService, IScoreReader
{
    private readonly ScoringConfig config;
    private readonly HashSet<string> collectedFragments = new();

    private int panicBonusCount;
    private bool bossCleared; 

    public int BossCompletionPoints { get; private set; }
    public int TimeBonus { get; private set; }
    public int FragmentPoints { get; private set; }
    public int PanicPreventionPoints { get; private set; }
    public int BonusPoints { get; private set; }
    public float EncounterTime { get; private set; }

    // GDD Formula + bonus pickups
    public int TotalScore =>
        BossCompletionPoints + TimeBonus + FragmentPoints + PanicPreventionPoints + BonusPoints;

    public event Action OnScoreChanged;

    /// <summary>Created by VContainer with the scoring config.</summary>
    public ScoringManager(ScoringConfig config)
    {
        this.config = config;
    }

    /// <summary>Resets every score value at the start of an encounter.</summary>
    public void BeginEncounter()
    {
        collectedFragments.Clear();
        panicBonusCount = 0;
        bossCleared = false;
        BossCompletionPoints = TimeBonus = FragmentPoints = PanicPreventionPoints = BonusPoints = 0;
        EncounterTime = 0f;
        OnScoreChanged?.Invoke();
    }

    /// <summary>Adds bonus points.</summary>
    public void AddScore(int amount)
    {
        if (amount <= 0)
            return;
        BonusPoints += amount;
        Changed($"Bonus+{amount}");
    }

    /// <summary>Awards the boss-clear points once.</summary>
    public void AddBossClearScore()
    {
        if (bossCleared)
            return;
        bossCleared = true;
        BossCompletionPoints = config.bossClearPoints;
        Changed("Boss cleared");
    }

    /// <summary>Awards points for a fragment the first time it is collected.</summary>
    public void AddFragmentScore(string fragmentId)
    {
        if (string.IsNullOrEmpty(fragmentId) || !collectedFragments.Add(fragmentId))
            return;
        FragmentPoints += config.fragmentPoints;
        Changed($"Fragment {fragmentId}");
    }

    /// <summary>Awards panic-prevention points, up to the per-encounter limit.</summary>
    public void AddPanicBonus()
    {
        if (panicBonusCount >= config.maxPanicBonusesperEncounter)
            return;
        panicBonusCount++;
        PanicPreventionPoints += config.panicPreventionPoints;
        Changed("Panic prevented");
    }

    /// <summary>Stores the encounter time and computes the time bonus.</summary>
    public void RegisterEncounterTime(float seconds)
    {
        EncounterTime = seconds;
        
        //no time bonus for incomplete encounters (GDD)
        TimeBonus = bossCleared ? CalculateTimeBonus(seconds) : 0;
        Changed($"Time {seconds:F1}s");
    }

    //full bonus at/under target clear time, linear down to 0 at 2x target
    /// <summary>Calculates the time bonus.</summary>
    private int CalculateTimeBonus(float seconds)
    {
        var t = Math.Clamp((seconds - config.targetClearTime) / config.targetClearTime, 0f, 1f);
        return (int)(config.maxTimeBonus * (1f - t));
    }

    /// <summary>Logs the change and raises OnScoreChanged.</summary>
    private void Changed(string reason)
    {
        Debug.Log($"ScoringManger: {reason}. Total: {TotalScore}");
        OnScoreChanged?.Invoke();
    }
}
