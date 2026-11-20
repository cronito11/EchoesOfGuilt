/*
 * Program:        Echoes of Guilt
 * File:           BossState.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Base classes for boss states, including a state that ends after a set time.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin  Add boss state machine
 *   2026-11-19  Yu-Hsuan Chen  Timed states can be finished early (intro skip)
 */
using UnityEngine;

/// <summary>Base class for boss states; stores the boss context.</summary>
public abstract class BossState : IBossState
{
    protected readonly IBossContext Context;
    /// <summary>Creates the state.</summary>
    protected BossState(IBossContext context) => Context = context;
    /// <summary>Called when the state starts.</summary>
    public virtual void Enter() { }
    /// <summary>Called every frame.</summary>
    public abstract void Tick(float deltaTime);
    /// <summary>Called when the state ends.</summary>
    public virtual void Exit() { }
}

/// <summary>A state that calls Complete() after a fixed duration.</summary>
public abstract class BossTimedState : BossState
{
    private float remaining;
    private bool completed;
    /// <summary>Seconds left before the state completes.</summary>
    public float Remaining => Mathf.Max(0f, remaining);
    /// <summary>Creates the timed state.</summary>
    protected BossTimedState(IBossContext context, float duration) : base(context)
        => remaining = Mathf.Max(0f, duration);

    /// <summary>Called when the time runs out; usually switches to the next state.</summary>
    protected abstract void Complete();

    /// <summary>Counts down and calls Complete() at zero.</summary>
    public override void Tick(float deltaTime)
    {
        if (completed)
            return;
        remaining -= deltaTime;
        if (remaining <= 0f)
            Finish();
    }

    /// <summary>Ends the state now (e.g. a skipped intro); Complete() runs only once.</summary>
    public void Finish()
    {
        if (completed)
            return;
        completed = true;
        remaining = 0f;
        Complete();
    }
}
