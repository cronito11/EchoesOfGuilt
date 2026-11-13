/*
 * Program:        Echoes of Guilt
 * File:           PanicController.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-12
 * Description:    Panic attack system: random triggers by sanity, slow-motion buildup, mini-game and recovery.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-12  Luis Eduardo Orjuela Rojas  Create Sanity Feedback
 */
using System;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager and the challenge factory.
using VContainer;

/// <summary>Steps of a panic attack.</summary>
public enum PanicState
{
    Waiting,
    SlowingDown,
    Challenge,
    Restoring,
    Cooldown
}

/// <summary>How a panic attack ended.</summary>
public enum PanicResult
{
    Success,
    Failure,
    Unavoidable
}

/// <summary>Runs panic attacks: more often at low sanity; slows time and shows a mini-game.</summary>
public class PanicController : MonoBehaviour, IUnscaledFrameTick
{
    [Header("Panic Probability")]
    [SerializeField, Min(0f)]
    private float fullSanityRate = 0.01f;

    [SerializeField, Min(0f)]
    private float zeroSanityRate = 0.2f;

    [SerializeField, Min(0.1f)]
    private float cooldownDuration = 3f;

    // GUI: screen-space particles that build up during a panic to show the character losing control.
    [Header("Panic Particles")]
    [SerializeField]
    private ParticleSystem panicParticles;

    [SerializeField, Min(0f)]
    private float maximumEmissionRate = 100f;

    [SerializeField]
    private AnimationCurve emissionCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Panic Buildup")]
    [SerializeField, Min(0.1f)]
    private float buildupDuration = 3f;

    [SerializeField, Min(0f)]
    private float slowdownStartTime = 2f;

    [SerializeField, Range(0f, 1f)]
    private float panicScale = 0f;

    [SerializeField]
    private AnimationCurve slowdownCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Recovery")]
    [SerializeField, Min(0f)]
    private float restoreDuration = 0.4f;

    [SerializeField]
    private AnimationCurve restoreCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Unavoidable Events")]
    [SerializeField, Range(0f, 1f)]
    private float unavoidableChance = 0.05f;

    [SerializeField, Min(0.1f)]
    private float unavoidableDuration = 1.5f;

    // GUI: mini-game prefabs are created under this panel on the HUD canvas.
    [Header("Challenges")]
    [SerializeField]
    private Transform challengeRoot;

    [SerializeField, Min(0.1f)]
    private float challengeDuration = 10f;

    [SerializeField]
    private PanicChallengeType[] availableChallenges =
    {
        PanicChallengeType.Sequence
    };

    [Header("Testing")]
    [SerializeField]
    private bool testChallenge;

    [SerializeField]
    private PanicChallengeType testChallengeType =
        PanicChallengeType.Sequence;

    public event Action OnPanicStarted;

    // True: show a minigame. False: show the red lock.
    public event Action<bool> OnChallengeRequested;

    public event Action<PanicResult> OnPanicResolved;
    public event Action OnPanicEnded;

    public PanicState State { get; private set; } =
        PanicState.Waiting;

    public bool IsRunning { get; private set; }

    private TimeManager timeManager;
    private IPanicChallengeFactory challengeFactory;
    private PanicChallenge activeChallenge;

    private float sanityRatio = 1f;
    private float timer;
    private float phaseElapsed;

    private bool isUnavoidable;
    private bool particlesPausedBySystem;

    // VContainer calls this after creation.
    /// <summary>Receives the services this controller needs.</summary>
    [Inject]
    public void Construct(
        TimeManager timeManager,
        IPanicChallengeFactory challengeFactory)
    {
        this.timeManager = timeManager;
        this.challengeFactory = challengeFactory;
    }

    /// <summary>Sets up the particle system.</summary>
    private void Awake()
    {
        ConfigureParticles();
    }

    /// <summary>Registers for unscaled ticks (panic must run while time is slowed).</summary>
    private void Start()
    {
        timeManager.RegisterUnscaled(this);
    }

    /// <summary>Stops any panic when disabled.</summary>
    private void OnDisable()
    {
        StopPanicSystem();
    }

    /// <summary>Unregisters from the time manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    /// <summary>Keeps the slowdown start inside the buildup time when values change in the Inspector.</summary>
    private void OnValidate()
    {
        buildupDuration = Mathf.Max(0.1f, buildupDuration);

        slowdownStartTime = Mathf.Clamp(
            slowdownStartTime,
            0f,
            buildupDuration
        );
    }

    /// <summary>Sets the particles to unscaled time and looping, with no emission at start.</summary>
    private void ConfigureParticles()
    {
        if (panicParticles == null)
            return;

        var main = panicParticles.main;
        main.useUnscaledTime = true;
        main.loop = true;
        main.playOnAwake = false;

        var emission = panicParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        panicParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }

    /// <summary>Starts the panic system (waits for random triggers).</summary>
    public void StartPanicSystem()
    {
        if (IsRunning)
            return;

        timer = 0f;
        phaseElapsed = 0f;
        State = PanicState.Waiting;
        IsRunning = true;
    }

