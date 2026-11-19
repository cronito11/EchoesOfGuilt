/*
 * Program:        Echoes of Guilt
 * File:           WaypointPatrol.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Reusable movement that walks an object between waypoints, looping or ping-ponging.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-17  Yu-Hsuan Chen  Add Eye Sentinel
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel chase
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 */
using UnityEngine;

/// <summary>
/// Moves an object between waypoints. Only handles movement and facing; it is ticked by its owner,
/// which decides when patrolling happens. Waypoint positions are read once on Awake, so the waypoint
/// objects may be children of the moving object.
/// </summary>
public sealed class WaypointPatrol : MonoBehaviour
{
    /// <summary>What happens after the last waypoint.</summary>
    public enum PatrolMode
    {
        Loop,
        PingPong
    }

    [Tooltip("Object that moves. Empty = this object.")]
    [SerializeField] private Transform body;
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private PatrolMode mode = PatrolMode.PingPong;
    [SerializeField, Min(0f)] private float speed = 2f;
    [Tooltip("Seconds to wait at each waypoint.")]
    [SerializeField, Min(0f)] private float waitTime = 0.5f;
    [Tooltip("Turn the body's local +X toward where it moves.")]
    [SerializeField] private bool faceMovement = true;
    [Tooltip("Degrees per second when turning (0 = instant).")]
    [SerializeField, Min(0f)] private float turnSpeed = 360f;

    private const float ArriveDistance = 0.01f;
    private Vector3[] points;
    private int index;
    private int step = 1;
    private float waitTimer;

    private Transform Body => body != null ? body : transform;
    /// <summary>True when there is somewhere to go.</summary>
    public bool HasRoute => points != null && points.Length > 0;
    /// <summary>The object this patrol moves.</summary>
    public Transform MovedBody => Body;
    /// <summary>Patrol speed in units per second.</summary>
    public float Speed => speed;

    /// <summary>Leftmost and rightmost waypoint X; false when there is no route.</summary>
    public bool TryGetRangeX(out float min, out float max)
    {
        min = max = 0f;
        if (!HasRoute)
            return false;
        min = max = points[0].x;
        foreach (var point in points)
        {
            min = Mathf.Min(min, point.x);
            max = Mathf.Max(max, point.x);
        }
        return true;
    }

    /// <summary>Caches the waypoint positions.</summary>
    private void Awake()
    {
        var count = waypoints == null ? 0 : waypoints.Length;
        points = new Vector3[count];
        for (var i = 0; i < count; i++)
            points[i] = waypoints[i] != null ? waypoints[i].position : Body.position;
    }

    /// <summary>Moves toward the current waypoint, waiting at each one.</summary>
    public void Tick(float deltaTime)
    {
        if (!HasRoute)
            return;
        if (waitTimer > 0f)
        {
            waitTimer -= deltaTime;
            return;
        }

        var target = points[index];
        var toTarget = target - Body.position;
        if (faceMovement)
            PlanarFacing.RotateTowards(Body, toTarget, turnSpeed, deltaTime);

        Body.position = Vector3.MoveTowards(Body.position, target, speed * deltaTime);
        if ((Body.position - target).sqrMagnitude > ArriveDistance * ArriveDistance)
            return;
        waitTimer = waitTime;
        Advance();
    }

    /// <summary>Picks the next waypoint according to the mode.</summary>
    private void Advance()
    {
        if (points.Length < 2)
            return;
        if (mode == PatrolMode.Loop)
        {
            index = (index + 1) % points.Length;
            return;
        }
        if (index + step < 0 || index + step >= points.Length)
            step = -step;
        index += step;
    }

    /// <summary>Draws the route in the Scene view.</summary>
    private void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;
        Gizmos.color = Color.cyan;
        for (var i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.DrawWireSphere(waypoints[i].position, 0.15f);
            var next = i + 1 < waypoints.Length ? waypoints[i + 1] : mode == PatrolMode.Loop ? waypoints[0] : null;
            if (next != null)
                Gizmos.DrawLine(waypoints[i].position, next.position);
        }
    }
}
