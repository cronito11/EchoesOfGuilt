/*
 * Program:        Echoes of Guilt
 * File:           StationaryProjectile.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-16
 * Description:    Projectile that stays where it was spawned (area strikes such as chains and shadow columns).
 * External Code:  None
 *
 * Revision History:
 *   2026-11-16  Yu-Hsuan Chen  Add stationary hazards for Level2 boss attacks
 */
/// <summary>
/// A projectile that never moves: it damages whatever overlaps it until its lifetime ends.
/// Keeps all of <see cref="ProjectileBase"/>'s damage, sanity damage, faction and one-hit-per-target rules.
/// </summary>
public sealed class StationaryProjectile : ProjectileBase
{
    /// <summary>Does nothing; the hazard stays in place.</summary>
    protected override void Move(float deltaTime)
    {
    }

    /// <summary>Area strikes stay (with their effects) until their lifetime ends, even after hitting the player.</summary>
    protected override bool DespawnWhenPenetrationRunsOut => false;
}
