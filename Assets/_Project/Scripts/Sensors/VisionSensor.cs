/*
 * Program:        Echoes of Guilt
 * File:           VisionSensor.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-17
 * Description:    Vision-cone sensor: sees hostile targets in range, inside its view angle and not behind obstacles.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 */
using System;
using UnityEngine;

/// <summary>
/// Looks along this object's local +X on the XY plane. A target is seen when it is within
/// <see cref="range"/>, inside the view cone, and a line to it is not blocked by the obstacle layers.
/// </summary>
public sealed class VisionSensor : MonoBehaviour, ITargetSensor
{
    private const int MaxCandidates = 8;

    [Tooltip("Only targets of a hostile faction are seen.")]
    [SerializeField] private Faction faction = Faction.Enemy;
    [Tooltip("Layers of things that can be seen (e.g. Player).")]
    [SerializeField] private LayerMask targetMask;
    [Tooltip("Layers that block sight (e.g. Ground, walls).")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField, Min(0.1f)] private float range = 8f;
    [Tooltip("Full width of the view cone in degrees.")]
    [SerializeField, Range(1f, 360f)] private float viewAngle = 90f;
    [Tooltip("Seconds between sight checks.")]
    [SerializeField, Min(0f)] private float scanInterval = 0.1f;
    [Tooltip("Seconds the target stays remembered after it leaves sight.")]
    [SerializeField, Min(0f)] private float loseSightGrace = 0.5f;

    private readonly Collider[] candidates = new Collider[MaxCandidates];
    private float scanTimer;
    private float unseenTime;
    private bool seenLastScan;

    public bool HasTarget => Target != null;
    public Transform Target { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    /// <summary>True when the target was in sight on the latest check (not only remembered).</summary>
    public bool CanSeeTarget => HasTarget && seenLastScan;
    public float Range => range;

    public event Action<Transform> TargetAcquired;
    public event Action TargetLost;

    private Vector3 Origin => transform.position;
    private Vector3 Forward => transform.right;

    /// <summary>Checks sight every scan interval and drops the target after the grace time.</summary>
    public void Tick(float deltaTime)
    {
        scanTimer -= deltaTime;
        if (scanTimer <= 0f)
        {
            scanTimer = scanInterval;
            Scan();
        }

        if (!HasTarget || seenLastScan)
            return;
        unseenTime += deltaTime;
        if (unseenTime < loseSightGrace)
            return;
        ResetSensor();
        TargetLost?.Invoke();
    }

    /// <summary>Forgets the target without raising events.</summary>
    public void ResetSensor()
    {
        Target = null;
        seenLastScan = false;
        unseenTime = 0f;
        scanTimer = 0f;
    }

    /// <summary>Checks whether a world point is in range, inside the cone and in clear sight.</summary>
    public bool CanSee(Vector3 point)
    {
        var toPoint = point - Origin;
        toPoint.z = 0f;
        if (toPoint.sqrMagnitude > range * range)
            return false;
        if (Vector2.Angle(Forward, toPoint) > viewAngle * 0.5f)
            return false;
        return !Physics.Linecast(Origin, point, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Finds the nearest visible hostile target and updates the remembered one.</summary>
    private void Scan()
    {
        var count = Physics.OverlapSphereNonAlloc(Origin, range, candidates, targetMask,
            QueryTriggerInteraction.Ignore);

        Transform best = null;
        var bestPoint = Vector3.zero;
        var bestSqr = float.MaxValue;
        for (var i = 0; i < count; i++)
        {
            var target = candidates[i].GetComponentInParent<IDamageable>();
            if (target == null || !FactionRules.IsHostile(faction, target.Faction))
                continue;
            var point = candidates[i].bounds.center;
            if (!CanSee(point))
                continue;
            var sqr = (point - Origin).sqrMagnitude;
            if (sqr >= bestSqr)
                continue;
            bestSqr = sqr;
            best = ((Component)target).transform;
            bestPoint = point;
        }

        seenLastScan = best != null;
        if (!seenLastScan)
            return;

        unseenTime = 0f;
        LastKnownPosition = bestPoint;
        var isNew = Target != best;
        Target = best;
        if (isNew)
            TargetAcquired?.Invoke(best);
    }

    /// <summary>Draws the view cone (yellow, red while a target is seen).</summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = CanSeeTarget ? Color.red : Color.yellow;
        var half = viewAngle * 0.5f;
        var baseAngle = PlanarFacing.AngleOf(Forward);
        const int segments = 16;
        var previous = Origin + Direction(baseAngle - half) * range;
        Gizmos.DrawLine(Origin, previous);
        for (var i = 1; i <= segments; i++)
        {
            var next = Origin + Direction(baseAngle - half + viewAngle * i / segments) * range;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        Gizmos.DrawLine(Origin, previous);

        if (HasTarget)
            Gizmos.DrawLine(Origin, LastKnownPosition);
    }

    /// <summary>Unit direction on the XY plane for an angle in degrees.</summary>
    private static Vector3 Direction(float degrees)
    {
        var radians = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f);
    }
}
