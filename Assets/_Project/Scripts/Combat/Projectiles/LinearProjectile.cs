/*
 * Program:        Echoes of Guilt
 * File:           LinearProjectile.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-07
 * Description:    Projectile that flies in a straight line.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin     Add attack
 *   2026-11-06  Yu-Hsuan Chen  Add Level1Scene and use ObjectPool for pickup
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 */
using UnityEngine;

/// <summary>Projectile that moves straight along its right (+X) axis at constant speed.</summary>
public sealed class LinearProjectile : ProjectileBase
{
    /// <summary>Moves the rigidbody forward.</summary>
    protected override void Move(float deltaTime)
    {
        body.MovePosition(body.position + transform.right * Speed * deltaTime);
    }
}
