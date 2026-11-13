using System;
using UnityEngine.SceneManagement;
using VContainer.Unity;

public sealed class EncounterFlow : IEncounterEvents, IStartable, IFrameTick, IDisposable
{
    private readonly PlayerController player;
    private readonly PlayerAnimator playerAnimator;
    private readonly BossHealth boss;
    private readonly BossAnimator bossAnimator;
    private readonly TimeManager timeManager;
    private readonly EncounterTimer encounterTimer;
    private readonly PanicController panicController;
    private readonly LevelCatalog levelCatalog;
    private readonly EncounterResolver resolver = new();

    public event Action PlayerDefeated;
    public event Action BossDefeated;
    public event Action<EncounterOutcome> Ended;

    public bool IsResolved => resolver.IsResolved;
    public bool IsEnded => resolver.IsEnded;

    public EncounterFlow(PlayerController player, BossHealth boss, TimeManager timeManager,
        EncounterTimer encounterTimer, PanicController panicController, LevelCatalog levelCatalog)
    {
        this.levelCatalog = levelCatalog;
        this.player = player;
        this.boss = boss;
        this.timeManager = timeManager;
        this.encounterTimer = encounterTimer;
        this.panicController = panicController;
        playerAnimator = player != null ? player.GetComponent<PlayerAnimator>() : null;
        bossAnimator = boss != null ? boss.GetComponent<BossAnimator>() : null;
    }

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
    }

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

        if (timeManager != null)
            timeManager.UnregisterFrame(this);
    }

    public void Tick(float deltaTime) => resolver.Tick(deltaTime);

    private void OnPlayerDied()
    {
        var hasAnimator = playerAnimator != null && playerAnimator.HasAnimator;
        var timing = playerAnimator != null ? playerAnimator.DeathTiming : DeathSequenceTiming.Default;
        resolver.ReportPlayerDied(hasAnimator, timing);
    }

    private void OnBossDied()
    {
        var hasAnimator = bossAnimator != null && bossAnimator.HasAnimator;
        var timing = levelCatalog != null
            ? levelCatalog.GetBossDeathTiming(SceneManager.GetActiveScene().name)
            : DeathSequenceTiming.Default;
        resolver.ReportBossDied(hasAnimator, timing);
    }

    private void OnPlayerDeathAnimationFinished()
    {
        if (resolver.Outcome == EncounterOutcome.Lose)
            resolver.ReportDeathAnimationFinished();
    }

    private void OnBossDeathAnimationFinished()
    {
        if (resolver.Outcome == EncounterOutcome.Win)
            resolver.ReportDeathAnimationFinished();
    }

    private void OnResolved(EncounterOutcome outcome)
    {
        // Freeze the score timer and stop panic popups right away; the menu waits for the death animation.
        // BossHealth adds the clear score before raising Died, so the time bonus is computed correctly here.
        encounterTimer.Stop();
        panicController.StopPanicSystem();

        if (outcome == EncounterOutcome.Lose)
            PlayerDefeated?.Invoke();
        else
            BossDefeated?.Invoke();
    }

    private void OnEnded(EncounterOutcome outcome)
    {
        timeManager.SetPaused(true);
        Ended?.Invoke(outcome);
    }
}
