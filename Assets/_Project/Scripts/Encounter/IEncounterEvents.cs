/*
 * Program:        Echoes of Guilt
 * File:           IEncounterEvents.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Interface for encounter events (started, player/boss defeated, encounter ended).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 *   2026-11-19  Yu-Hsuan Chen  Add Started (the fight begins after the boss intro)
 */
using System;

/// <summary>Encounter events that other systems (boss, spawner, UI) can listen to.</summary>
public interface IEncounterEvents
{
    /// <summary>Raised when the fight begins (after the boss intro). Before it, players can't act and nothing drains.</summary>
    event Action Started;
    event Action PlayerDefeated;
    event Action BossDefeated;
    event Action<EncounterOutcome> Ended;

    /// <summary>True once the fight has begun.</summary>
    bool IsStarted { get; }
    bool IsResolved { get; }
    bool IsEnded { get; }
}
