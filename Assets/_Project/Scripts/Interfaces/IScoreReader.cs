using System;

public interface IScoreReader
{
    int BossCompletionPoints { get; }
    int TimeBonus { get; }
    int FragmentPoints { get; }
    int PanicPreventionPoints { get; }
    int BonusPoints { get; }
    int TotalScore { get; }
    float EncounterTime { get; }

    event Action OnScoreChanged;

}