    /// <summary>Stops the panic system and restores normal speed if a panic was running.</summary>
    public void StopPanicSystem()
    {
        bool wasActive =
            State == PanicState.SlowingDown ||
            State == PanicState.Challenge ||
            State == PanicState.Restoring;

        IsRunning = false;
        timer = 0f;
        phaseElapsed = 0f;
        State = PanicState.Waiting;

        ReleaseChallenge();
        ClearParticles();

        if (wasActive)
        {
            if (timeManager != null)
                timeManager.SetScale(1f);

            OnPanicEnded?.Invoke();
        }
    }

    /// <summary>Updates the sanity used for the panic chance.</summary>
    public void SetSanity(float current, float maximum)
    {
        sanityRatio = maximum > 0f
            ? Mathf.Clamp01(current / maximum)
            : 0f;
    }

    /// <summary>Sets the chance of unavoidable panics.</summary>
    public void SetUnavoidableChance(float chance)
    {
        unavoidableChance = Mathf.Clamp01(chance);
    }

    /// <summary>Runs the current panic step each frame; does nothing while paused.</summary>
    public void UnscaledTick(float deltaTime)
    {
        if (!IsRunning || !isActiveAndEnabled)
            return;

        UpdateParticlePause(timeManager.IsPaused);

        if (timeManager.IsPaused)
            return;

        deltaTime = Mathf.Max(0f, deltaTime);

        switch (State)
        {
            case PanicState.Waiting:
                UpdateScheduling(deltaTime);
                break;

            case PanicState.SlowingDown:
                UpdateBuildup(deltaTime);
                break;

            case PanicState.Challenge:
                if (isUnavoidable)
                {
                    timer -= deltaTime;

                    if (timer <= 0f)
                        Resolve(PanicResult.Unavoidable);
                }
                break;

            case PanicState.Restoring:
                UpdateRecovery(deltaTime);
                break;

            case PanicState.Cooldown:
                timer -= deltaTime;

                if (timer <= 0f)
                    State = PanicState.Waiting;
                break;
        }
    }

    /// <summary>Rolls for a random panic this frame based on sanity.</summary>
    private void UpdateScheduling(float deltaTime)
    {
        float rate = Mathf.Lerp(
            zeroSanityRate,
            fullSanityRate,
            sanityRatio
        );

        // Converts a per-second rate into a per-frame chance that does not depend on frame rate.
        float probability =
            1f - Mathf.Exp(-rate * deltaTime);

        if (UnityEngine.Random.value < probability)
            TryTriggerPanic();
    }

    /// <summary>Starts a panic now if possible.</summary>
    public bool TryTriggerPanic()
    {
        if (!IsRunning ||
            !isActiveAndEnabled ||
            timeManager == null ||
            timeManager.IsPaused ||
            State != PanicState.Waiting)
        {
            return false;
        }

        isUnavoidable =
            UnityEngine.Random.value < unavoidableChance;

        State = PanicState.SlowingDown;
        phaseElapsed = 0f;

        // Buildup begins at normal gameplay speed.
        timeManager.SetScale(1f);

        StartParticles();

        OnPanicStarted?.Invoke();

        return true;
    }

    /// <summary>Increases particles and slows time during the buildup, then starts the mini-game.</summary>
    private void UpdateBuildup(float deltaTime)
    {
        phaseElapsed += deltaTime;

        float duration = Mathf.Max(0.1f, buildupDuration);

        float buildupProgress = Mathf.Clamp01(
            phaseElapsed / duration
        );

        SetEmission(
            maximumEmissionRate *
            EvaluateCurve(emissionCurve, buildupProgress)
        );

        float slowdownStart = Mathf.Clamp(
            slowdownStartTime,
            0f,
            duration
        );

        if (phaseElapsed >= slowdownStart)
        {
            float slowdownLength = duration - slowdownStart;

            float slowdownProgress = slowdownLength > 0f
                ? Mathf.Clamp01(
                    (phaseElapsed - slowdownStart) /
                    slowdownLength
                )
                : 1f;

            float scale = Mathf.Lerp(
                1f,
                panicScale,
                EvaluateCurve(
                    slowdownCurve,
                    slowdownProgress
                )
            );

            // Immediate assignment; this controller performs
            // the interpolation using unscaled time.
            timeManager.SetScale(scale);
        }

        if (buildupProgress >= 1f)
        {
            SetEmission(maximumEmissionRate);
            timeManager.SetScale(panicScale);

            BeginChallenge();
        }
    }

