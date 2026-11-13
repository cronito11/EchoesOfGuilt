/*
 * Program:        Echoes of Guilt
 * File:           PanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Base class for panic mini-games: countdown in real time, pause handling and pooling.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using System;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager.
using VContainer;

/// <summary>Base class for panic mini-games: real-time countdown, pause handling and pooling.</summary>
public abstract class PanicChallenge :
    MonoBehaviour,
    IPanicChallenge,
    IPoolable,
    IUnscaledFrameTick
{
    public event Action<bool> OnCompleted;
    public event Action<float> OnTimeChanged;

    public bool IsRunning { get; private set; }
    public float RemainingTime { get; private set; }

    protected TimeManager TimeManager { get; private set; }

    protected bool CanAcceptInput =>
        IsRunning &&
        isActiveAndEnabled &&
        !TimeManager.IsPaused;

    private float duration = 5f;
    private bool isRegistered;

    // VContainer calls this after the pool creates the challenge.
    /// <summary>Receives the TimeManager.</summary>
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

    /// <summary>Cancels the challenge if its UI is disabled.</summary>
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

    /// <summary>Sets the time limit; only allowed while not running.</summary>
    public void Configure(float duration)
    {
        if (IsRunning)
        {
            throw new InvalidOperationException(
                "Cannot configure a running challenge."
            );
        }

        if (duration <= 0f)
            throw new ArgumentOutOfRangeException(nameof(duration));

        this.duration = duration;
    }

    /// <summary>Starts the countdown and calls OnBegin() for the subclass.</summary>
    public void Begin()
    {
        if (IsRunning || !isActiveAndEnabled)
            return;

        RemainingTime = duration;
        IsRunning = true;

        OnBegin();
        OnTimeChanged?.Invoke(RemainingTime);
    }

    /// <summary>Counts down in real time and fails the challenge when the time runs out.</summary>
    public void UnscaledTick(float deltaTime)
    {
        if (!CanAcceptInput)
            return;

        RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
        OnTimeChanged?.Invoke(RemainingTime);

        // A listener could cancel the challenge during notification.
        if (IsRunning && RemainingTime <= 0f)
            Complete(false);
    }

    /// <summary>Stops the challenge without a result.</summary>
    public void Cancel()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();
    }

    /// <summary>Ends the challenge and raises OnCompleted.</summary>
    protected void Complete(bool success)
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        OnStopped();

        OnCompleted?.Invoke(success);
    }

    /// <summary>Resets the challenge when taken from the pool.</summary>
    public void OnSpawned()
    {
        Cancel();
        RemainingTime = 0f;
    }

    /// <summary>Cancels, clears event listeners and resets when returned to the pool.</summary>
    public void OnDespawned()
    {
        Cancel();

        // Remove listeners from the previous use.
        OnCompleted = null;
        OnTimeChanged = null;

        OnReset();
    }

    /// <summary>Called when the challenge starts; subclasses set up their UI here.</summary>
    protected abstract void OnBegin();

    /// <summary>Called when the challenge stops for any reason; subclasses clean up here.</summary>
    protected virtual void OnStopped() { }

    /// <summary>Called when returned to the pool; subclasses reset their state here.</summary>
    protected virtual void OnReset() { }
}