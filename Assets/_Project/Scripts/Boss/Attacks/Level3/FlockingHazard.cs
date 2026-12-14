/*
 * Program:        Echoes of Guilt
 * File:           FlockingHazard.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-05
 * Description:    Pooled projectile that waits in its flock, then steers toward the player using separation,
 *                 alignment and cohesion.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-05  Luis Eduardo Orjuela Rojas  Add folk attack
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>One pooled projectile that steers with the other members of its flock.</summary>
public sealed class FlockingHazard : ProjectileBase, IPhysicsTick
{
    [SerializeField, Min(0.1f)] private float acceleration = 9f;
    [SerializeField, Min(0.1f)] private float neighborRadius = 2f;
    [SerializeField, Min(0.1f)] private float separationRadius = 0.7f;
    [SerializeField, Min(0f)] private float separationWeight = 2f;
    [SerializeField, Min(0f)] private float alignmentWeight = 0.5f;
    [SerializeField, Min(0f)] private float cohesionWeight = 0.6f;
    [SerializeField] private Vector2 playerAimOffset = new(0f, 0.8f);

    [Tooltip("Rotation offset in degrees for artwork that does not face local +X.")]
    [SerializeField] private float facingAngleOffset;

    private List<FlockingHazard> flock;
    private Transform target;
    private Vector2 velocity;
    private bool isStaged;
    private readonly List<Collider> stagedColliders = new();

    /// <summary>Launches the projectile on its own, outside any flock.</summary>
    public override void Launch(ProjectileAttackData data, Faction caster)
    {
        LeaveFlock();
        Release();
        base.Launch(data, caster);
        velocity = ((Vector2)transform.right).normalized * Speed;
    }

    /// <summary>Joins a flock and waits with colliders off, facing the player until released.</summary>
    public void StageInFlock(List<FlockingHazard> members, Transform player, Vector2 launchDirection)
    {
        LeaveFlock();
        flock = members;
        target = player;
        if (launchDirection.sqrMagnitude > 0f)
            velocity = launchDirection.normalized * Speed;

        flock.Add(this);
        isStaged = true;
        foreach (var hitCollider in GetComponentsInChildren<Collider>())
        {
            if (!hitCollider.enabled)
                continue;

            stagedColliders.Add(hitCollider);
            hitCollider.enabled = false;
        }
    }

    /// <summary>Re-enables the colliders so the projectile can start moving.</summary>
    public void Release()
    {
        foreach (var hitCollider in stagedColliders)
        {
            if (hitCollider != null)
                hitCollider.enabled = true;
        }

        stagedColliders.Clear();
        isStaged = false;
    }

    /// <summary>Faces the player while staged, otherwise moves normally.</summary>
    // The pool registers this projectile through IPhysicsTick.
    void IPhysicsTick.FixedTick(float fixedDeltaTime)
    {
        if (isStaged)
        {
            if (target != null && target.gameObject.activeInHierarchy)
            {
                Vector2 aimPoint = (Vector2)target.position + playerAimOffset;
                FaceDirection(aimPoint - (Vector2)body.position);
            }

            return;
        }

        base.FixedTick(fixedDeltaTime);
    }

    /// <summary>Steers toward the player with separation, alignment and cohesion from nearby members.</summary>
    protected override void Move(float deltaTime)
    {
        Vector3 bodyPosition = body.position;
        Vector2 position = bodyPosition;
        Vector2 desiredDirection = velocity.normalized;
        if (target != null && target.gameObject.activeInHierarchy)
        {
            Vector2 targetPosition = (Vector2)target.position + playerAimOffset;
            desiredDirection = (targetPosition - position).normalized;
        }

        Vector2 separation = Vector2.zero;
        Vector2 alignment = Vector2.zero;
        Vector2 center = Vector2.zero;
        int neighborCount = 0;

        if (flock != null)
        {
            float neighborRadiusSquared = neighborRadius * neighborRadius;
            float separationRadiusSquared = separationRadius * separationRadius;

            foreach (var member in flock)
            {
                if (member == this || member == null || !member.isActiveAndEnabled)
                    continue;

                Vector2 neighborPosition = member.body.position;
                Vector2 offset = neighborPosition - position;
                float distanceSquared = offset.sqrMagnitude;
                if (distanceSquared > neighborRadiusSquared)
                    continue;

                neighborCount++;
                center += neighborPosition;
                alignment += member.velocity;
                if (distanceSquared > 0.0001f && distanceSquared < separationRadiusSquared)
                    separation -= offset / distanceSquared;
            }
        }

        if (neighborCount > 0)
        {
            Vector2 cohesion = center / neighborCount - position;
            desiredDirection += separation.normalized * separationWeight;
            desiredDirection += alignment.normalized * alignmentWeight;
            desiredDirection += cohesion.normalized * cohesionWeight;
        }

        Vector2 desiredVelocity = desiredDirection.normalized * Speed;
        velocity = Vector2.MoveTowards(velocity, desiredVelocity, acceleration * deltaTime);
        body.MovePosition(bodyPosition + (Vector3)(velocity * deltaTime));

        FaceDirection(velocity);
    }

    /// <summary>Rotates the body to face a direction.</summary>
    private void FaceDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.000001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        body.MoveRotation(Quaternion.Euler(0f, 0f, angle + facingAngleOffset));
    }

    /// <summary>Leaves the flock when returned to the pool.</summary>
    private void OnDisable()
    {
        LeaveFlock();
    }

    /// <summary>Removes this member from its flock and clears the target.</summary>
    private void LeaveFlock()
    {
        flock?.Remove(this);
        flock = null;
        target = null;
    }
}
