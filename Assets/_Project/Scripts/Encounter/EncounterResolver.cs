/*
 * Program:        Echoes of Guilt
 * File:           EncounterResolver.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    Small state machine that decides the encounter result and times the death sequence.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 */
using System;

/// <summary>Decides who won (first death wins) and waits for the death animation plus a delay before ending.</summary>
public sealed class EncounterResolver
{
    /// <summary>Running = fight in progress, Resolving = waiting for the death sequence, Ended = done.</summary>
    private enum Phase { Running, Resolving, Ended }

    private Phase phase = Phase.Running;
    private DeathSequenceTiming timing;
    private bool animationDone;
    private float waited;
    private float delayElapsed;

    public bool IsResolved => phase != Phase.Running;
    public bool IsEnded => phase == Phase.Ended;
    public EncounterOutcome Outcome { get; private set; }

    public event Action<EncounterOutcome> Resolved;
    public event Action<EncounterOutcome> Ended;

    /// <summary>Reports that the player died.</summary>
    public void ReportPlayerDied(bool waitForAnimation, DeathSequenceTiming deathTiming)
        => Resolve(EncounterOutcome.Lose, waitForAnimation, deathTiming);

    /// <summary>Reports that the boss died.</summary>
    public void ReportBossDied(bool waitForAnimation, DeathSequenceTiming deathTiming)
        => Resolve(EncounterOutcome.Win, waitForAnimation, deathTiming);

    /// <summary>Reports that the death animation has finished.</summary>
    public void ReportDeathAnimationFinished()
    {
        if (phase == Phase.Resolving)
            animationDone = true;
    }

    /// <summary>Waits for the animation (or the maxWait timeout), then the menu delay, then ends.</summary>
    public void Tick(float deltaTime)
    {
        if (phase != Phase.Resolving)
            return;

        if (!animationDone)
        {
            waited += deltaTime;
            if (waited < timing.maxWait)
                return;
            animationDone = true;
            return; // start the menu delay on the next frame, like the old coroutine did
        }

        delayElapsed += deltaTime;
        if (delayElapsed >= timing.menuDelay)
            End();
    }

    /// <summary>Locks in the outcome and starts the death sequence.</summary>
    private void Resolve(EncounterOutcome outcome, bool waitForAnimation, DeathSequenceTiming deathTiming)
    {
        // Whoever dies first decides the result; a later death is ignored.
        if (phase != Phase.Running)
            return;

        phase = Phase.Resolving;
        Outcome = outcome;
        timing = deathTiming;
        animationDone = !waitForAnimation;
        waited = 0f;
        delayElapsed = 0f;
        Resolved?.Invoke(outcome);

        if (animationDone && timing.menuDelay <= 0f)
            End();
    }

    /// <summary>Ends the encounter once.</summary>
    private void End()
    {
        if (phase == Phase.Ended)
            return;
        phase = Phase.Ended;
        Ended?.Invoke(Outcome);
    }
}
