using System;

public interface IEncounterEvents
{
    event Action PlayerDefeated;
    event Action BossDefeated;
    event Action<EncounterOutcome> Ended;

    bool IsResolved { get; }
    bool IsEnded { get; }
}
