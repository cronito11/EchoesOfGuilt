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
    [Header("Scheduling")]
    [SerializeField, Min(0.1f)] private float fullSanityInterval = 20f;
    [SerializeField, Min(0.1f)] private float zeroSanityInterval = 5f;
    [SerializeField, Min(0.1f)] private float cooldownDuration = 3f;

    [Header("Time Transition")]
    [SerializeField, Range(0.001f, 1f)]
    private float panicScale = 0.05f;

    [SerializeField, Min(0f)] private float slowdownDuration = 0.3f;
    [SerializeField, Min(0f)] private float restoreDuration = 0.4f;

    [Header("Unavoidable Events")]
    [SerializeField, Range(0f, 1f)]
    private float unavoidableChance = 0.05f;

    [SerializeField, Min(0.1f)]
    private float unavoidableDuration = 1.5f;

    public event Action OnPanicStarted;

    // True: show a minigame. False: show the red lock.
    public event Action<bool> OnChallengeRequested;

    public event Action<PanicResult> OnPanicResolved;
    public event Action OnPanicEnded;

    [Header("Available Challenges")]
    [SerializeField]
    private PanicChallengeType[] availableChallenges = {PanicChallengeType.Sequence};

    public PanicState State { get; private set; } = PanicState.Waiting;
    public bool IsRunning { get; private set; }

    private TimeManager timeManager;

    private float sanityRatio = 1f;
    private float timer;
    private float schedulingProgress;

    private bool isUnavoidable;

    //Pannic challenge 
    private IPanicChallengeFactory challengeFactory;
    private PanicChallenge activeChallenge;

    [Header("Panic Probability")]
    [SerializeField, Min(0f)]
    private float fullSanityRate = 0.01f;

    [SerializeField, Min(0f)]
    private float zeroSanityRate = 0.2f;

    [SerializeField]
    private Transform challengeRoot;


    #region Test_Challenge
    [SerializeField]
    private PanicChallengeType testChallengeType =
    PanicChallengeType.Sequence;
    [SerializeField] private bool testChallenge = false;

    [SerializeField, Min(0.1f)]
    private float challengeDuration = 10f;

    private void StartChallenge()
    {
        activeChallenge = challengeFactory.Create(
            testChallengeType,
            challengeDuration,
            challengeRoot
        );

        activeChallenge.OnCompleted += HandleChallengeCompleted;
        activeChallenge.Begin();
    }
    #endregion

    [Inject]
    public void Construct(TimeManager timeManager, IPanicChallengeFactory challengeFactory)
    {
        this.timeManager = timeManager;
        this.challengeFactory = challengeFactory;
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

    public void StartPanicSystem()
    {
        if (IsRunning)
            return;

        schedulingProgress = 0f;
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
        schedulingProgress = 0f;
        State = PanicState.Waiting;

        ReleaseChallenge();

        if (wasActive)
        {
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
            timeManager.IsPaused)
        {
            return;
        }

        switch (State)
        {
            case PanicState.Waiting:
                UpdateScheduling(deltaTime);
                break;

            case PanicState.SlowingDown:
                timer -= deltaTime;

                if (timer <= 0f)
                    BeginChallenge();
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
                timer -= deltaTime;

                if (timer <= 0f)
                {
                    State = PanicState.Cooldown;
                    timer = cooldownDuration;
                    OnPanicEnded?.Invoke();
                }
                break;

            case PanicState.Cooldown:
                timer -= deltaTime;

                if (timer <= 0f)
                {
                    schedulingProgress = 0f;
                    State = PanicState.Waiting;
                }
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

        float probability = 1f - Mathf.Exp(-rate * deltaTime);

        if (UnityEngine.Random.value < probability)
            TryTriggerPanic();
    }

    public bool TryTriggerPanic()
    {
        if (!IsRunning ||
            !isActiveAndEnabled ||
            timeManager.IsPaused ||
            State != PanicState.Waiting)
        {
            return false;
        }

        isUnavoidable = UnityEngine.Random.value < unavoidableChance;

        State = PanicState.SlowingDown;
        timer = slowdownDuration;

        timeManager.SetScale(panicScale, slowdownDuration);
        OnPanicStarted?.Invoke();

        return true;
    }

    private void BeginChallenge()
    {
        State = PanicState.Challenge;

        if (isUnavoidable)
            timer = unavoidableDuration;

        OnChallengeRequested?.Invoke(!isUnavoidable);

        // A listener could stop panic during the notification.
        if (!IsRunning || State != PanicState.Challenge)
            return;

        // Unavoidable events show the lock without spawning a minigame.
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

        activeChallenge.OnCompleted += HandleChallengeCompleted;
        activeChallenge.Begin();
    }

    private PanicChallengeType GetRandomChallengeType()
    {
        if (availableChallenges == null || availableChallenges.Length == 0)
            return PanicChallengeType.Sequence;

        int index = UnityEngine.Random.Range(0, availableChallenges.Length);
        return availableChallenges[index];
    }

    public void CompleteChallenge(bool success)
    {
        Debug.Log($"Panic resolved with result: {success}");

        if (!IsRunning ||
            timeManager.IsPaused ||
            State != PanicState.Challenge ||
            isUnavoidable)
        {
            return;
        }

        Resolve(success ? PanicResult.Success : PanicResult.Failure);
    }

    private void Resolve(PanicResult result)
    {
        State = PanicState.Restoring;
        timer = restoreDuration;

        ReleaseChallenge();

        timeManager.SetScale(1f, restoreDuration);
        OnPanicResolved?.Invoke(result);
        Debug.Log($"Panic resolved with result: {result}");
    }

    private void HandleChallengeCompleted(bool success)
    {
        CompleteChallenge(success);
    }

    private void StartSequenceChallenge()
    {
        activeChallenge = challengeFactory.Create(
            PanicChallengeType.Sequence,
            duration: 5f,
            parent: challengeRoot
        );

        activeChallenge.OnCompleted += HandleChallengeCompleted;

        // Connect the UI to this instance before Begin().
        activeChallenge.Begin();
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