/*
 * Program:        Echoes of Guilt
 * File:           ITargetSensor.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-17
 * Description:    Interface for a sensor that detects a hostile target (sight, hearing, ...).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 */
using System;
using UnityEngine;

/// <summary>
/// Finds a target and remembers where it was last seen. A sensor only perceives; deciding what to do
/// about the target is up to its owner, which also ticks it.
/// </summary>
public interface ITargetSensor
{
    /// <summary>True while a target is detected (including the short grace time after losing sight).</summary>
    bool HasTarget { get; }
    /// <summary>The detected target, or null.</summary>
    Transform Target { get; }
    /// <summary>World point where the target was last detected.</summary>
    Vector3 LastKnownPosition { get; }

    /// <summary>Raised when a target is first detected.</summary>
    event Action<Transform> TargetAcquired;
    /// <summary>Raised when the target has been out of detection for the grace time.</summary>
    event Action TargetLost;

    /// <summary>Updates detection. Called by the owner so it follows the game's pause and time scale.</summary>
    void Tick(float deltaTime);
    /// <summary>Forgets the current target without raising events.</summary>
    void ResetSensor();
}
