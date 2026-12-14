/*
 * Program:        Echoes of Guilt
 * File:           PanicController.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Panic attack system: schedules attacks from sanity, slows time with particles and audio, runs
 *                 a mini-game, then restores normal speed.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-12  Luis Eduardo Orjuela Rojas  Create Sanity Feedback
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-02  Siying Li                   Add Sounds effects for player attacks, dodge, pickups, boss on hit, panic attack events
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Yu-Hsuan Chen               Expose Red Lock state for UI feedback
 *   2026-12-04  Siying Li                   Mini-game sounds: every press, wrong input, success
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 *   2026-12-05  Siying Li                   Add UI SFX and changed player charged attack sfx
 */
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

/// <summary>Stage of a panic attack.</summary>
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

/// <summary>Runs panic attacks: more often at low sanity; slows time, shows a mini-game, then restores speed.</summary>
public class PanicController : MonoBehaviour, IUnscaledFrameTick
{
    [Header("Panic Scheduling")]
    [SerializeField, Min(0.1f)]
    private float fullSanityInterval = 20f;

    [SerializeField, Min(0.1f)]
    private float zeroSanityInterval = 5f;

    [Tooltip("Random variation applied when scheduling each attack.")]
    [SerializeField, Range(0f, 0.9f)]
    private float intervalVariation = 0.15f;

    [SerializeField, Min(0.1f)]
    private float cooldownDuration = 3f;

    // GUI: screen-space particles that thicken while panic builds up and fade during recovery.
    [Header("Screen-Space Panic Particles")]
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

    [Tooltip("Gameplay speed during the challenge. Keep above zero for slow motion.")]
    [SerializeField, Range(0f, 1f)]
    private float panicScale = 0.05f;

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
    private int difficultyLevel = 1;

    private int additionalDifficulty = 0;
    private float unavoidableChange = 0f;

    [SerializeField, Min(0.1f)]
    private float unavoidableDuration = 1.5f;

    [Header("Challenges")]
    [SerializeField]
    private Transform challengeRoot;

    [SerializeField]
    private PanicChallengeType[] availableChallenges =
    {
        PanicChallengeType.Sequence
    };

    [Header("Audio")]
    [SerializeField]
    private AudioSource whisperSource;

    [SerializeField]
    private AudioSource heartbeatSource;

    [SerializeField]
    private AudioClip whisperSfx;

    [SerializeField]
    private AudioClip heartbeatSfx;

    [SerializeField, Min(0f)]
    private float whisperFadeOutStart = 5f;

    [SerializeField, Min(0f)]
    private float whisperFadeOutDuration = 1f;

    [SerializeField, Min(0f)]
    private float heartbeatFadeInDuration = 3f;

    [SerializeField, Range(0f, 1f)]
    private float heartbeatMaxVolume = 1f;

    [SerializeField]
    private AudioSource challengeSfxSource;

    [SerializeField]
    private AudioClip challengePressSfx;

    [SerializeField]
    private AudioClip challengeWrongSfx;

    [SerializeField]
    private AudioClip challengeSuccessSfx;

    [Header("Testing")]
    [SerializeField]
    private bool testChallenge;

    [Tooltip("Trigger immediately when StartPanicSystem is called.")]
    [SerializeField]
    private bool testOnAwake;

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


    // Read by PanicCountdownUI.
    public bool IsPaused =>
        timeManager != null && timeManager.IsPaused;

    public float SanityRatio => sanityRatio;

    public bool IsBuildingUp =>
        IsRunning &&
        isActiveAndEnabled &&
        State == PanicState.SlowingDown;

    public float BuildupDuration =>
        Mathf.Max(0.1f, buildupDuration);

    public float BuildupProgress =>
        IsBuildingUp
            ? Mathf.Clamp01(phaseElapsed / BuildupDuration)
            : 0f;

