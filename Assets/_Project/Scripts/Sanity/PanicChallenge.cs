using System;
using UnityEngine;
using VContainer;

public abstract class PanicChallenge :
    MonoBehaviour,
    IPanicChallenge,
    IPoolable,
    IUnscaledFrameTick
{
    public event Action<bool> OnCompleted;
    public event Action<float> OnTimeChanged;
    public event Action OnMistake;

    public bool IsRunning { get; private set; }
    public float RemainingTime { get; private set; }
    public float Duration => duration;

    protected TimeManager TimeManager { get; private set; }

    protected bool CanAcceptInput =>
        IsRunning &&
        isActiveAndEnabled &&
        TimeManager != null &&
        !TimeManager.IsPaused;

    private float duration = 5f;
    private bool isRegistered;

    [Inject]
    public void Construct(TimeManager timeManager)
    {
        TimeManager = timeManager;
    }

    protected virtual void Start()
    {
        TimeManager.RegisterUnscaled(this);
        isRegistered = true;
    }

    protected virtual void OnDisable()
    {
        Cancel();
    }

    protected virtual void OnDestroy()
    {
        if (isRegistered && TimeManager != null)
            TimeManager.UnregisterUnscaled(this);
    }

    public void Configure(float duration)
    {
        if (IsRunning)
        {
            throw new InvalidOperationException(
                "Cannot configure a running challenge."
            );
        }

        if (duration <= 0f ||
            float.IsNaN(duration) ||
            float.IsInfinity(duration))
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        this.duration = duration;
    }

    public void Begin()
    {
        if (IsRunning || !isActiveAndEnabled)
            return;

        RemainingTime = duration;
        IsRunning = true;

        OnBegin();

        if (IsRunning)
            OnTimeChanged?.Invoke(RemainingTime);
    }

    public virtual void UnscaledTick(float deltaTime)
    {
        if (!CanAcceptInput)
            return;

        RemainingTime = Mathf.Max(
            0f,
            RemainingTime - Mathf.Max(0f, deltaTime)
        );

        OnTimeChanged?.Invoke(RemainingTime);

        if (IsRunning && RemainingTime <= 0f)
            OnTimeout();
    }

    protected virtual void OnTimeout()
    {
        Complete(false);
    }

    public void Cancel()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();
    }

    protected void Complete(bool success)
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();

        OnCompleted?.Invoke(success);
    }

    public void OnSpawned()
    {
        Cancel();
        RemainingTime = 0f;
    }

    public void OnDespawned()
    {
        Cancel();

        OnCompleted = null;
        OnTimeChanged = null;
        OnMistake = null;

        OnReset();
    }

    protected void ReportMistake() => OnMistake?.Invoke();

    protected abstract void OnBegin();
    protected virtual void OnStopped() { }
    protected virtual void OnReset() { }
}