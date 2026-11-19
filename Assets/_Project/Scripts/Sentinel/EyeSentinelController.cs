/*
 * Program:        Echoes of Guilt
 * File:           EyeSentinelController.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-19
 * Description:    Eye Sentinel brain: runs its state machine and ticks its sensor, patrol and laser.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 *   2026-11-19  Yu-Hsuan Chen  Move to an entry point when activated
 *   2026-11-19  Chiayi Lin     Fade the laser out when the encounter ends
 */
using System;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager and the encounter events.
using VContainer;

/// <summary>
/// A patrolling eye that fires a laser when it sees the player. It does not know about any boss:
/// something else (e.g. <see cref="SentinelPhaseActivator"/>) calls <see cref="Activate"/>.
/// It goes dormant for good when the player or the boss is defeated. It can't die: a player hit stuns it.
/// Add this GameObject to the scene's MainScope "Auto Inject Game Objects" list.
/// </summary>
public sealed class EyeSentinelController : MonoBehaviour, IEyeSentinelContext, IFrameTick, IDamageable
{
    [SerializeField] private EyeSentinelData data;
    [SerializeField] private VisionSensor sensor;
    [Tooltip("Optional. Without it the eye stays in place while watching.")]
    [SerializeField] private WaypointPatrol patrol;
    [SerializeField] private LaserBeam laser;
    [Tooltip("Object turned toward the player. Empty = this object. The sensor should be on it or a child.")]
    [SerializeField] private Transform body;
    [Tooltip("Where the eye moves to when activated (walk-forward animation), before waking up. Empty = wakes in place.")]
    [SerializeField] private Transform entryPoint;
    [Tooltip("Start awake instead of waiting for Activate().")]
    [SerializeField] private bool startActive;
    [SerializeField] private string currentStatusDebug;

    private readonly StateMachine<IEyeSentinelState> stateMachine = new();
    private TimeManager timeManager;
    private IEncounterEvents encounterEvents;
    private bool awake;
    private bool encounterOver;
    private Quaternion restRotation;
    private bool stunned;
    private float stunImmunityTimer;

    private Transform Body => body != null ? body : transform;

    public EyeSentinelData Data => data;
    public ITargetSensor Sensor => sensor;
    public WaypointPatrol Patrol => patrol;
    public LaserBeam Laser => laser;
    /// <summary>True while the eye is active (not dormant).</summary>
    public bool IsAwake => awake;
    /// <summary>True while moving to the entry point after activation.</summary>
    public bool IsEntering { get; set; }
    /// <summary>True while playing the wake-up taunt.</summary>
    public bool IsWaking { get; set; }
    /// <summary>Where the eye moves to when activated; null = wakes in place.</summary>
    public Transform EntryPoint => entryPoint;
    /// <summary>True from the aim lock until the beam stops.</summary>
    public bool IsAttacking { get; set; }
    /// <summary>True while stunned by a hit. Starts the post-stun immunity when it ends.</summary>
    public bool IsStunned
    {
        get => stunned;
        set
        {
            if (stunned && !value && data != null)
                stunImmunityTimer = data.stunImmunity;
            stunned = value;
        }
    }
    /// <summary>The transform that actually moves (the patrol's body, or this object).</summary>
    public Transform MovedBody => patrol != null ? patrol.MovedBody : transform;
    /// <summary>Raised when the eye wakes up (drives the wake-up animation).</summary>
    public event Action Woke;

    /// <summary>Hit by the player's shots.</summary>
    public Faction Faction => Faction.Enemy;
    /// <summary>Only an awake, un-stunned eye reacts to hits.</summary>
    public bool IsInvulnerable => !awake || IsEntering || stunned || stunImmunityTimer > 0f;

    // VContainer calls this after creation.
    /// <summary>Receives the services the eye needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IEncounterEvents encounterEvents)
    {
        this.timeManager = timeManager;
        this.encounterEvents = encounterEvents;
    }

