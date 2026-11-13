/*
 * Program:        Echoes of Guilt
 * File:           PathPanicChallenge.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-07
 * Description:    Panic mini-game: hold the mouse button and drag through the checkpoints in order.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 */
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Path mini-game: hold on the first point and drag through every checkpoint in order.</summary>
public sealed class PathPanicChallenge :
    PanicChallenge,
    IPointerDownHandler,
    IPointerUpHandler,
    IInitializePotentialDragHandler,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    // GUI: checkpoints are placed by hand on the panel; their array order is the path order.
    [Header("Checkpoints — in traversal order")]
    [SerializeField] private PathCheckpoint[] checkpoints;

    // GUI: instruction text guides the player; progress text shows "reached / total".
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

    /// <summary>Validates setup, resets progress and shows the first instruction.</summary>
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

    /// <summary>Checks that there are at least two checkpoints and none are missing.</summary>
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

    /// <summary>Turns off the drag threshold so tracking starts right away.</summary>
    public void OnInitializePotentialDrag(
        PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    /// <summary>Starts the drag only if the press is on the first checkpoint.</summary>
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

    /// <summary>Required by the EventSystem for drag events; no extra work needed.</summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        // Required for EventSystem drag handling.
    }

    /// <summary>Checks for the next checkpoint while the pointer moves.</summary>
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

    /// <summary>Pointer released: ends the attempt.</summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        FinishPointer(eventData);
    }

    /// <summary>Drag ended: ends the attempt.</summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        FinishPointer(eventData);
    }

    /// <summary>Advances if the pointer is over the next checkpoint.</summary>
    private void CheckPointerPosition(PointerEventData eventData)
    {
        if (checkpoints[nextCheckpoint].Contains(
                eventData.position,
                eventData.pressEventCamera))
        {
            AdvanceCheckpoint();
        }
    }

    /// <summary>Ends the drag; fails if released early, or resets if the game is paused.</summary>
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

    /// <summary>Moves to the next checkpoint and succeeds after the last one.</summary>
    private void AdvanceCheckpoint()
    {
        nextCheckpoint++;
        RefreshCheckpoints();

        if (nextCheckpoint >= checkpoints.Length)
            ShowResult(true);
    }

    /// <summary>Updates checkpoint colours and the progress text.</summary>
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

    /// <summary>Shows the result message, then completes after a short delay.</summary>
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

    /// <summary>Completes the challenge once the result message has been shown long enough.</summary>
    private void HandleTimeChanged(float remaining)
    {
        if (showingResult && remaining <= resultEndsAt)
            Complete(resultSuccess);
    }

    /// <summary>Sets the instruction text.</summary>
    private void SetInstruction(string message)
    {
        if (instructionText != null)
            instructionText.text = message;
    }

    /// <summary>Unsubscribes from the timer and stops dragging.</summary>
    protected override void OnStopped()
    {
        OnTimeChanged -= HandleTimeChanged;
        isDragging = false;
    }

    /// <summary>Resets progress for reuse.</summary>
    protected override void OnReset()
    {
        nextCheckpoint = 0;
        isDragging = false;
        showingResult = false;
    }
}