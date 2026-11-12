using System;
using System.Collections.Generic;
using UnityEngine;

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

    public ScoringManager(ScoringConfig config)
    {
        this.config = config;
    }

    public void BeginEncounter()
    {
        collectedFragments.Clear();
        panicBonusCount = 0;
        bossCleared = false;
        BossCompletionPoints = TimeBonus = FragmentPoints = PanicPreventionPoints = BonusPoints = 0;
        EncounterTime = 0f;
        OnScoreChanged?.Invoke();
    }

    public void AddScore(int amount)
    {
        if (amount <= 0)
            return;
        BonusPoints += amount;
        Changed($"Bonus+{amount}");
    }

    public void AddBossClearScore()
    {
        if (bossCleared)
            return;
        bossCleared = true;
        BossCompletionPoints = config.bossClearPoints;
        Changed("Boss cleared");
    }

    public void AddFragmentScore(string fragmentId)
    {
        if (string.IsNullOrEmpty(fragmentId) || !collectedFragments.Add(fragmentId))
            return;
        FragmentPoints += config.fragmentPoints;
        Changed($"Fragment {fragmentId}");
    }

    public void AddPanicBonus()
    {
        if (panicBonusCount >= config.maxPanicBonusesperEncounter)
            return;
        panicBonusCount++;
        PanicPreventionPoints += config.panicPreventionPoints;
        Changed("Panic prevented");
    }

    public void RegisterEncounterTime(float seconds)
    {
        EncounterTime = seconds;
        
        //no time bonus for incomplete encounters (GDD)
        TimeBonus = bossCleared ? CalculateTimeBonus(seconds) : 0;
        Changed($"Time {seconds:F1}s");
    }

    //full bonus at/under target clear time, linear down to 0 at 2x target
    private int CalculateTimeBonus(float seconds)
    {
        var t = Math.Clamp((seconds - config.targetClearTime) / config.targetClearTime, 0f, 1f);
        return (int)(config.maxTimeBonus * (1f - t));
    }

    private void Changed(string reason)
    {
        Debug.Log($"ScoringManger: {reason}. Total: {TotalScore}");
        OnScoreChanged?.Invoke();
    }
}
