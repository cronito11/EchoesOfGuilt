/*
 * Program: Echoes of Guilt
 * File: PathPanicChallenge.cs
 * Continuous corridor tracing, ordered route progress, retries and shared UI feedback.
 * Reuses PanicChallenge and ResultMarker; does not depend on PathCheckpoint.
 */
using System;
using Unity.AppUI.UI;
using UnityEngine;
using UnityEngine.EventSystems;

[Serializable]
public sealed class PanicPathRoute
{
    public string name = "Path";
    [Tooltip("Optional: reuse existing checkpoint RectTransforms. Their order defines the route.")]
    public RectTransform[] anchors;
    [Tooltip("Used when Anchors is empty. Coordinates 0..1 within the PathGraphic rectangle.")]
    public Vector2[] normalizedPoints;
}

public sealed class PathPanicChallenge : PanicChallenge,
    IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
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
        indicator.Prepare(requiredPaths, allowedMistakes, Duration);
        BeginPath();
    }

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
        }
    }

    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
    public void OnBeginDrag(PointerEventData eventData) { }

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
        activePointerId = eventData.pointerId;
        previousPointer = point;
        nextCheckpoint = 1;
        phase = Phase.Tracing;
        indicator.SetCursor(area, point, true);
        indicator.ShowTracing();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanAcceptInput || phase != Phase.Tracing || eventData.pointerId != activePointerId) return;
        if (ToLocal(eventData, out Vector2 point)) TraceTo(point);
        else RegisterMistake("The pointer left the drawing surface.");
    }
    public void OnPointerUp(PointerEventData eventData) => FinishPointer(eventData);
    public void OnEndDrag(PointerEventData eventData) => FinishPointer(eventData);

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

    private void RegisterMistake(string reason)
    {
        mistakes++;
        pathGraphic.SetError(true);
        indicator.SetMistakes(mistakes, allowedMistakes);
        if (mistakes > allowedMistakes) { BeginResult(false); return; }
        phase = Phase.MistakeFeedback;
        feedbackRemaining = mistakeFeedbackDuration;
        indicator.ShowMistake(reason);
    }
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

    private void ResetAttempt()
    {
        phase = Phase.Ready;
        nextCheckpoint = 1;
        activePointerId = int.MinValue;
        progressDistance = 0f;
        pathGraphic.SetError(false);
        pathGraphic.SetProgress(0f);
        indicator.SetCursor(area, Vector2.zero, false);
        indicator.ShowReady();
    }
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
    protected override void OnTimeout() => BeginResult(false);

    private float EffectiveEndpointRadius => Mathf.Min(endpointRadius, corridorWidth * 0.5f);
    private bool ToLocal(PointerEventData data, out Vector2 point) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out point);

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
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && IsRunning && phase == Phase.Tracing) ResetAttempt();
    }
    protected override void OnStopped()
    {
        activePointerId = int.MinValue;
        if (pathGraphic != null) pathGraphic.raycastTarget = false;
        if (indicator != null) indicator.SetPaused(true);
    }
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

    private void OnValidate() => ClampSettings();
    private void ClampSettings()
    {
        requiredPaths = Mathf.Max(1, requiredPaths);
        allowedMistakes = Mathf.Max(0, allowedMistakes);
        corridorWidth = Mathf.Max(8f, corridorWidth);
        endpointRadius = Mathf.Clamp(endpointRadius, 1f, corridorWidth * 0.5f);
        mistakeFeedbackDuration = Mathf.Max(0f, mistakeFeedbackDuration);
        pathFeedbackDuration = Mathf.Max(0f, pathFeedbackDuration);
        resultDisplayDuration = Mathf.Max(0f, resultDisplayDuration);
    }
}
