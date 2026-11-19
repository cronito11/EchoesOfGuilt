/*
 * Program:        Echoes of Guilt
 * File:           IEyeSentinelContext.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    What the Eye Sentinel's states can use: data, sensor, patrol, laser, facing, state changes.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 *   2026-11-19  Yu-Hsuan Chen  Add the entry move
 */
using UnityEngine;

/// <summary>A state of the Eye Sentinel.</summary>
public interface IEyeSentinelState : IState { }

/// <summary>Gives the Eye Sentinel's states access to its parts without knowing the MonoBehaviour.</summary>
public interface IEyeSentinelContext
{
    EyeSentinelData Data { get; }
    ITargetSensor Sensor { get; }
    WaypointPatrol Patrol { get; }
    LaserBeam Laser { get; }
    /// <summary>True from the moment the aim locks until the beam stops (drives the attack animation).</summary>
    bool IsAttacking { get; set; }
    /// <summary>True while the eye is stunned by a hit.</summary>
    bool IsStunned { get; set; }
    /// <summary>True while the eye moves to its entry point after activation.</summary>
    bool IsEntering { get; set; }
    /// <summary>True while the eye plays its wake-up taunt.</summary>
    bool IsWaking { get; set; }
    /// <summary>The transform that actually moves (the patrol's body, or the eye itself).</summary>
    Transform MovedBody { get; }
    /// <summary>Where the eye moves to when activated; null = wakes in place.</summary>
    Transform EntryPoint { get; }

    /// <summary>Turns the eye toward a world point at the data's turn speed.</summary>
    void FaceTowards(Vector3 point, float deltaTime);
    /// <summary>Turns the eye back to the facing it had at the start, at the data's turn speed.</summary>
    void FaceRest(float deltaTime);
    /// <summary>Drifts the eye sideways (keeping its height) toward a point, within its patrol range.</summary>
    void ChaseTowards(Vector3 point, float deltaTime);
    /// <summary>Raises the wake-up event (starts the wake-up animation).</summary>
    void NotifyWoke();
    /// <summary>Queues a state change for the next tick.</summary>
    void ChangeState(IEyeSentinelState next);
}
