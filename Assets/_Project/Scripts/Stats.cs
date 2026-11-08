using System;
using UnityEngine;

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
    public float Gravity;
    public float FallGravityMultiplier;
    public float MaxFallSpeed;

    //dashing
    public float DashSpeed;
    public float DashDuration;
    public float DashCooldown;

    //Sanity
    [Min(0f)]
    public float sanityReward;
}
