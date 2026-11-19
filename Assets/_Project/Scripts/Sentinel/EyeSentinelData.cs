/*
 * Program:        Echoes of Guilt
 * File:           EyeSentinelData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    ScriptableObject holding the Eye Sentinel's attack timings and laser values.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 *   2026-11-19  Yu-Hsuan Chen  Add the entry move speed
 */
using UnityEngine;

/// <summary>
/// How the eye attacks once it sees the player. Sight (VisionSensor) and route (WaypointPatrol) are set
/// on their own components, so they can be reused by other enemies.
/// </summary>
[CreateAssetMenu(menuName = "Game/Sentinel/Eye Sentinel Data")]
public sealed class EyeSentinelData : ScriptableObject
{
    [Tooltip("Degrees per second the eye turns toward the player (0 = instant).")]
    [Min(0f)] public float turnSpeed = 180f;
    [Tooltip("While patrolling, turn back to the facing set in the scene (e.g. looking down). " +
             "Turn off WaypointPatrol's Face Movement when this is on.")]
    public bool returnToRestFacing = true;

    [Header("Attack timings")]
    [Tooltip("Seconds the aiming line shows before the laser fires.")]
    [Min(0f)] public float chargeDuration = 1f;
    [Tooltip("Part of the charge that follows the player; after it the aim is locked so the player can dodge.")]
    [Range(0f, 1f)] public float trackRatio = 0.7f;
    [Tooltip("Seconds the laser fires.")]
    [Min(0.05f)] public float fireDuration = 0.6f;
    [Tooltip("Seconds of rest after firing.")]
    [Min(0f)] public float cooldownDuration = 1.5f;
    [Tooltip("Cancel the charge if the player leaves sight before the aim locks.")]
    public bool cancelChargeWhenLost = true;

    [Header("Chase")]
    [Tooltip("Units per second the eye drifts sideways toward a point above the player while aiming. 0 = stay put.")]
    [Min(0f)] public float chaseSpeed = 1.5f;
    [Tooltip("Horizontal distance from the player at which the eye stops drifting (avoids jitter).")]
    [Min(0f)] public float chaseDeadZone = 0.2f;

    [Header("Wake & stun")]
    [Tooltip("Units per second the eye moves to its entry point when activated (if the controller has one).")]
    [Min(0f)] public float entrySpeed = 2f;
    [Tooltip("Seconds the eye stays still playing its wake-up taunt before it starts patrolling.")]
    [Min(0f)] public float wakeDuration = 1.5f;
    [Tooltip("Seconds the eye is stunned (no sight, no laser) after the player hits it.")]
    [Min(0f)] public float stunDuration = 2.5f;
    [Tooltip("Seconds after a stun ends during which hits are ignored, so it can't be stun-locked.")]
    [Min(0f)] public float stunImmunity = 1f;

    [Header("Laser")]
    public LaserSettings laser = LaserSettings.Default;

    /// <summary>Seconds of the charge during which the aim follows the player.</summary>
    public float TrackDuration => chargeDuration * trackRatio;
}
