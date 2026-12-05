/*
 * Program:        Echoes of Guilt
 * File:           PathGeometry.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    Shared geometry for the path mini-game: builds a non-crossing corridor and tests points,
 *                 motions and checkpoints against it.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 */
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared geometry for drawing and validating a simple, non-crossing corridor.</summary>
public sealed class PathGeometry
{
    public Vector2[] Points { get; private set; }
    public Vector2[] Border { get; private set; }
    public float[] Distances { get; private set; }
    public float[] GateRadii { get; private set; }
    public float Length => Distances[Distances.Length - 1];
    private readonly List<float> crossings = new List<float>();
    private const float Epsilon = 0.0001f;

    /// <summary>Builds the corridor and checkpoint data; returns false if the shape is invalid.</summary>
    public bool Build(Vector2[] points, float halfWidth, out string error)
    {
        error = null;
        if (points == null || points.Length < 2 || halfWidth <= 0f)
        {
            error = "Assign at least two points and a positive corridor width.";
            return false;
        }
        Points = (Vector2[])points.Clone();
        int count = Points.Length;
        Border = new Vector2[count * 2];
        Distances = new float[count];
        GateRadii = new float[count];
        for (int i = 0; i < count; i++)
        {
            if (!Finite(Points[i].x) || !Finite(Points[i].y))
            {
                error = "Route contains a non-finite coordinate.";
                return false;
            }
            if (i == 0) continue;
            float length = Vector2.Distance(Points[i - 1], Points[i]);
            if (length <= 2f * halfWidth)
            {
                error = "Space adjacent route points farther apart than the corridor width.";
                return false;
            }
            Distances[i] = Distances[i - 1] + length;
        }
        for (int i = 0; i < count; i++)
        {
            Vector2 before = i == 0 ? (Points[1] - Points[0]).normalized
                : (Points[i] - Points[i - 1]).normalized;
            Vector2 after = i == count - 1 ? before : (Points[i + 1] - Points[i]).normalized;
            Vector2 normalBefore = new Vector2(-before.y, before.x);
            Vector2 normalAfter = new Vector2(-after.y, after.x);
            Vector2 miter = (normalBefore + normalAfter).normalized;
            float denominator = Vector2.Dot(miter, normalAfter);
            if (denominator < 0.4f)
            {
                error = "Route contains a turn that is too sharp. Use a wider bend.";
                return false;
            }
            Vector2 offset = miter * (halfWidth / denominator);
            GateRadii[i] = offset.magnitude;
            Vector2 center = Points[i];
            if (i == 0) center -= before * halfWidth;
            if (i == count - 1) center += after * halfWidth;
            Border[i] = center + offset;
            Border[2 * count - 1 - i] = center - offset;
        }
        // Reject crossing/touching boundaries; containment assumes a simple polygon.
        for (int i = 0; i < Border.Length; i++)
        {
            int nextI = (i + 1) % Border.Length;
            for (int j = i + 1; j < Border.Length; j++)
            {
                int nextJ = (j + 1) % Border.Length;
                if (nextI == j || nextJ == i) continue;
                if (SegmentsTouch(Border[i], Border[nextI], Border[j], Border[nextJ]))
                {
                    error = "Corridor overlaps itself. Separate the bends or reduce its width.";
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>True if a point is inside or on the corridor border.</summary>
    public bool Contains(Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = Border.Length - 1; i < Border.Length; j = i++)
        {
            Vector2 a = Border[j], b = Border[i];
            if (DistanceToSegment(point, a, b) < Epsilon) return true;
            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    /// <summary>Check the entire straight motion between events, not only its endpoint.</summary>
    public bool ContainsMovement(Vector2 from, Vector2 to)
    {
        if (!Contains(from) || !Contains(to)) return false;
        if ((to - from).sqrMagnitude < Epsilon * Epsilon) return true;
        crossings.Clear();
        crossings.Add(0f);
        crossings.Add(1f);
        Vector2 direction = to - from;
        for (int i = 0; i < Border.Length; i++)
        {
            Vector2 a = Border[i], b = Border[(i + 1) % Border.Length];
            Vector2 edge = b - a;
            float cross = Cross(direction, edge);
            if (Mathf.Abs(cross) < Epsilon)
            {
                if (Mathf.Abs(Cross(a - from, direction)) < Epsilon)
                {
                    crossings.Add(Mathf.Clamp01(Vector2.Dot(a - from, direction) / direction.sqrMagnitude));
                    crossings.Add(Mathf.Clamp01(Vector2.Dot(b - from, direction) / direction.sqrMagnitude));
                }
                continue;
            }
            float t = Cross(a - from, edge) / cross;
            float u = Cross(a - from, direction) / cross;
            if (t >= 0f && t <= 1f && u >= 0f && u <= 1f) crossings.Add(t);
        }
        crossings.Sort();
        for (int i = 1; i < crossings.Count; i++)
            if (!Contains(Vector2.Lerp(from, to, (crossings[i - 1] + crossings[i]) * 0.5f)))
                return false;
        return true;
    }

    /// <summary>True if a motion enters a checkpoint circle at or after minimumT.</summary>
    public static bool EntersCircle(Vector2 from, Vector2 to, Vector2 center, float radius,
        float minimumT, out float entryT)
    {
        entryT = minimumT;
        Vector2 atMinimum = Vector2.Lerp(from, to, minimumT);
        if ((atMinimum - center).sqrMagnitude <= radius * radius) return true;
        Vector2 d = to - from;
        float a = d.sqrMagnitude;
        if (a < Epsilon * Epsilon) return false;
        Vector2 offset = from - center;
        float b = 2f * Vector2.Dot(offset, d);
        float c = offset.sqrMagnitude - radius * radius;
        float discriminant = b * b - 4f * a * c;
        if (discriminant < 0f) return false;
        float t = (-b - Mathf.Sqrt(discriminant)) / (2f * a);
        if (t < minimumT || t > 1f) return false;
        entryT = t;
        return true;
    }

    /// <summary>Distance along the route of a point projected onto one segment.</summary>
    public float ProjectDistance(Vector2 point, int segment)
    {
        segment = Mathf.Clamp(segment, 0, Points.Length - 2);
        Vector2 d = Points[segment + 1] - Points[segment];
        float t = Mathf.Clamp01(Vector2.Dot(point - Points[segment], d) / d.sqrMagnitude);
        return Distances[segment] + t * d.magnitude;
    }

    /// <summary>Centerline point at a distance along the route; at a vertex the outgoing segment is used.</summary>
    public Vector2 PointAtDistance(float distance, out int segment)
    {
        distance = Mathf.Clamp(distance, 0f, Length);
        segment = 0;
        while (segment < Points.Length - 2 && distance >= Distances[segment + 1]) segment++;
        float segmentLength = Distances[segment + 1] - Distances[segment];
        float t = segmentLength > 0f ? (distance - Distances[segment]) / segmentLength : 0f;
        return Vector2.Lerp(Points[segment], Points[segment + 1], Mathf.Clamp01(t));
    }

    private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    /// <summary>Shortest distance from a point to a line segment.</summary>
    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float t = d.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) : 0f;
        return Vector2.Distance(p, a + t * d);
    }
    /// <summary>True if two line segments touch or cross.</summary>
    private static bool SegmentsTouch(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        if (DistanceToSegment(a, c, d) < Epsilon || DistanceToSegment(b, c, d) < Epsilon ||
            DistanceToSegment(c, a, b) < Epsilon || DistanceToSegment(d, a, b) < Epsilon) return true;
        return Cross(b - a, c - a) * Cross(b - a, d - a) < 0f &&
               Cross(d - c, a - c) * Cross(d - c, b - c) < 0f;
    }
}