    /// <summary>Shows a mini-game (or the red lock for unavoidable panics).</summary>
    private void BeginChallenge()
    {
        State = PanicState.Challenge;

        if (isUnavoidable)
            timer = unavoidableDuration;

        OnChallengeRequested?.Invoke(!isUnavoidable);

        // A listener may stop panic during this event.
        if (!IsRunning || State != PanicState.Challenge)
            return;

        if (isUnavoidable)
            return;

        PanicChallengeType selectedType = testChallenge
            ? testChallengeType
            : GetRandomChallengeType();

        activeChallenge = challengeFactory.Create(
            selectedType,
            challengeDuration,
            challengeRoot
        );

        if (activeChallenge == null)
        {
            Debug.LogError(
                "PanicController: challenge creation failed.",
                this
            );

            Resolve(PanicResult.Failure);
            return;
        }

        activeChallenge.OnCompleted += HandleChallengeCompleted;
        activeChallenge.Begin();
    }

    /// <summary>Picks a random allowed mini-game type.</summary>
    private PanicChallengeType GetRandomChallengeType()
    {
        if (availableChallenges == null ||
            availableChallenges.Length == 0)
        {
            return PanicChallengeType.Sequence;
        }

        int index = UnityEngine.Random.Range(
            0,
            availableChallenges.Length
        );

        return availableChallenges[index];
    }

    /// <summary>Resolves the panic with the mini-game result.</summary>
    public void CompleteChallenge(bool success)
    {
        if (!IsRunning ||
            timeManager.IsPaused ||
            State != PanicState.Challenge ||
            isUnavoidable)
        {
            return;
        }

        Resolve(
            success
                ? PanicResult.Success
                : PanicResult.Failure
        );
    }

    /// <summary>Handles the mini-game's completion event.</summary>
    private void HandleChallengeCompleted(bool success)
    {
        CompleteChallenge(success);
    }

    /// <summary>Removes the mini-game, reports the result and starts the recovery.</summary>
    private void Resolve(PanicResult result)
    {
        State = PanicState.Restoring;
        phaseElapsed = 0f;

        ReleaseChallenge();

        OnPanicResolved?.Invoke(result);

        // A listener may stop the system during this event.
        if (!IsRunning || State != PanicState.Restoring)
            return;

        if (restoreDuration <= 0f)
            FinishRecovery();
    }

    /// <summary>Brings time scale back up and particles down over restoreDuration.</summary>
    private void UpdateRecovery(float deltaTime)
    {
        phaseElapsed += deltaTime;

        float progress = restoreDuration > 0f
            ? Mathf.Clamp01(phaseElapsed / restoreDuration)
            : 1f;

        float easedProgress = EvaluateCurve(
            restoreCurve,
            progress
        );

        timeManager.SetScale(
            Mathf.Lerp(panicScale, 1f, easedProgress)
        );

        SetEmission(
            Mathf.Lerp(
                maximumEmissionRate,
                0f,
                easedProgress
            )
        );

        if (progress >= 1f)
            FinishRecovery();
    }

    /// <summary>Restores normal speed, stops particles and starts the cooldown.</summary>
    private void FinishRecovery()
    {
        timeManager.SetScale(1f);
        SetEmission(0f);

        // Existing particles finish their lifetime naturally.
        if (panicParticles != null)
        {
            panicParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        State = PanicState.Cooldown;
        timer = cooldownDuration;

        OnPanicEnded?.Invoke();
    }

    /// <summary>Clears and starts the panic particles.</summary>
    private void StartParticles()
    {
        if (panicParticles == null)
            return;

        particlesPausedBySystem = false;

        panicParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        SetEmission(0f);
        panicParticles.Play(true);
    }

    /// <summary>Sets the particle emission rate.</summary>
    private void SetEmission(float rate)
    {
        if (panicParticles == null)
            return;

        var emission = panicParticles.emission;
        emission.rateOverTime = Mathf.Max(0f, rate);
    }

    /// <summary>Stops and clears all panic particles.</summary>
    private void ClearParticles()
    {
        particlesPausedBySystem = false;

        if (panicParticles == null)
            return;

        SetEmission(0f);

        panicParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );
    }

    /// <summary>Pauses the particles while the game is paused and resumes them after.</summary>
    private void UpdateParticlePause(bool paused)
    {
        if (panicParticles == null)
            return;

        if (paused)
        {
            if (!particlesPausedBySystem &&
                panicParticles.isPlaying)
            {
                panicParticles.Pause(true);
                particlesPausedBySystem = true;
            }

            return;
        }

        if (particlesPausedBySystem)
        {
            panicParticles.Play(true);
            particlesPausedBySystem = false;
        }
    }

    /// <summary>Evaluates a curve safely, falling back to linear.</summary>
    private static float EvaluateCurve(
        AnimationCurve curve,
        float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (curve == null || curve.length == 0)
            return progress;

        return Mathf.Clamp01(curve.Evaluate(progress));
    }

    /// <summary>Unhooks and releases the active mini-game.</summary>
    private void ReleaseChallenge()
    {
        if (activeChallenge == null)
            return;

        PanicChallenge challenge = activeChallenge;
        activeChallenge = null;

        challenge.OnCompleted -= HandleChallengeCompleted;
        challengeFactory.Release(challenge);
    }
}