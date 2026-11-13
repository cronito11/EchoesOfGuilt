using System;

public sealed class EncounterResolver
{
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

    public void ReportPlayerDied(bool waitForAnimation, DeathSequenceTiming deathTiming)
        => Resolve(EncounterOutcome.Lose, waitForAnimation, deathTiming);

    public void ReportBossDied(bool waitForAnimation, DeathSequenceTiming deathTiming)
        => Resolve(EncounterOutcome.Win, waitForAnimation, deathTiming);

    public void ReportDeathAnimationFinished()
    {
        if (phase == Phase.Resolving)
            animationDone = true;
    }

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

    private void End()
    {
        if (phase == Phase.Ended)
            return;
        phase = Phase.Ended;
        Ended?.Invoke(Outcome);
    }
}
