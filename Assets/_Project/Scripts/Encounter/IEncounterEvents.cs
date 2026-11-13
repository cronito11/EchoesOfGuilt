/*
 * Program:        Echoes of Guilt
 * File:           IEncounterEvents.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    Interface for encounter events (player/boss defeated, encounter ended).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 */
using System;

/// <summary>Encounter events that other systems (boss, spawner, UI) can listen to.</summary>
public interface IEncounterEvents
{
    event Action PlayerDefeated;
    event Action BossDefeated;
    event Action<EncounterOutcome> Ended;

    bool IsResolved { get; }
    bool IsEnded { get; }
}
