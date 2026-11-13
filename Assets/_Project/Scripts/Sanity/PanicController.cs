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
    [Header("Panic Probability")]
    [SerializeField, Min(0f)]
    private float fullSanityRate = 0.01f;

    [SerializeField, Min(0f)]
    private float zeroSanityRate = 0.2f;

    [SerializeField, Min(0.1f)]
    private float cooldownDuration = 3f;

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
    }

    private void Start()
    {
        timeManager.RegisterUnscaled(this);
    }

    private void OnDisable()
    {
        StopPanicSystem();
    }

    private void OnDestroy()
    {
        if (timeManager != null)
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

    public void StartPanicSystem()
    {
        if (IsRunning)
            return;

        timer = 0f;
        phaseElapsed = 0f;
        State = PanicState.Waiting;
        IsRunning = true;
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

    private void UpdateScheduling(float deltaTime)
    {
        float rate = Mathf.Lerp(
            zeroSanityRate,
            fullSanityRate,
            sanityRatio
        );

        float probability =
            1f - Mathf.Exp(-rate * deltaTime);

        if (UnityEngine.Random.value < probability)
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

        // Buildup begins at normal gameplay speed.
        timeManager.SetScale(1f);

        StartParticles();

        OnPanicStarted?.Invoke();

        return true;
    }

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

        OnPanicResolved?.Invoke(result);

        // A listener may stop the system during this event.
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