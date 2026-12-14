/*
 * Program:        Echoes of Guilt
 * File:           PanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-05
 * Description:    Base class for panic mini-games: real-time countdown, pause handling, completion events and
 *                 pooling.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 *   2026-12-05  Siying Li                   Add UI SFX and changed player charged attack sfx
 */
using System;
using UnityEngine;
using VContainer;

/// <summary>Base class for panic mini-games: real-time countdown, pause handling, completion and pooling.</summary>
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

    // VContainer calls this after creation (External Code: VContainer).
    /// <summary>Receives the time manager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager)
    {
        TimeManager = timeManager;
    }

    /// <summary>Registers for unscaled ticks.</summary>
    protected virtual void Start()
    {
        TimeManager.RegisterUnscaled(this);
        isRegistered = true;
    }

    /// <summary>Cancels the challenge when disabled.</summary>
    protected virtual void OnDisable()
    {
        Cancel();
    }

    /// <summary>Unregisters from the time manager.</summary>
    protected virtual void OnDestroy()
    {
        if (isRegistered && TimeManager != null)
            TimeManager.UnregisterUnscaled(this);
    }

    /// <summary>Sets the time limit before the challenge starts.</summary>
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

    /// <summary>Starts the countdown and the mini-game.</summary>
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

    /// <summary>Counts down in real time and calls OnTimeout at zero.</summary>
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

    /// <summary>Fails the challenge by default when time runs out.</summary>
    protected virtual void OnTimeout()
    {
        Complete(false);
    }

    /// <summary>Stops the challenge without reporting a result.</summary>
    public void Cancel()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();
    }

    /// <summary>Stops the challenge and reports success or failure.</summary>
    protected void Complete(bool success)
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();

        OnCompleted?.Invoke(success);
    }

    /// <summary>Makes sure a reused instance starts stopped.</summary>
    public void OnSpawned()
    {
        Cancel();
        RemainingTime = 0f;
    }

    /// <summary>Stops the challenge, clears listeners and resets it before going back to the pool.</summary>
    public void OnDespawned()
    {
        Cancel();

        OnCompleted = null;
        OnTimeChanged = null;
        OnMistake = null;

        OnReset();
    }

    /// <summary>Notifies listeners about a mistake.</summary>
    protected void ReportMistake() => OnMistake?.Invoke();

    /// <summary>Called when the challenge starts.</summary>
    protected abstract void OnBegin();
    /// <summary>Called when the challenge stops for any reason.</summary>
    protected virtual void OnStopped() { }
    /// <summary>Called when the instance is returned to the pool.</summary>
    protected virtual void OnReset() { }
}