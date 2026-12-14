/*
 * Program:        Echoes of Guilt
 * File:           Stats.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-30
 * Description:    Serializable struct with all tunable player stats.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-11-01  Ernest Kukurudziak          jump
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-16  Yu-Hsuan Chen               Add dash invulnerability toggle
 *   2026-11-18  Yu-Hsuan Chen               Implement Level2 Boss and eye logic
 *   2026-11-30  Yu-Hsuan Chen               Add coyote time
 */
using System;
using UnityEngine;

/// <summary>All tunable player values: health, sanity, movement, jump, dash and rewards.</summary>
[Serializable]
public struct Stats
{
    public float MaxHealth;
    public float MaxSanity;

    public float AttackDamage;
    public float SanityDrainPerSecond;
    public float HealthRecoveryPerSecond;
    public float InvulnerabilityDuration;


    //movement
    public float MoveSpeed;
    public float GroundAcceleration;
    public float GroundDeceleration;
    public float AirAcceleration;
    public float AirDeceleration;

    //jumping
    public float JumpForce;
    public float JumpBufferTime;//press jump slightly before landing and it will still work
    public float CoyoteTime;//jump still works for a moment after walking off a ledge
    public float Gravity;
    public float FallGravityMultiplier;
    public float MaxFallSpeed;

    //dashing
    public float DashSpeed;
    public float DashDuration;
    public float DashCooldown;
    [Tooltip("The player cannot be hit while dashing (lets the player dash through the Level2 shield wall).")]
    public bool DashGrantsInvulnerability;

    //Sanity
    [Min(0f)]
    public float sanityReward;
}