    public float BuildupRemaining =>
        IsBuildingUp
            ? Mathf.Max(0f, BuildupDuration - phaseElapsed)
            : 0f;

    private TimeManager timeManager;
    private IPanicChallengeFactory challengeFactory;
    private PanicChallenge activeChallenge;
    private int wrongSfxFrame = -1;
    private readonly System.Collections.Generic.List<PanicChallengeType> creatableChallenges = new();
    private bool warnedMissingTypes;

    private float sanityRatio = 1f;
    private float timer;
    private float phaseElapsed;

    private bool isUnavoidable;
    private bool particlesPausedBySystem;
    private bool audioPausedBySystem;
    private bool isRegistered;
    private float heartbeatElapsed;
    private float whisperElapsed;
    private float whisperBaseVolume = 1f;

    private float scheduledPanicDuration;
    private float panicTimeRemaining;

    public bool IsCountingDown =>
        IsRunning &&
        isActiveAndEnabled &&
        State == PanicState.Waiting &&
        scheduledPanicDuration > 0f;

    /// <summary>True from buildup to the end of the lock when this panic is a Red Lock (no mini-game).</summary>
    public bool IsUnavoidable =>
        IsRunning &&
        isUnavoidable &&
        (State == PanicState.SlowingDown || State == PanicState.Challenge);

    /// <summary>True while a Red Lock holds the player in place.</summary>
    public bool IsLocked =>
        IsRunning &&
        isActiveAndEnabled &&
        isUnavoidable &&
        State == PanicState.Challenge;

    public float LockDuration => Mathf.Max(0.1f, unavoidableDuration);

    public float LockRemaining =>
        IsLocked ? Mathf.Max(0f, timer) : 0f;

    public float LockProgress =>
        IsLocked ? Mathf.Clamp01(1f - timer / LockDuration) : 0f;

    public float PanicCountdownDuration => scheduledPanicDuration;

    public float PanicCountdownRemaining =>
        IsCountingDown ? panicTimeRemaining : 0f;

    public float PanicCountdownProgress =>
        IsCountingDown
            ? Mathf.Clamp01(
                1f - panicTimeRemaining / scheduledPanicDuration
            )
            : 0f;

    private int requestedDifficultyIncrease;
    private PanicChallengeType? requestedChallengeType;

    public bool IsForcedPanicPending { get; private set; }

    public event Action<bool> OnForcedPanicPendingChanged;

    // VContainer calls this after creation (External Code: VContainer).
    /// <summary>Receives the time manager and challenge factory.</summary>
    [Inject]
    public void Construct(
        TimeManager timeManager,
        IPanicChallengeFactory challengeFactory)
    {
        this.timeManager = timeManager;
        this.challengeFactory = challengeFactory;
    }

    /// <summary>Sets up the panic particles and remembers the whisper volume.</summary>
    private void Awake()
    {
        ConfigureParticles();

        if (whisperSource != null)
            whisperBaseVolume = whisperSource.volume;
    }

    /// <summary>Registers for unscaled ticks, or disables itself if TimeManager is missing.</summary>
    private void Start()
    {
        if (timeManager == null)
        {
            Debug.LogError(
                "PanicController: TimeManager was not injected.",
                this
            );

            enabled = false;
            return;
        }

        timeManager.RegisterUnscaled(this);
        isRegistered = true;
    }

    /// <summary>Stops any panic when disabled.</summary>
    private void OnDisable()
    {
        StopPanicSystem();
    }

