/*
 * Program:        Echoes of Guilt
 * File:           EyeSentinelStates.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Eye Sentinel states: Dormant, Enter, Wake, Patrol, Charge, Fire, Cooldown, Stunned.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 *   2026-11-19  Yu-Hsuan Chen  Add the entry move before the wake-up
 *   2026-11-19  Chiayi Lin     Fade the laser out when going dormant
 */
using UnityEngine;

/// <summary>Base class for Eye Sentinel states.</summary>
public abstract class EyeSentinelState : IEyeSentinelState
{
    protected readonly IEyeSentinelContext Context;
    /// <summary>Stores the context.</summary>
    protected EyeSentinelState(IEyeSentinelContext context) => Context = context;
    /// <summary>Called when the state starts.</summary>
    public virtual void Enter() { }
    /// <summary>Called every tick.</summary>
    public virtual void Tick(float deltaTime) { }
    /// <summary>Called when the state ends.</summary>
    public virtual void Exit() { }
}

/// <summary>A state that ends after a set time.</summary>
public abstract class EyeSentinelTimedState : EyeSentinelState
{
    private readonly float duration;
    private bool left;
    protected float Elapsed { get; private set; }
    /// <summary>Stores the context and duration.</summary>
    protected EyeSentinelTimedState(IEyeSentinelContext context, float duration) : base(context) =>
        this.duration = duration;
    /// <summary>Counts time and calls <see cref="Complete"/> when it runs out.</summary>
    public override void Tick(float deltaTime)
    {
        if (left)
            return;
        Elapsed += deltaTime;
        OnTick(deltaTime);
        if (!left && Elapsed >= duration)
            Complete();
    }
    /// <summary>Leaves early; the timer will not call <see cref="Complete"/> afterwards.</summary>
    protected void Leave(IEyeSentinelState next)
    {
        left = true;
        Context.ChangeState(next);
    }
    /// <summary>Per-tick work before the time check.</summary>
    protected virtual void OnTick(float deltaTime) { }
    /// <summary>Called once the time is up.</summary>
    protected abstract void Complete();
}

/// <summary>Asleep: no sight, no movement, no laser. Used before activation and after the encounter ends.</summary>
public sealed class EyeDormantState : EyeSentinelState
{
    /// <summary>Creates the state.</summary>
    public EyeDormantState(IEyeSentinelContext context) : base(context) { }
    /// <summary>Fades the laser out and forgets the target.</summary>
    public override void Enter()
    {
        Context.Laser.FadeOut();
        Context.Sensor.ResetSensor();
        Context.IsAttacking = false;
        Context.IsStunned = false;
        Context.IsEntering = false;
        Context.IsWaking = false;
    }
}

/// <summary>Just activated: moves to the entry point (walk-forward animation), then wakes up.</summary>
public sealed class EyeEnterState : EyeSentinelState
{
    private const float ArriveDistance = 0.02f;

    /// <summary>Creates the state.</summary>
    public EyeEnterState(IEyeSentinelContext context) : base(context) { }
    /// <summary>Starts the walk with no sight or laser.</summary>
    public override void Enter()
    {
        Context.Laser.Stop();
        Context.Sensor.ResetSensor();
        Context.IsEntering = true;
    }
    /// <summary>Moves toward the entry point; wakes up on arrival.</summary>
    public override void Tick(float deltaTime)
    {
        var body = Context.MovedBody;
        var target = Context.EntryPoint != null ? Context.EntryPoint.position : body.position;
        var speed = Context.Data.entrySpeed;
        body.position = speed > 0f ? Vector3.MoveTowards(body.position, target, speed * deltaTime) : target;
        if ((body.position - target).sqrMagnitude <= ArriveDistance * ArriveDistance)
            Context.ChangeState(new EyeWakeState(Context));
    }
    /// <summary>Ends the walk.</summary>
    public override void Exit() => Context.IsEntering = false;
}

/// <summary>Just woken up: stays still for the wake-up taunt, then starts patrolling.</summary>
public sealed class EyeWakeState : EyeSentinelTimedState
{
    /// <summary>Creates the state.</summary>
    public EyeWakeState(IEyeSentinelContext context) : base(context, context.Data.wakeDuration) { }
    /// <summary>Starts the wake-up taunt.</summary>
    public override void Enter()
    {
        Context.IsWaking = true;
        Context.NotifyWoke();
    }
    /// <summary>Ends the taunt.</summary>
    public override void Exit() => Context.IsWaking = false;
    /// <summary>Starts patrolling.</summary>
    protected override void Complete() => Context.ChangeState(new EyePatrolState(Context));
}

