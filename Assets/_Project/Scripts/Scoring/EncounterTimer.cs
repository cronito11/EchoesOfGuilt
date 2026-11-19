/*
 * Program:        Echoes of Guilt
 * File:           EncounterTimer.cs
 * Author:         Siying Li
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Measures how long the boss encounter takes and reports it to scoring.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Siying Li  Add Scoring
 *   2026-11-19  Yu-Hsuan Chen  Start timing when the fight begins (after the boss intro)
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager and ScoringManager.
using VContainer;

/// <summary>Counts encounter time (excluding pauses) and reports it to scoring when stopped.</summary>
public class EncounterTimer : MonoBehaviour, IFrameTick
{
    private TimeManager timeManager;
    private ScoringManager scoring;

    private bool running; 

    public float Elapsed { get; private set; }

    // VContainer calls this after creation.
    /// <summary>Receives the services the timer needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, ScoringManager scoring)
    {
        this.timeManager = timeManager;
        this.scoring = scoring;
    }

    /// <summary>Registers for ticks; timing waits for <see cref="Begin"/>.</summary>
    private void Start()
    {
        timeManager.RegisterFrame(this);
    }

    /// <summary>Resets the score and starts timing. Called by EncounterFlow when the fight begins.</summary>
    public void Begin()
    {
        if (running) return;
        scoring.BeginEncounter();
        Elapsed = 0f;
        running = true;
    }

    /// <summary>Unregisters from the time manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
    }

    /// <summary>Adds frame time while running.</summary>
    public void Tick(float deltaTime)
    {
        if (running)
            Elapsed += deltaTime;
    }

    /// <summary>Stops timing and reports the time to scoring.</summary>
    public void Stop()
    {
        running = false;
        scoring.RegisterEncounterTime(Elapsed);
    }



}
