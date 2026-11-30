#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>Runs the actual geometry implementation in Unity without entering Play Mode.</summary>
public static class PathGeometryChecks
{
    [MenuItem("Tools/Echoes of Guilt/Check Path Geometry")]
    private static void Run()
    {
        var straight = new PathGeometry();
        Check(straight.Build(new[] { Vector2.zero, new Vector2(200, 0) }, 20, out string error), error);
        Check(straight.ContainsMovement(new Vector2(0, 0), new Vector2(200, 0)), "Straight trace rejected");
        Check(!straight.Contains(new Vector2(100, 21)), "Outside point accepted");
        Check(straight.Contains(new Vector2(-10, 0)), "Start marker's outer half is outside corridor");
        Check(straight.ContainsMovement(new Vector2(0, 20), new Vector2(200, 20)), "Border trace rejected");

        var bend = new PathGeometry();
        Check(bend.Build(new[] { Vector2.zero, new Vector2(100, 0), new Vector2(100, 100) }, 20, out error), error);
        Check(bend.Contains(new Vector2(0, 0)) && bend.Contains(new Vector2(100, 100)), "Endpoints not inside");
        Check(!bend.ContainsMovement(new Vector2(0, 0), new Vector2(100, 100)), "Diagonal shortcut accepted");
        Check(bend.ContainsMovement(new Vector2(0, 0), new Vector2(100, 0)), "First leg rejected");
        Check(bend.ContainsMovement(new Vector2(100, 0), new Vector2(100, 100)), "Second leg rejected");
        Check(bend.ContainsMovement(new Vector2(90, 0), new Vector2(100, 10)), "Legal corner cut inside corridor rejected");

        Check(PathGeometry.EntersCircle(new Vector2(-50, 0), new Vector2(50, 0), Vector2.zero,
            10, 0, out float t), "Fast checkpoint crossing missed");
        Check(Mathf.Abs(t - 0.4f) < 0.001f, "Incorrect checkpoint entry time");
        Check(!PathGeometry.EntersCircle(new Vector2(-50, 0), new Vector2(50, 0), Vector2.zero,
            10, 0.8f, out t), "Out-of-order checkpoint accepted");

        var invalid = new PathGeometry();
        Check(!invalid.Build(new[] { Vector2.zero, Vector2.zero }, 20, out error), "Duplicate points accepted");
        Check(!invalid.Build(new[] { Vector2.zero, new Vector2(100, 0), Vector2.zero }, 20, out error), "Reversal accepted");
        Check(!invalid.Build(new[] { Vector2.zero, new Vector2(200, 200), new Vector2(0, 200),
            new Vector2(200, 0) }, 10, out error), "Self-crossing route accepted");
        Debug.Log("Path geometry checks passed: containment, swept movement, corner shortcuts, ordered gates, invalid routes.");
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Path geometry check failed: " + message);
    }
}
#endif
