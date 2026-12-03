using System;
using UnityEngine;
using VContainer;

public enum PanicState
{
    Waiting,
    SlowingDown,
    Challenge,
    Restoring,
    Cooldown
}

public enum PanicResult
{
    Success,
    Failure,
    Unavoidable
}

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

    public float PanicCountdownDuration => scheduledPanicDuration;

    public float PanicCountdownRemaining =>
        IsCountingDown ? panicTimeRemaining : 0f;

    public float PanicCountdownProgress =>
        IsCountingDown
            ? Mathf.Clamp01(
                1f - panicTimeRemaining / scheduledPanicDuration
            )
            : 0f;

    [Inject]
    public void Construct(
        TimeManager timeManager,
        IPanicChallengeFactory challengeFactory)
    {
        this.timeManager = timeManager;
        this.challengeFactory = challengeFactory;
    }

    private void Awake()
    {
        ConfigureParticles();

        if (whisperSource != null)
            whisperBaseVolume = whisperSource.volume;
    }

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

    private void OnDisable()
    {
        StopPanicSystem();
    }

    private void OnDestroy()
    {
        if (isRegistered && timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    private void OnValidate()
    {
        buildupDuration = Mathf.Max(0.1f, buildupDuration);

        slowdownStartTime = Mathf.Clamp(
            slowdownStartTime,
            0f,
            buildupDuration
        );
    }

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

    public void SetSanity(float current, float maximum)
    {
        sanityRatio = maximum > 0f
            ? Mathf.Clamp01(current / maximum)
            : 0f;
    }

    public void SetUnavoidableChance(float chance)
    {
        unavoidableChance = Mathf.Clamp01(chance);
    }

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
    private void UpdateScheduling(float deltaTime)
    {
        panicTimeRemaining = Mathf.Max(
            0f,
            panicTimeRemaining - deltaTime
        );

        if (panicTimeRemaining <= 0f)
            TryTriggerPanic();
    }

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
        panicTimeRemaining = 0f;

        timeManager.SetScale(1f);
        StartParticles();
        PlayWhisper();
        StartHeartbeat();

        OnPanicStarted?.Invoke();

        return true;
    }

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
            : GetRandomChallengeType();

        activeChallenge = challengeFactory.Create(
            selectedType,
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

    private void HandleChallengeCompleted(bool success)
    {
        CompleteChallenge(success);
    }

    private void Resolve(PanicResult result)
    {
        State = PanicState.Restoring;
        phaseElapsed = 0f;

        ReleaseChallenge();
        StopHeartbeat();

        OnPanicResolved?.Invoke(result);

        // A listener may stop the system during notification.
        if (!IsRunning || State != PanicState.Restoring)
            return;

        if (restoreDuration <= 0f)
            FinishRecovery();
    }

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

    private void SetEmission(float rate)
    {
        if (panicParticles == null)
            return;

        var emission = panicParticles.emission;
        emission.rateOverTime = Mathf.Max(0f, rate);
    }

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

    private void StopWhisper()
    {
        if (whisperSource != null)
            whisperSource.Stop();
    }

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

    private void StopHeartbeat()
    {
        if (heartbeatSource != null)
            heartbeatSource.Stop();
    }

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

    private static float EvaluateCurve(
        AnimationCurve curve,
        float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (curve == null || curve.length == 0)
            return progress;

        return Mathf.Clamp01(curve.Evaluate(progress));
    }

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