/// <summary>Hit by the player: no sight and no laser for a while, then back to patrolling.</summary>
public sealed class EyeStunnedState : EyeSentinelTimedState
{
    /// <summary>Creates the state.</summary>
    public EyeStunnedState(IEyeSentinelContext context) : base(context, context.Data.stunDuration) { }
    /// <summary>Cancels any attack and forgets the target.</summary>
    public override void Enter()
    {
        Context.Laser.Stop();
        Context.Sensor.ResetSensor();
        Context.IsAttacking = false;
        Context.IsStunned = true;
    }
    /// <summary>Resumes patrolling.</summary>
    protected override void Complete() => Context.ChangeState(new EyePatrolState(Context));
    /// <summary>Clears the stun flag.</summary>
    public override void Exit() => Context.IsStunned = false;
}

/// <summary>Walks the route until the player is seen.</summary>
public sealed class EyePatrolState : EyeSentinelState
{
    /// <summary>Creates the state.</summary>
    public EyePatrolState(IEyeSentinelContext context) : base(context) { }
    /// <summary>Makes sure the laser is off.</summary>
    public override void Enter()
    {
        Context.Laser.Stop();
        Context.IsAttacking = false;
    }
    /// <summary>Starts charging when a target is seen, otherwise keeps patrolling.</summary>
    public override void Tick(float deltaTime)
    {
        if (Context.Sensor.HasTarget)
        {
            Context.ChangeState(new EyeChargeState(Context));
            return;
        }
        if (Context.Data.returnToRestFacing)
            Context.FaceRest(deltaTime);
        if (Context.Patrol != null)
            Context.Patrol.Tick(deltaTime);
    }
}

/// <summary>Stops, shows the aiming line and follows the player, then locks the aim and fires.</summary>
public sealed class EyeChargeState : EyeSentinelTimedState
{
    /// <summary>Creates the state.</summary>
    public EyeChargeState(IEyeSentinelContext context) : base(context, context.Data.chargeDuration) { }
    /// <summary>Shows the aiming line toward the target.</summary>
    public override void Enter()
    {
        Context.Laser.BeginCharge(Context.Data.laser);
        Context.Laser.AimAt(Context.Sensor.LastKnownPosition);
    }
    /// <summary>Follows the target until the aim locks; may cancel if the target is lost first.</summary>
    protected override void OnTick(float deltaTime)
    {
        if (Elapsed > Context.Data.TrackDuration)
        {
            Context.IsAttacking = true; // locked: the player can now dodge; the attack animation starts
            return;
        }
        if (!Context.Sensor.HasTarget && Context.Data.cancelChargeWhenLost)
        {
            Leave(new EyePatrolState(Context));
            return;
        }
        var aim = Context.Sensor.LastKnownPosition;
        Context.ChaseTowards(aim, deltaTime);
        Context.FaceTowards(aim, deltaTime);
        Context.Laser.AimAt(aim);
    }
    /// <summary>Fires the laser.</summary>
    protected override void Complete() => Context.ChangeState(new EyeFireState(Context));
}

/// <summary>Fires the locked laser for a while.</summary>
public sealed class EyeFireState : EyeSentinelTimedState
{
    /// <summary>Creates the state.</summary>
    public EyeFireState(IEyeSentinelContext context) : base(context, context.Data.fireDuration) { }
    /// <summary>Starts the damaging beam.</summary>
    public override void Enter() => Context.Laser.Fire();
    /// <summary>Rests after firing.</summary>
    protected override void Complete() => Context.ChangeState(new EyeCooldownState(Context));
    /// <summary>Turns the beam off, unless it is already fading out (the encounter ended mid-shot).</summary>
    public override void Exit()
    {
        if (!Context.Laser.IsFading)
            Context.Laser.Stop();
        Context.IsAttacking = false;
    }
}

/// <summary>Rests, then attacks again if the player is still seen, or goes back to patrolling.</summary>
public sealed class EyeCooldownState : EyeSentinelTimedState
{
    /// <summary>Creates the state.</summary>
    public EyeCooldownState(IEyeSentinelContext context) : base(context, context.Data.cooldownDuration) { }
    /// <summary>Keeps looking at the target while resting.</summary>
    protected override void OnTick(float deltaTime)
    {
        if (!Context.Sensor.HasTarget)
            return;
        Context.ChaseTowards(Context.Sensor.LastKnownPosition, deltaTime);
        Context.FaceTowards(Context.Sensor.LastKnownPosition, deltaTime);
    }
    /// <summary>Charges again or returns to patrol.</summary>
    protected override void Complete()
    {
        if (Context.Sensor.HasTarget)
            Context.ChangeState(new EyeChargeState(Context));
        else
            Context.ChangeState(new EyePatrolState(Context));
    }
}