    /// <summary>Validates setup, subscribes to events and starts dormant or patrolling.</summary>
    private void Start()
    {
        if (data == null || sensor == null || laser == null)
            throw new InvalidOperationException($"{nameof(EyeSentinelController)} requires data, a sensor and a laser.");
        if (timeManager == null || encounterEvents == null)
            throw new InvalidOperationException(
                $"{nameof(EyeSentinelController)} was not injected; add it to MainScope's Auto Inject Game Objects.");
        restRotation = Body.rotation;
        encounterEvents.PlayerDefeated += OnEncounterOver;
        encounterEvents.BossDefeated += OnEncounterOver;
        timeManager.RegisterFrame(this);
        stateMachine.ChangeState(new EyeDormantState(this));
        if (startActive)
            Activate();
    }

    /// <summary>Unsubscribes from events and the tick manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null) timeManager.UnregisterFrame(this);
        if (encounterEvents == null) return;
        encounterEvents.PlayerDefeated -= OnEncounterOver;
        encounterEvents.BossDefeated -= OnEncounterOver;
    }

    /// <summary>Wakes the eye up and starts patrolling. Ignored once the encounter is over.</summary>
    public void Activate()
    {
        if (awake || encounterOver) return;
        awake = true;
        // The state is only entered on the next tick; set its flag now so the Animator never sees
        // "awake but neither entering nor waking" and skips straight to locomotion.
        IsEntering = entryPoint != null;
        IsWaking = entryPoint == null;
        stateMachine.ChangeState(entryPoint != null ? new EyeEnterState(this) : new EyeWakeState(this));
    }

    /// <summary>Raises <see cref="Woke"/> (called when the wake-up taunt starts).</summary>
    public void NotifyWoke() => Woke?.Invoke();

    /// <summary>Puts the eye to sleep and turns the laser off.</summary>
    public void Deactivate()
    {
        if (!awake) return;
        awake = false;
        stateMachine.ChangeState(new EyeDormantState(this));
    }

    /// <summary>Ticks sight (while awake), the current state and the laser.</summary>
    public void Tick(float deltaTime)
    {
        if (stunImmunityTimer > 0f)
            stunImmunityTimer -= deltaTime;
        if (awake)
            sensor.Tick(deltaTime);
        stateMachine.Tick(deltaTime);
        laser.Tick(deltaTime);
        currentStatusDebug = stateMachine.Current?.GetType().Name;
    }

    /// <summary>Turns the eye toward a world point.</summary>
    public void FaceTowards(Vector3 point, float deltaTime)
    {
        PlanarFacing.RotateTowards(Body, point - Body.position, data.turnSpeed, deltaTime);
    }

    /// <summary>Turns the eye back to the facing it had at the start.</summary>
    public void FaceRest(float deltaTime)
    {
        Body.rotation = data.turnSpeed <= 0f
            ? restRotation
            : Quaternion.RotateTowards(Body.rotation, restRotation, data.turnSpeed * deltaTime);
    }

    /// <summary>Drifts sideways toward the point's X at the chase speed, staying inside the patrol route.</summary>
    public void ChaseTowards(Vector3 point, float deltaTime)
    {
        if (data.chaseSpeed <= 0f)
            return;
        var mover = patrol != null ? patrol.MovedBody : transform;
        var targetX = point.x;
        if (patrol != null && patrol.TryGetRangeX(out var minX, out var maxX))
            targetX = Mathf.Clamp(targetX, minX, maxX);

        var position = mover.position;
        if (Mathf.Abs(targetX - position.x) <= data.chaseDeadZone)
            return;
        position.x = Mathf.MoveTowards(position.x, targetX, data.chaseSpeed * deltaTime);
        mover.position = position;
    }

    /// <summary>A player hit doesn't hurt the eye; it stuns it (see <see cref="EyeStunnedState"/>).</summary>
    public void TakeDamage(float amount)
    {
        if (amount <= 0f || IsInvulnerable)
            return;
        stunned = true; // block further hits this frame; the state confirms it on Enter
        laser.Stop();
        ChangeState(new EyeStunnedState(this));
    }

    /// <summary>Queues a state change; ignored while dormant so a late change cannot wake the eye.</summary>
    public void ChangeState(IEyeSentinelState next)
    {
        if (awake)
            stateMachine.ChangeState(next);
    }

    /// <summary>Stops the eye for good when the player or the boss is defeated.</summary>
    private void OnEncounterOver()
    {
        encounterOver = true;
        Deactivate();
        // Stop hurting at once (the dormant state is only entered on the next tick), but fade the beam out.
        laser.FadeOut();
    }
}
