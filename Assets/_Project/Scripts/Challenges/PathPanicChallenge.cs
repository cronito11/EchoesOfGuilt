/*
 * Program:        Echoes of Guilt
 * File:           PathPanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-06
 * Description:    Path panic mini-game: trace the corridor from START to END through ordered checkpoints with
 *                 mouse, keyboard or gamepad, with retries and shared UI feedback.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-04  Siying Li                   Report mistakes for the wrong-input sound
 *   2026-12-04  Yu-Hsuan Chen               Modify sequence and path challenge and fix level3 next btn in EndMenu
 *   2026-12-05  Siying Li                   Add UI SFX and changed player charged attack sfx
 *   2026-12-06  Yu-Hsuan Chen               Changes for build
 */
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>One path route, defined by anchors or normalized points.</summary>
[Serializable]
public sealed class PanicPathRoute
{
    public string name = "Path";
    [Tooltip("Optional: reuse existing checkpoint RectTransforms. Their order defines the route.")]
    public RectTransform[] anchors;
    [Tooltip("Used when Anchors is empty. Coordinates 0..1 within the PathGraphic rectangle.")]
    public Vector2[] normalizedPoints;
}

/// <summary>Path mini-game: hold and trace through the corridor from START to END without leaving it.</summary>
public sealed class PathPanicChallenge : PanicChallenge,
    IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    /// <summary>Stage of the current path attempt.</summary>
    private enum Phase { Ready, Tracing, MistakeFeedback, PathFeedback, ResultFeedback }
    [Header("UI")]
    [SerializeField] private PathIndicator indicator;
    [Header("Rules")]
    [SerializeField, Min(1)] private int requiredPaths = 3;
    [Tooltip("Three tolerates three errors; the fourth fails. Zero fails on the first error.")]
    [SerializeField, Min(0)] private int allowedMistakes = 3;
    [Tooltip("Width in local Canvas units. Visual and collision geometry share this value.")]
    [SerializeField, Min(8f)] private float corridorWidth = 48f;
    [SerializeField, Min(1f)] private float endpointRadius = 18f;
    [Header("Keyboard / Gamepad")]
    [Tooltip("Challenge/Direction: WASD, arrow keys, D-pad or left stick steer the cursor.")]
    [SerializeField] private InputActionReference directionAction;
    [Tooltip("Challenge/Confirm: hold Space, Enter or the gamepad South button to trace, like holding the mouse.")]
    [SerializeField] private InputActionReference confirmAction;
    [Tooltip("Cursor speed in local Canvas units per second at full stick deflection.")]
    [SerializeField, Min(10f)] private float cursorSpeed = 260f;
    [Tooltip("Input within this angle of the current segment slides the cursor along the path's centerline. Larger = easier. Keep it above 22.5, or some slopes can't be followed with 8-way keyboard input.")]
    [SerializeField, Range(0f, 89f)] private float assistAngle = 25f;
    [SerializeField, Range(0f, 0.9f)] private float directionDeadzone = 0.2f;
    [Header("Feedback durations - unscaled seconds")]
    [SerializeField, Min(0f)] private float mistakeFeedbackDuration = 0.6f;
    [SerializeField, Min(0f)] private float pathFeedbackDuration = 0.6f;
    [SerializeField, Min(0f)] private float resultDisplayDuration = 0.8f;
    [Header("Routes - cycle in this order")]
    [SerializeField]
    private PanicPathRoute[] routes =
    {
        new PanicPathRoute { name = "Zigzag", normalizedPoints = new[] {
            new Vector2(.08f, .2f), new Vector2(.25f, .55f), new Vector2(.43f, .3f),
            new Vector2(.62f, .7f), new Vector2(.8f, .5f), new Vector2(.92f, .82f) } },
        new PanicPathRoute { name = "Valley", normalizedPoints = new[] {
            new Vector2(.08f, .75f), new Vector2(.28f, .75f), new Vector2(.45f, .25f),
            new Vector2(.65f, .25f), new Vector2(.92f, .7f) } },
        new PanicPathRoute { name = "Hill", normalizedPoints = new[] {
            new Vector2(.08f, .25f), new Vector2(.3f, .25f), new Vector2(.5f, .78f),
            new Vector2(.7f, .78f), new Vector2(.92f, .3f) } }
    };

    private PathGraphic pathGraphic;
    [SerializeField] private RectTransform area;
    private PathGeometry[] geometries;
    private PathGeometry geometry;
    private Phase phase;
    private float feedbackRemaining;
    private float progressDistance;
    private int completedPaths, mistakes, nextCheckpoint, activePointerId;
    private int currentRouteIndex;
    private Vector2 previousPointer;
    private Rect builtRect;
    private bool pendingSuccess;
    private bool wasPaused;
    // Keyboard/gamepad tracing uses a sentinel pointer id so mouse events can't interfere.
    private const int DevicePointerId = -100;
    // Distance along the centerline that the keyboard/gamepad cursor follows.
    private float deviceDistance;

    /// <summary>Sets the rules before the challenge starts.</summary>
    public void ConfigureRules(int paths, int toleratedMistakes, float width)
    {
        if (IsRunning) throw new InvalidOperationException("Cannot change rules while running.");
        if (paths < 1) throw new ArgumentOutOfRangeException(nameof(paths));
        if (toleratedMistakes < 0) throw new ArgumentOutOfRangeException(nameof(toleratedMistakes));
        if (width < 8f || float.IsNaN(width) || float.IsInfinity(width))
            throw new ArgumentOutOfRangeException(nameof(width));
        requiredPaths = paths;
        allowedMistakes = toleratedMistakes;
        corridorWidth = width;
    }

    /// <summary>Builds the routes, enables keyboard/gamepad input and starts the first path.</summary>
    protected override void OnBegin()
    {
        ClampSettings();
        if (!BindDrawingArea())
        {
            Complete(false);
            return;
        }
        completedPaths = mistakes = 0;
        pendingSuccess = wasPaused = false;
        phase = Phase.Ready;
        // Ensure layout has a valid rectangle before converting normalized route points.
        UnityEngine.Canvas.ForceUpdateCanvases();
        if (indicator == null || !indicator.ValidateSetup(requiredPaths, allowedMistakes) || !BuildRoutes())
        {
            Debug.LogError("Path challenge setup is incomplete. See the preceding error and SETUP.md.", this);
            Complete(false);
            return;
        }
        pathGraphic.raycastTarget = true;
        ChallengeInput.WarnIfMissing(this, directionAction, confirmAction);
        ChallengeInput.SetEnabled(directionAction, true);
        ChallengeInput.SetEnabled(confirmAction, true);
        indicator.Prepare(requiredPaths, allowedMistakes, Duration);
        BeginPath();

        // TEMP diagnostics for the Level1 visibility issue - remove once verified.
        UnityEngine.Canvas canvas = GetComponentInParent<UnityEngine.Canvas>(true);
        Debug.Log($"[PathPanicChallenge] Begin: active={gameObject.activeInHierarchy}, " +
                  $"parent={(transform.parent != null ? transform.parent.name : "none")}, " +
                  $"canvas={(canvas != null ? $"{canvas.name} enabled={canvas.enabled} mode={canvas.renderMode} order={canvas.sortingOrder}" : "none")}, " +
                  $"area={area.rect}, scale={transform.lossyScale}", this);
    }

    /// <summary>Finds the PathGraphic on the drawing area.</summary>
    private bool BindDrawingArea()
    {
        if (area == null)
        {
            Debug.LogError("Assign the drawing Area.", this);
            return false;
        }

        pathGraphic = area.GetComponent<PathGraphic>();

        if (pathGraphic == null)
        {
            Debug.LogError(
                "The assigned Area needs a PathGraphic component.",
                area
            );
            return false;
        }

        return true;
    }

    /// <summary>Runs the timer, feedback delays and keyboard/gamepad tracing each frame.</summary>
    public override void UnscaledTick(float deltaTime)
    {
        if (!IsRunning || !isActiveAndEnabled) return;
        bool paused = TimeManager == null || TimeManager.IsPaused;
        if (indicator != null) indicator.SetPaused(paused);
        if (paused)
        {
            // Restart tracing after a pause without charging a mistake; no stale pointer motion.
            if (!wasPaused && phase == Phase.Tracing) ResetAttempt();
            wasPaused = true;
            return;
        }
        wasPaused = false;
        if (!CanAcceptInput) return;
        deltaTime = Mathf.Max(0f, deltaTime);
        if (phase == Phase.ResultFeedback)
        {
            feedbackRemaining -= deltaTime;
            if (feedbackRemaining <= 0f) Complete(pendingSuccess);
            return;
        }
        Phase phaseBeforeTick = phase;
        base.UnscaledTick(deltaTime);
        if (!IsRunning) return;
        indicator.SetTime(RemainingTime, Duration);
        if (phase == Phase.ResultFeedback || !CanAcceptInput) return;

        // Rebuild normalized routes after layout changes; require a fresh press if tracing.
        if (area.rect != builtRect)
        {
            if (!BuildRoutes()) { BeginResult(false); return; }
            geometry = geometries[currentRouteIndex];
            pathGraphic.SetPath(geometry);
            indicator.SetEndpoints(area, geometry.Points[0], geometry.Points[geometry.Points.Length - 1]);
            if (phase == Phase.Ready || phase == Phase.Tracing) ResetAttempt();
        }
        if (phase != phaseBeforeTick) return;
        if (phase == Phase.MistakeFeedback || phase == Phase.PathFeedback)
        {
            feedbackRemaining -= deltaTime;
            if (feedbackRemaining <= 0f)
            {
                if (phase == Phase.MistakeFeedback) ResetAttempt();
                else BeginPath();
            }
            return;
        }

        if (phase == Phase.Ready && ChallengeInput.WasPressed(confirmAction))
            StartTracing(geometry.Points[0], DevicePointerId);
        else if (phase == Phase.Tracing && activePointerId == DevicePointerId)
            TickDeviceTracing(deltaTime);
    }

    /// <summary>Keyboard/gamepad tracing: hold Confirm, steer with Direction.</summary>
    private void TickDeviceTracing(float deltaTime)
    {
        if (!ChallengeInput.IsPressed(confirmAction))
        {
            RegisterMistake("Released too early. Hold until END.");
            return;
        }

        Vector2 input = ChallengeInput.ReadVector(directionAction);
        float magnitude = input.magnitude;
        if (magnitude <= directionDeadzone) return;

        float budget = cursorSpeed * magnitude * deltaTime;
        // One leg per segment, so the cursor stops at a corner until the input turns with the path.
        for (int leg = 0; leg < geometry.Points.Length && budget > 0.0001f && phase == Phase.Tracing; leg++)
        {
            geometry.PointAtDistance(deviceDistance, out int segment);
            Vector2 tangent = (geometry.Points[segment + 1] - geometry.Points[segment]).normalized;

            if (Vector2.Angle(input, tangent) > assistAngle)
            {
                // Assist off: move exactly where the input points; leaving the corridor is a mistake.
                if (leg > 0) return;
                TraceTo(previousPointer + input / magnitude * budget);
                if (phase == Phase.Tracing)
                    deviceDistance = geometry.ProjectDistance(previousPointer, segment);
                return;
            }

            float segmentEnd = geometry.Distances[segment + 1];
            float target = Mathf.Min(deviceDistance + budget, segmentEnd);
            budget -= target - deviceDistance;
            deviceDistance = target;
            TraceTo(geometry.PointAtDistance(target, out _));
            if (target < segmentEnd) return;
        }
    }

    /// <summary>Turns off the drag threshold so tracing starts immediately.</summary>
    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
    /// <summary>Required by IBeginDragHandler; tracing starts in OnPointerDown.</summary>
    public void OnBeginDrag(PointerEventData eventData) { }

    /// <summary>Starts tracing when the player presses on the START circle.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanAcceptInput || phase != Phase.Ready ||
            eventData.button != PointerEventData.InputButton.Left) return;
        if (!ToLocal(eventData, out Vector2 point)) return;
        if (Vector2.Distance(point, geometry.Points[0]) > EffectiveEndpointRadius || !geometry.Contains(point))
        {
            indicator.ShowStartHint();
            return;
        }
        StartTracing(point, eventData.pointerId);
    }

    /// <summary>Begins a tracing attempt from a point.</summary>
    private void StartTracing(Vector2 point, int pointerId)
    {
        activePointerId = pointerId;
        previousPointer = point;
        nextCheckpoint = 1;
        deviceDistance = 0f;
        phase = Phase.Tracing;
        indicator.SetCursor(area, point, true);
        indicator.ShowTracing();
    }

    /// <summary>Traces to the pointer position while dragging.</summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (!CanAcceptInput || phase != Phase.Tracing || eventData.pointerId != activePointerId) return;
        if (ToLocal(eventData, out Vector2 point)) TraceTo(point);
        else RegisterMistake("The pointer left the drawing surface.");
    }
    /// <summary>Ends tracing when the pointer is released.</summary>
    public void OnPointerUp(PointerEventData eventData) => FinishPointer(eventData);
    /// <summary>Ends tracing when the drag ends.</summary>
    public void OnEndDrag(PointerEventData eventData) => FinishPointer(eventData);

    /// <summary>Treats an early release as a mistake (or resets if paused).</summary>
    private void FinishPointer(PointerEventData eventData)
    {
        if (!IsRunning || phase != Phase.Tracing || eventData.pointerId != activePointerId) return;
        if (TimeManager == null || TimeManager.IsPaused)
        {
            ResetAttempt();
            return;
        }
        if (!CanAcceptInput) return;
        if (ToLocal(eventData, out Vector2 point)) TraceTo(point);
        if (phase == Phase.Tracing) RegisterMistake("Released too early. Hold until END.");
    }

    /// <summary>Moves the cursor, checks the corridor and checkpoints, and completes the path at END.</summary>
    private void TraceTo(Vector2 point)
    {
        if (RemainingTime <= 0f) { BeginResult(false); return; }
        if (!geometry.ContainsMovement(previousPointer, point))
        {
            RegisterMistake("Outside the path. Restart at START.");
            return;
        }
        // A motion can cross several checkpoints, but must cross them in traversal order.
        float minimumT = 0f;
        while (nextCheckpoint < geometry.Points.Length)
        {
            bool last = nextCheckpoint == geometry.Points.Length - 1;
            float radius = last ? EffectiveEndpointRadius : geometry.GateRadii[nextCheckpoint];
            if (!PathGeometry.EntersCircle(previousPointer, point, geometry.Points[nextCheckpoint],
                    radius, minimumT, out float entryT)) break;
            minimumT = entryT;
            nextCheckpoint++;
        }
        previousPointer = point;
        indicator.SetCursor(area, point, true);
        if (nextCheckpoint == geometry.Points.Length)
        {
            pathGraphic.SetProgress(geometry.Length);
            completedPaths++;
            indicator.SetPaths(completedPaths, requiredPaths);
            if (completedPaths >= requiredPaths) BeginResult(true);
            else
            {
                phase = Phase.PathFeedback;
                feedbackRemaining = pathFeedbackDuration;
                indicator.ShowPathComplete();
            }
            return;
        }
        progressDistance = Mathf.Max(progressDistance, geometry.ProjectDistance(point, nextCheckpoint - 1));
        pathGraphic.SetProgress(progressDistance);
    }

    /// <summary>Counts a mistake and shows feedback, or fails when mistakes run out.</summary>
    private void RegisterMistake(string reason)
    {
        mistakes++;
        ReportMistake();
        pathGraphic.SetError(true);
        indicator.SetMistakes(mistakes, allowedMistakes);
        if (mistakes > allowedMistakes) { BeginResult(false); return; }
        phase = Phase.MistakeFeedback;
        feedbackRemaining = mistakeFeedbackDuration;
        indicator.ShowMistake(reason);
    }
    /// <summary>Picks a random route and resets the attempt.</summary>
    private void BeginPath()
    {
        currentRouteIndex = UnityEngine.Random.Range(
            0,
            geometries.Length
        );

        geometry = geometries[currentRouteIndex];

        pathGraphic.SetPath(geometry);

        indicator.SetEndpoints(
            area,
            geometry.Points[0],
            geometry.Points[geometry.Points.Length - 1]
        );

        ResetAttempt();
    }

    /// <summary>Resets the current path so the player can start again from START.</summary>
    private void ResetAttempt()
    {
        phase = Phase.Ready;
        nextCheckpoint = 1;
        activePointerId = int.MinValue;
        progressDistance = deviceDistance = 0f;
        pathGraphic.SetError(false);
        pathGraphic.SetProgress(0f);
        indicator.SetCursor(area, Vector2.zero, false);
        indicator.ShowReady();
    }
    /// <summary>Shows the result before completing the challenge.</summary>
    private void BeginResult(bool success)
    {
        if (!IsRunning || phase == Phase.ResultFeedback) return;
        phase = Phase.ResultFeedback;
        pendingSuccess = success;
        feedbackRemaining = resultDisplayDuration;
        pathGraphic.SetError(!success);
        indicator.SetTime(RemainingTime, Duration);
        indicator.ShowResult(success);
        if (resultDisplayDuration <= 0f) Complete(success);
    }
    /// <summary>Fails the challenge when time runs out.</summary>
    protected override void OnTimeout() => BeginResult(false);

    private float EffectiveEndpointRadius => Mathf.Min(endpointRadius, corridorWidth * 0.5f);
    /// <summary>Converts a pointer position to the drawing area's local space.</summary>
    private bool ToLocal(PointerEventData data, out Vector2 point) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out point);

    /// <summary>Builds the geometry for every route in the drawing area's current size.</summary>
    private bool BuildRoutes()
    {
        Rect rect = area.rect;
        if (rect.width <= 0f || rect.height <= 0f || routes == null || routes.Length == 0)
        {
            Debug.LogError("Assign at least one route and give PathGraphic a non-zero RectTransform size.", this);
            return false;
        }
        var built = new PathGeometry[routes.Length];
        for (int r = 0; r < routes.Length; r++)
        {
            PanicPathRoute route = routes[r];
            if (route == null) { Debug.LogError($"Route {r} is missing.", this); return false; }
            bool useAnchors = route.anchors != null && route.anchors.Length > 0;
            int count = useAnchors ? route.anchors.Length : route.normalizedPoints == null ? 0 : route.normalizedPoints.Length;
            var points = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                if (useAnchors)
                {
                    if (route.anchors[i] == null) { Debug.LogError($"Route {r}: missing anchor {i}.", this); return false; }
                    points[i] = area.InverseTransformPoint(route.anchors[i].position);
                }
                else
                {
                    Vector2 p = route.normalizedPoints[i];
                    points[i] = new Vector2(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height);
                }
            }
            built[r] = new PathGeometry();
            if (!built[r].Build(points, corridorWidth * 0.5f, out string error))
            {
                Debug.LogError($"Route {r} ({route.name}): {error}", this);
                return false;
            }
            foreach (Vector2 border in built[r].Border)
            {
                if (!rect.Contains(border))
                {
                    Debug.LogError($"Route {r}: borders extend outside PathGraphic. Move points inward, enlarge its rectangle, or reduce width.", this);
                    return false;
                }
            }
        }
        geometries = built;
        builtRect = rect;
        return true;
    }
    /// <summary>Resets tracing when the game loses focus.</summary>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && IsRunning && phase == Phase.Tracing) ResetAttempt();
    }
    /// <summary>Disables input and pauses the indicator when the challenge stops.</summary>
    protected override void OnStopped()
    {
        activePointerId = int.MinValue;
        ChallengeInput.SetEnabled(directionAction, false);
        ChallengeInput.SetEnabled(confirmAction, false);
        if (pathGraphic != null) pathGraphic.raycastTarget = false;
        if (indicator != null) indicator.SetPaused(true);
    }
    /// <summary>Clears the path and indicator for reuse.</summary>
    protected override void OnReset()
    {
        phase = Phase.Ready;
        completedPaths = mistakes = nextCheckpoint = 0;
        feedbackRemaining = progressDistance = 0f;
        pendingSuccess = wasPaused = false;
        geometry = null;
        geometries = null;
        if (pathGraphic != null) pathGraphic.ClearPath();
        if (indicator != null) indicator.ResetVisual();
    }
    /// <summary>Editor preview of the first route.</summary>
    [ContextMenu("Preview First Path")]
    private void PreviewFirstPath()
    {
        if (Application.isPlaying) return;
        ClampSettings();
        if (!BindDrawingArea())
            return;
        UnityEngine.Canvas.ForceUpdateCanvases();
        if (!BuildRoutes()) return;
        pathGraphic.SetPath(geometries[0]);
        if (indicator != null)
            indicator.SetEndpoints(area, geometries[0].Points[0],
                geometries[0].Points[geometries[0].Points.Length - 1]);
    }

    /// <summary>Keeps Inspector values in range.</summary>
    private void OnValidate() => ClampSettings();
    /// <summary>Clamps the rules and durations to valid values.</summary>
    private void ClampSettings()
    {
        requiredPaths = Mathf.Max(1, requiredPaths);
        allowedMistakes = Mathf.Max(0, allowedMistakes);
        corridorWidth = Mathf.Max(8f, corridorWidth);
        endpointRadius = Mathf.Clamp(endpointRadius, 1f, corridorWidth * 0.5f);
        mistakeFeedbackDuration = Mathf.Max(0f, mistakeFeedbackDuration);
        pathFeedbackDuration = Mathf.Max(0f, pathFeedbackDuration);
        resultDisplayDuration = Mathf.Max(0f, resultDisplayDuration);
        cursorSpeed = Mathf.Max(10f, cursorSpeed);
    }
}
