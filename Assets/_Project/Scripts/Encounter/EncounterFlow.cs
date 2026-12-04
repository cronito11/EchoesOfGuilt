/*
 * Program:        Echoes of Guilt
 * File:           EncounterFlow.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-02
 * Description:    Controls a boss encounter: starts it after the boss intro, listens for deaths, waits for animations, then ends it.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 *   2026-11-19  Yu-Hsuan Chen  Start the fight (timer, panic, Started) only after the boss intro
 *   2026-12-02  Chiayi Lin     Record health / sanity for the next level when the boss is beaten
 */
using System;
using UnityEngine.SceneManagement;
// External code: VContainer (hadashiA, MIT) - IStartable makes VContainer call Start() once the scene scope is built.
using VContainer.Unity;

/// <summary>
/// Starts the encounter when the boss intro ends (timer, panic, <see cref="Started"/>), and ends it after a death:
/// stops timer and panic, waits for the animation, then pauses.
/// </summary>
public sealed class EncounterFlow : IEncounterEvents, IStartable, IFrameTick, IDisposable
{
    private readonly PlayerController player;
    private readonly PlayerAnimator playerAnimator;
    private readonly BossHealth boss;
    private readonly BossAnimator bossAnimator;
    private readonly BossController bossController;
    private readonly TimeManager timeManager;
    private readonly EncounterTimer encounterTimer;
    private readonly PanicController panicController;
    private readonly LevelCatalog levelCatalog;
    private readonly DifficultySettings difficulty;
    private readonly PlayerCarryOver carryOver;
    private readonly EncounterResolver resolver = new();

    public event Action Started;
    public event Action PlayerDefeated;
    public event Action BossDefeated;
    public event Action<EncounterOutcome> Ended;

    public bool IsStarted { get; private set; }
    public bool IsResolved => resolver.IsResolved;
    public bool IsEnded => resolver.IsEnded;

    /// <summary>Created by VContainer with the scene's player, boss and services.</summary>
    public EncounterFlow(PlayerController player, BossHealth boss, TimeManager timeManager,
        EncounterTimer encounterTimer, PanicController panicController, LevelCatalog levelCatalog,
        DifficultySettings difficulty, PlayerCarryOver carryOver)
    {
        this.difficulty = difficulty;
        this.carryOver = carryOver;
        this.levelCatalog = levelCatalog;
        this.player = player;
        this.boss = boss;
        this.timeManager = timeManager;
        this.encounterTimer = encounterTimer;
        this.panicController = panicController;
        playerAnimator = player != null ? player.GetComponent<PlayerAnimator>() : null;
        bossAnimator = boss != null ? boss.GetComponent<BossAnimator>() : null;
        bossController = boss != null ? boss.GetComponent<BossController>() : null;
    }

    /// <summary>Called by VContainer at start: subscribes to death events and starts ticking.</summary>
    public void Start()
    {
        resolver.Resolved += OnResolved;
        resolver.Ended += OnEnded;

        if (player != null)
            player.Died += OnPlayerDied;
        if (playerAnimator != null)
            playerAnimator.DeathAnimationFinished += OnPlayerDeathAnimationFinished;
        if (boss != null)
            boss.Died += OnBossDied;
        if (bossAnimator != null)
            bossAnimator.DeathAnimationFinished += OnBossDeathAnimationFinished;

        // Scaled time, so the wait stays in step with the Animators under TimeManager's time scale.
        timeManager.RegisterFrame(this);

        // The fight begins when the boss intro ends (right away if there is no boss intro).
        if (bossController != null && !bossController.IntroDone)
            bossController.IntroFinished += Begin;
        else
            Begin();
    }

    /// <summary>Starts the fight: score timer, panic system, then <see cref="Started"/> for the player and spawner.</summary>
    private void Begin()
    {
        if (IsStarted || resolver.IsResolved) return;
        IsStarted = true;
        encounterTimer.Begin();
        panicController.StartPanicSystem();
        Started?.Invoke();
    }

    /// <summary>Called by VContainer when the scope is destroyed: unsubscribes everything.</summary>
    public void Dispose()
    {
        resolver.Resolved -= OnResolved;
        resolver.Ended -= OnEnded;

        if (player != null)
            player.Died -= OnPlayerDied;
        if (playerAnimator != null)
            playerAnimator.DeathAnimationFinished -= OnPlayerDeathAnimationFinished;
        if (boss != null)
            boss.Died -= OnBossDied;
        if (bossAnimator != null)
            bossAnimator.DeathAnimationFinished -= OnBossDeathAnimationFinished;
        if (bossController != null)
            bossController.IntroFinished -= Begin;

        if (timeManager != null)
            timeManager.UnregisterFrame(this);
    }

    /// <summary>Advances the death-sequence timer.</summary>
    public void Tick(float deltaTime) => resolver.Tick(deltaTime);

    /// <summary>Reports a loss, waiting for the player's death animation if there is one.</summary>
    private void OnPlayerDied()
    {
        var hasAnimator = playerAnimator != null && playerAnimator.HasAnimator;
        var timing = playerAnimator != null ? playerAnimator.DeathTiming : DeathSequenceTiming.Default;
        resolver.ReportPlayerDied(hasAnimator, timing);
    }

    /// <summary>Reports a win, using the boss's death timing for this level.</summary>
    private void OnBossDied()
    {
        var hasAnimator = bossAnimator != null && bossAnimator.HasAnimator;
        var timing = levelCatalog != null
            ? levelCatalog.GetBossDeathTiming(SceneManager.GetActiveScene().name)
            : DeathSequenceTiming.Default;
        resolver.ReportBossDied(hasAnimator, timing);
    }

    /// <summary>Lets the resolver continue once the player's death animation is done.</summary>
    private void OnPlayerDeathAnimationFinished()
    {
        if (resolver.Outcome == EncounterOutcome.Lose)
            resolver.ReportDeathAnimationFinished();
    }

    /// <summary>Lets the resolver continue once the boss's death animation is done.</summary>
    private void OnBossDeathAnimationFinished()
    {
        if (resolver.Outcome == EncounterOutcome.Win)
            resolver.ReportDeathAnimationFinished();
    }

    /// <summary>Result decided: stops the timer and panic, and raises PlayerDefeated or BossDefeated.</summary>
    private void OnResolved(EncounterOutcome outcome)
    {
        // Freeze the score timer and stop panic popups right away; the menu waits for the death animation.
        // BossHealth adds the clear score before raising Died, so the time bonus is computed correctly here.
        encounterTimer.Stop();
        panicController.StopPanicSystem();

        if (outcome == EncounterOutcome.Lose)
        {
            PlayerDefeated?.Invoke();
        }
        else
        {
            RecordCarryOver();
            BossDefeated?.Invoke();
        }
    }

    /// <summary>Boss beaten: saves the next level's starting health / sanity using the difficulty's rule.</summary>
    private void RecordCarryOver()
    {
        if (carryOver == null || difficulty == null || levelCatalog == null || player == null)
            return;

        string nextLevel = levelCatalog.GetNextLevel(SceneManager.GetActiveScene().name);
        carryOver.RecordWin(nextLevel, player.Health, player.Sanity, difficulty.Rules);
    }

    /// <summary>Death sequence finished: pauses the game and raises Ended.</summary>
    private void OnEnded(EncounterOutcome outcome)
    {
        timeManager.SetPaused(true);
        Ended?.Invoke(outcome);
    }
}