    /// <summary>Unregisters from the time manager.</summary>
    private void OnDestroy()
    {
        if (isRegistered && timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    /// <summary>Keeps the buildup timing values in range.</summary>
    private void OnValidate()
    {
        buildupDuration = Mathf.Max(0.1f, buildupDuration);

        slowdownStartTime = Mathf.Clamp(
            slowdownStartTime,
            0f,
            buildupDuration
        );
    }

    /// <summary>Starts scheduling panic attacks.</summary>
    public void StartPanicSystem()
    {
        if (IsRunning)
            return;

        if (timeManager == null || challengeFactory == null)
        {
            Debug.LogError(
                "PanicController: dependencies must be injected " +
                "before starting the panic system.",
                this
            );

            return;
        }

        timer = 0f;
        phaseElapsed = 0f;
        isUnavoidable = false;
        IsRunning = true;

        ScheduleNextPanic();

        // Testing intentionally skips the countdown.
        if (testOnAwake)
            TryTriggerPanic();
    }

    /// <summary>Stops the system and restores normal speed if a panic was running.</summary>
    public void StopPanicSystem()
    {
        bool wasActive =
            State == PanicState.SlowingDown ||
            State == PanicState.Challenge ||
            State == PanicState.Restoring;

        IsRunning = false;
        timer = 0f;
        phaseElapsed = 0f;
        isUnavoidable = false;
        scheduledPanicDuration = 0f;
        panicTimeRemaining = 0f;

        State = PanicState.Waiting;
        ClearPanicRequest();
        SetForcedPanicPending(false);

        ReleaseChallenge();
        ClearParticles();
        StopWhisper();
        StopHeartbeat();

        if (wasActive)
        {
            if (timeManager != null)
                timeManager.SetScale(1f);

            OnPanicEnded?.Invoke();
        }
    }

    /// <summary>Updates the sanity ratio that controls how often panic happens.</summary>
    public void SetSanity(float current, float maximum)
    {
        sanityRatio = maximum > 0f
            ? Mathf.Clamp01(current / maximum)
            : 0f;
    }

    /// <summary>Sets the chance that a panic has no mini-game.</summary>
    public void SetUnavoidableChance(float chance)
    {
        unavoidableChance = Mathf.Clamp01(chance);
    }

    /// <summary>Advances the current panic stage in real time.</summary>
    public void UnscaledTick(float deltaTime)
    {
        if (!IsRunning ||
            !isActiveAndEnabled ||
            timeManager == null)
        {
            return;
        }

        UpdateParticlePause(timeManager.IsPaused);
        UpdateAudioPause(timeManager.IsPaused);

        if (timeManager.IsPaused)
            return;

        deltaTime = Mathf.Max(0f, deltaTime);

        UpdateWhisperFade(deltaTime);
        PlayChallengePressSfx();

        if (State == PanicState.SlowingDown ||
            State == PanicState.Challenge)
        {
            UpdateHeartbeatFade(deltaTime);
        }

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
                {
                    timer = 0f;
                    ScheduleNextPanic();
                }
                break;
        }
    }

    /// <summary>Picks the time until the next panic from sanity, with random variation.</summary>
    private void ScheduleNextPanic()
    {
        float interval = Mathf.Lerp(
            zeroSanityInterval,
            fullSanityInterval,
            sanityRatio
        );

        float variation = Mathf.Clamp(intervalVariation, 0f, 0.9f);

        float multiplier = UnityEngine.Random.Range(
            1f - variation,
            1f + variation
        );

        scheduledPanicDuration = Mathf.Max(
            0.1f,
            interval * multiplier
        );

        panicTimeRemaining = scheduledPanicDuration;
        State = PanicState.Waiting;
    }
    /// <summary>Counts down to the next panic and triggers it.</summary>
    private void UpdateScheduling(float deltaTime)
    {
        panicTimeRemaining = Mathf.Max(
            0f,
            panicTimeRemaining - deltaTime
        );

        if (panicTimeRemaining <= 0f)
            TryTriggerPanic();
    }

    /// <summary>Marks that a boss is about to force a panic, so the HUD can warn the player.</summary>
    public void SetForcedPanicPending(bool isPending)
    {
        if (IsForcedPanicPending == isPending)
            return;

        IsForcedPanicPending = isPending;
        OnForcedPanicPendingChanged?.Invoke(isPending);
    }

    /// <summary>Starts a panic now if the system is waiting; returns false otherwise.</summary>
    public bool TryTriggerPanic()
    {
        return TryStartPanic(unavoidableChance, 0, null);
    }

    /// <summary>Starts a boss-forced panic with its own unavoidable chance, difficulty and challenge type.</summary>
    public bool TryForcePanic(
        float unavoidableChance,
        int difficultyIncrease,
        PanicChallengeType? challengeType)
    {
            return TryStartPanic(unavoidableChance, difficultyIncrease, challengeType);
    }

    /// <summary>Starts a panic if the system is waiting; returns false otherwise.</summary>
    private bool TryStartPanic(
        float eventUnavoidableChance,
        int difficultyIncrease,
        PanicChallengeType? challengeType)
    {
        if (!IsRunning ||
            !isActiveAndEnabled ||
            timeManager == null ||
            timeManager.IsPaused ||
            State != PanicState.Waiting)
        {
            return false;
        }

        requestedDifficultyIncrease = Mathf.Max(0, difficultyIncrease);
        requestedChallengeType = challengeType;

        float chance = Mathf.Clamp01(eventUnavoidableChance);
        isUnavoidable = chance >= 1f || UnityEngine.Random.value < chance;

        State = PanicState.SlowingDown;
        phaseElapsed = 0f;
        panicTimeRemaining = 0f;

        timeManager.SetScale(1f);
        StartParticles();
        PlayWhisper();
        StartHeartbeat();

        OnPanicStarted?.Invoke();

        return true;
    }

    /// <summary>Clears the forced difficulty and challenge type.</summary>
    private void ClearPanicRequest()
    {
        requestedDifficultyIncrease = 0;
        requestedChallengeType = null;
    }

    /// <summary>Builds up particles and slows time, then starts the challenge.</summary>
    private void UpdateBuildup(float deltaTime)
    {
        float duration = BuildupDuration;

        phaseElapsed = Mathf.Min(
            phaseElapsed + deltaTime,
            duration
        );

        float progress = Mathf.Clamp01(
            phaseElapsed / duration
        );

        SetEmission(
            maximumEmissionRate *
            EvaluateCurve(emissionCurve, progress)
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

            timeManager.SetScale(scale);
        }

        if (progress >= 1f)
        {
            SetEmission(maximumEmissionRate);
            timeManager.SetScale(panicScale);

            BeginChallenge();
        }
    }

    /// <summary>Creates and starts a random mini-game, or waits out an unavoidable panic.</summary>
    private void BeginChallenge()
    {
        State = PanicState.Challenge;

        if (isUnavoidable)
            timer = unavoidableDuration;

        OnChallengeRequested?.Invoke(!isUnavoidable);

        // A listener may stop the system during notification.
        if (!IsRunning || State != PanicState.Challenge)
            return;

        if (isUnavoidable)
            return;

        PanicChallengeType selectedType = testChallenge
            ? testChallengeType
            : requestedChallengeType ?? GetRandomChallengeType();

        // A misconfigured type must end the panic instead of leaving the game stuck in slow motion.
        try
        {
            activeChallenge = challengeFactory.Create(
                selectedType,
                challengeRoot,
                difficultyLevel + requestedDifficultyIncrease
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"PanicController: could not create the '{selectedType}' challenge. {exception.Message}",
                this
            );

            activeChallenge = null;
        }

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
        activeChallenge.OnMistake += PlayChallengeWrongSfx;
        activeChallenge.Begin();
    }

    /// <summary>Picks a random challenge type the catalog can create.</summary>
    private PanicChallengeType GetRandomChallengeType()
    {
        if (availableChallenges == null ||
            availableChallenges.Length == 0)
        {
            return PanicChallengeType.Sequence;
        }

        // Only pick types the catalog can build, so removing a catalog entry for testing is safe.
        creatableChallenges.Clear();
        foreach (PanicChallengeType type in availableChallenges)
        {
            if (challengeFactory.CanCreate(type))
                creatableChallenges.Add(type);
            else if (!warnedMissingTypes)
                Debug.LogWarning(
                    $"PanicController: '{type}' is in Available Challenges but has no prefab in the catalog; skipping it.",
                    this
                );
        }
        warnedMissingTypes = true;

        // Nothing usable: return the first entry so BeginChallenge logs the error and resolves as a failure.
        if (creatableChallenges.Count == 0)
            return availableChallenges[0];

        int index = UnityEngine.Random.Range(
            0,
            creatableChallenges.Count
        );

        return creatableChallenges[index];
    }

    /// <summary>Resolves the current challenge as success or failure.</summary>
    public void CompleteChallenge(bool success)
    {
        if (!IsRunning ||
            timeManager == null ||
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

    /// <summary>Forwards the mini-game's result.</summary>
    private void HandleChallengeCompleted(bool success)
    {
        if (success && challengeSfxSource != null && challengeSuccessSfx != null)
            challengeSfxSource.PlayOneShot(challengeSuccessSfx);

        CompleteChallenge(success);
    }

    /// <summary>Ends the challenge, stops the heartbeat and starts recovery.</summary>
    private void Resolve(PanicResult result)
    {
        State = PanicState.Restoring;
        phaseElapsed = 0f;
        ClearPanicRequest();

        ReleaseChallenge();
        StopHeartbeat();

        OnPanicResolved?.Invoke(result);

        // A listener may stop the system during notification.
        if (!IsRunning || State != PanicState.Restoring)
            return;

        if (restoreDuration <= 0f)
            FinishRecovery();
    }

    /// <summary>Brings time scale back to normal and fades the particles out.</summary>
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

    /// <summary>Restores normal speed and starts the cooldown.</summary>
    private void FinishRecovery()
    {
        timeManager.SetScale(1f);
        SetEmission(0f);

        // Allow existing screen-space particles to finish.
        if (panicParticles != null)
        {
            panicParticles.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        particlesPausedBySystem = false;

        State = PanicState.Cooldown;
        timer = cooldownDuration;

        OnPanicEnded?.Invoke();
    }

    /// <summary>Sets the particles to loop in unscaled time with no emission.</summary>
    private void ConfigureParticles()
    {
        if (panicParticles == null)
            return;

        panicParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = panicParticles.main;
        main.useUnscaledTime = true;
        main.loop = true;
        main.playOnAwake = false;

        var emission = panicParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
    }

    /// <summary>Restarts the panic particles from zero emission.</summary>
    private void StartParticles()
    {
        particlesPausedBySystem = false;

        if (panicParticles == null)
            return;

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

    /// <summary>Stops and clears the panic particles.</summary>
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

    /// <summary>Pauses or resumes the particles with the game.</summary>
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

    /// <summary>Plays the press sound when the player presses any button during a mini-game.</summary>
    private void PlayChallengePressSfx()
    {
        if (activeChallenge == null || !activeChallenge.IsRunning ||
            challengeSfxSource == null || challengePressSfx == null)
            return;

        if (wrongSfxFrame != Time.frameCount && AnyPressThisFrame())
            challengeSfxSource.PlayOneShot(challengePressSfx);
    }

    /// <summary>Plays the wrong-answer sound in place of the press sound.</summary>
    private void PlayChallengeWrongSfx()
    {
        if (challengeSfxSource == null || challengeWrongSfx == null)
            return;

        // Replaces the press sound if it already played this frame, and stops it playing later this frame.
        wrongSfxFrame = Time.frameCount;
        challengeSfxSource.Stop();
        challengeSfxSource.PlayOneShot(challengeWrongSfx);
    }

    /// <summary>True if any keyboard, mouse or gamepad button was pressed this frame.</summary>
    private static bool AnyPressThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame)
            return true;

        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            return true;

        Gamepad gamepad = Gamepad.current;
        return gamepad != null &&
               (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame ||
                gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame ||
                gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame ||
                gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame ||
                gamepad.leftShoulder.wasPressedThisFrame || gamepad.rightShoulder.wasPressedThisFrame);
    }

    /// <summary>Plays the whisper sound from the start.</summary>
    private void PlayWhisper()
    {
        if (whisperSource == null || whisperSfx == null)
            return;

        whisperElapsed = 0f;
        whisperSource.loop = false;
        whisperSource.clip = whisperSfx;
        whisperSource.volume = whisperBaseVolume;
        whisperSource.Play();
    }

    /// <summary>Fades the whisper out after its fade start time.</summary>
    private void UpdateWhisperFade(float deltaTime)
    {
        if (whisperSource == null || !whisperSource.isPlaying)
            return;

        whisperElapsed += deltaTime;

        if (whisperElapsed < whisperFadeOutStart)
            return;

        float progress = whisperFadeOutDuration > 0f
            ? Mathf.Clamp01((whisperElapsed - whisperFadeOutStart) / whisperFadeOutDuration)
            : 1f;

        whisperSource.volume = whisperBaseVolume * (1f - progress);

        if (progress >= 1f)
            StopWhisper();
    }

    /// <summary>Stops the whisper sound.</summary>
    private void StopWhisper()
    {
        if (whisperSource != null)
            whisperSource.Stop();
    }

    /// <summary>Starts the looping heartbeat at zero volume.</summary>
    private void StartHeartbeat()
    {
        heartbeatElapsed = 0f;

        if (heartbeatSource == null || heartbeatSfx == null)
            return;

        heartbeatSource.clip = heartbeatSfx;
        heartbeatSource.loop = true;
        heartbeatSource.volume = heartbeatFadeInDuration > 0f
            ? 0f
            : heartbeatMaxVolume;
        heartbeatSource.Play();
    }

    /// <summary>Fades the heartbeat in.</summary>
    private void UpdateHeartbeatFade(float deltaTime)
    {
        if (heartbeatSource == null || !heartbeatSource.isPlaying)
            return;

        heartbeatElapsed += deltaTime;

        float progress = heartbeatFadeInDuration > 0f
            ? Mathf.Clamp01(heartbeatElapsed / heartbeatFadeInDuration)
            : 1f;

        heartbeatSource.volume = heartbeatMaxVolume * progress;
    }

    /// <summary>Stops the heartbeat sound.</summary>
    private void StopHeartbeat()
    {
        if (heartbeatSource != null)
            heartbeatSource.Stop();
    }

    /// <summary>Pauses or resumes panic audio with the game.</summary>
    private void UpdateAudioPause(bool paused)
    {
        if (paused == audioPausedBySystem)
            return;

        audioPausedBySystem = paused;

        if (paused)
        {
            if (whisperSource != null)
                whisperSource.Pause();

            if (heartbeatSource != null)
                heartbeatSource.Pause();

            return;
        }

        if (whisperSource != null)
            whisperSource.UnPause();

        if (heartbeatSource != null)
            heartbeatSource.UnPause();
    }

    /// <summary>Evaluates a curve at a clamped progress, or returns the progress if the curve is empty.</summary>
    private static float EvaluateCurve(
        AnimationCurve curve,
        float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (curve == null || curve.length == 0)
            return progress;

        return Mathf.Clamp01(curve.Evaluate(progress));
    }

    /// <summary>Unsubscribes from the active mini-game and returns it to the pool.</summary>
    private void ReleaseChallenge()
    {
        if (activeChallenge == null)
            return;

        PanicChallenge challenge = activeChallenge;
        activeChallenge = null;

        challenge.OnCompleted -= HandleChallengeCompleted;
        challenge.OnMistake -= PlayChallengeWrongSfx;
        challengeFactory.Release(challenge);
    }
}