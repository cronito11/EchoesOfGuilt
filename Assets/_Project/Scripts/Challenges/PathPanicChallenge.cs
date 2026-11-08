using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class PathPanicChallenge :
    PanicChallenge,
    IPointerDownHandler,
    IPointerUpHandler,
    IInitializePotentialDragHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("Checkpoints — in traversal order")]
    [SerializeField] private PathCheckpoint[] checkpoints;

    [Header("UI")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text progressText;

    [Header("Feedback")]
    [SerializeField, Min(0.1f)]
    private float resultDisplayDuration = 0.5f;

    private int nextCheckpoint;
    private int activePointerId;
    private bool isDragging;

    private bool showingResult;
    private bool resultSuccess;
    private float resultEndsAt;

    protected override void OnBegin()
    {
        if (!ValidateSetup())
        {
            Complete(false);
            return;
        }

        nextCheckpoint = 0;
        isDragging = false;
        showingResult = false;

        SetInstruction("Hold the first point, then follow the path");
        RefreshCheckpoints();

        OnTimeChanged += HandleTimeChanged;
    }

    private bool ValidateSetup()
    {
        if (checkpoints == null || checkpoints.Length < 2)
        {
            Debug.LogError(
                "Path challenge requires at least two checkpoints.",
                this
            );

            return false;
        }

        foreach (var checkpoint in checkpoints)
        {
            if (checkpoint == null)
            {
                Debug.LogError(
                    "Path challenge has a missing checkpoint.",
                    this
                );

                return false;
            }
        }

        return true;
    }

    public void OnInitializePotentialDrag(
        PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanAcceptInput || showingResult || isDragging)
            return;

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!checkpoints[0].Contains(
                eventData.position,
                eventData.pressEventCamera))
        {
            SetInstruction("Start at the highlighted first point");
            return;
        }

        activePointerId = eventData.pointerId;
        isDragging = true;

        SetInstruction("Keep holding — follow the highlighted points");
        AdvanceCheckpoint();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Required for EventSystem drag handling.
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanAcceptInput ||
            showingResult ||
            !isDragging ||
            eventData.pointerId != activePointerId)
        {
            return;
        }

        CheckPointerPosition(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        FinishPointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        FinishPointer(eventData);
    }

    private void CheckPointerPosition(PointerEventData eventData)
    {
        if (checkpoints[nextCheckpoint].Contains(
                eventData.position,
                eventData.pressEventCamera))
        {
            AdvanceCheckpoint();
        }
    }

    private void FinishPointer(PointerEventData eventData)
    {
        if (!IsRunning ||
            showingResult ||
            !isDragging ||
            eventData.pointerId != activePointerId)
        {
            return;
        }

        // Include the release position when gameplay is not paused.
        if (CanAcceptInput)
            CheckPointerPosition(eventData);

        if (showingResult)
            return;

        isDragging = false;

        // Releasing during pause cancels this attempt without failing.
        if (TimeManager.IsPaused)
        {
            nextCheckpoint = 0;
            RefreshCheckpoints();
            SetInstruction("Hold the first point to restart");
            return;
        }

        ShowResult(false);
    }

    private void AdvanceCheckpoint()
    {
        nextCheckpoint++;
        RefreshCheckpoints();

        if (nextCheckpoint >= checkpoints.Length)
            ShowResult(true);
    }

    private void RefreshCheckpoints()
    {
        for (int i = 0; i < checkpoints.Length; i++)
        {
            PathCheckpointState state = i < nextCheckpoint
                ? PathCheckpointState.Completed
                : i == nextCheckpoint
                    ? PathCheckpointState.Current
                    : PathCheckpointState.Pending;

            checkpoints[i].SetState(state);
        }

        if (progressText != null)
        {
            progressText.text =
                $"{nextCheckpoint} / {checkpoints.Length}";
        }
    }

    private void ShowResult(bool success)
    {
        isDragging = false;
        showingResult = true;
        resultSuccess = success;

        SetInstruction(success ? "COMPLETE" : "RELEASED TOO EARLY");

        if (RemainingTime <= resultDisplayDuration)
        {
            Complete(success);
            return;
        }

        resultEndsAt = RemainingTime - resultDisplayDuration;
    }

    private void HandleTimeChanged(float remaining)
    {
        if (showingResult && remaining <= resultEndsAt)
            Complete(resultSuccess);
    }

    private void SetInstruction(string message)
    {
        if (instructionText != null)
            instructionText.text = message;
    }

    protected override void OnStopped()
    {
        OnTimeChanged -= HandleTimeChanged;
        isDragging = false;
    }

    protected override void OnReset()
    {
        nextCheckpoint = 0;
        isDragging = false;
        showingResult = false;
    }
}