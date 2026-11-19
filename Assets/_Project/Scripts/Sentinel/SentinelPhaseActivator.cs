/*
 * Program:        Echoes of Guilt
 * File:           SentinelPhaseActivator.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Wakes Eye Sentinels when the boss reaches a set phase (and optionally puts them to sleep later).
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-19  Yu-Hsuan Chen  Phase 0 eyes wake when the boss intro actually ends
 */
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager so the wake-up delay follows the game's pause.
using VContainer;

/// <summary>
/// Connects a boss's phases to Eye Sentinels. The only link between the two: the boss and the eyes do not
/// know about each other. The eyes wake once the boss starts attacking in the chosen phase (after the intro
/// for phase 0, after the phase transition otherwise).
/// Add this GameObject to the scene's MainScope "Auto Inject Game Objects" list.
/// </summary>
public sealed class SentinelPhaseActivator : MonoBehaviour, IFrameTick
{
    [SerializeField] private BossController boss;
    [SerializeField] private EyeSentinelController[] sentinels;
    [Tooltip("Boss phase (0 = first) from which the eyes are awake.")]
    [SerializeField, Min(0)] private int activateAtPhase = 1;
    [Tooltip("Boss phase from which the eyes sleep again. -1 = stay awake until the encounter ends.")]
    [SerializeField, Min(-1)] private int deactivateAtPhase = -1;
    [Tooltip("Extra seconds after the boss starts attacking before the eyes wake.")]
    [SerializeField, Min(0f)] private float extraDelay;

    private TimeManager timeManager;
    private float wakeTimer = -1f; // < 0 = nothing pending

    // VContainer calls this after creation.
    /// <summary>Receives the tick manager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager) => this.timeManager = timeManager;

    /// <summary>Subscribes to the boss and checks the starting phase.</summary>
    private void Start()
    {
        if (boss == null || timeManager == null)
        {
            Debug.LogWarning($"{nameof(SentinelPhaseActivator)} needs a boss and must be injected by MainScope.", this);
            enabled = false;
            return;
        }
        boss.PhaseChanged += OnPhaseChanged;
        timeManager.RegisterFrame(this);
        if (activateAtPhase == 0)
        {
            if (boss.IntroDone) ScheduleWake(0f);
            else boss.IntroFinished += OnIntroFinished;
        }
    }

    /// <summary>Unsubscribes.</summary>
    private void OnDestroy()
    {
        if (boss != null)
        {
            boss.PhaseChanged -= OnPhaseChanged;
            boss.IntroFinished -= OnIntroFinished;
        }
        if (timeManager != null) timeManager.UnregisterFrame(this);
    }

    /// <summary>Counts down a pending wake-up.</summary>
    public void Tick(float deltaTime)
    {
        if (wakeTimer < 0f)
            return;
        wakeTimer -= deltaTime;
        if (wakeTimer > 0f)
            return;
        wakeTimer = -1f;
        foreach (var sentinel in sentinels)
            if (sentinel != null)
                sentinel.Activate();
    }

    /// <summary>Wakes or puts the eyes to sleep for the new phase.</summary>
    private void OnPhaseChanged(int phase)
    {
        if (deactivateAtPhase >= 0 && phase >= deactivateAtPhase)
        {
            wakeTimer = -1f;
            foreach (var sentinel in sentinels)
                if (sentinel != null)
                    sentinel.Deactivate();
            return;
        }
        if (phase >= activateAtPhase && wakeTimer < 0f)
            ScheduleWake(boss.Data.phaseTransitionDuration);
    }

    /// <summary>Phase 0: the boss starts attacking now.</summary>
    private void OnIntroFinished() => ScheduleWake(0f);

    /// <summary>Wakes the eyes after the boss's own wait plus the extra delay.</summary>
    private void ScheduleWake(float bossWait) => wakeTimer = Mathf.Max(0f, bossWait) + extraDelay;
}
