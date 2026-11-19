/*
 * Program:        Echoes of Guilt
 * File:           IEyeSentinelContext.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    What the Eye Sentinel's states can use: data, sensor, patrol, laser, facing, state changes.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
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

    /// <summary>Turns the eye toward a world point at the data's turn speed.</summary>
    void FaceTowards(Vector3 point, float deltaTime);
    /// <summary>Turns the eye back to the facing it had at the start, at the data's turn speed.</summary>
    void FaceRest(float deltaTime);
    /// <summary>Drifts the eye sideways (keeping its height) toward a point, within its patrol range.</summary>
    void ChaseTowards(Vector3 point, float deltaTime);
    /// <summary>Queues a state change for the next tick.</summary>
    void ChangeState(IEyeSentinelState next);
}
