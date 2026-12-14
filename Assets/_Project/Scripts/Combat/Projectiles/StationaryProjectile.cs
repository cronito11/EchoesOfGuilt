/*
 * Program:        Echoes of Guilt
 * File:           StationaryProjectile.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-11-18
 * Description:    Projectile that stays where it was spawned (area strikes such as chains and shadow columns).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add stationary hazards for Level2 boss attacks
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-11-18  Chiayi Lin     Add charging VFX and Boss2 GraspingShadows and RestrictingChains VFX
 */
/// <summary>Projectile that never moves and damages whatever overlaps it until its lifetime ends.</summary>
public sealed class StationaryProjectile : ProjectileBase
{
    /// <summary>Does nothing; the hazard stays in place.</summary>
    protected override void Move(float deltaTime)
    {
    }

    /// <summary>Area strikes stay (with their effects) until their lifetime ends, even after hitting the player.</summary>
    protected override bool DespawnWhenPenetrationRunsOut => false;
}
