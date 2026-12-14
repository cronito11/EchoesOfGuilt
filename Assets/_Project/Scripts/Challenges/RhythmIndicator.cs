/*
 * Program:        Echoes of Guilt
 * File:           RhythmIndicator.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-29
 * Description:    UI for the rhythm mini-game: shrinking ring, timer, hit and mistake markers, and status text.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 */
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rhythm mini-game UI: shrinking ring, timer, hit and mistake markers, and status text.</summary>
public partial class RhythmIndicator : MonoBehaviour
{
    // GUI: the shrinking ring scales down onto the fixed target ring; both turn gold in the timing window.
    [Header("Gameplay Rings")]
    [SerializeField] private RectTransform shrinkingRing;
    [SerializeField] private Image shrinkingRingImage;
    [SerializeField] private Image targetImage;
    [SerializeField, Min(1.01f)] private float startingScale = 2.5f;

    [Header("Global Countdown")]
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text timerText;

    [Header("Successful Hits")]
    [SerializeField] private ResultMarker[] hitMarkers;
    [SerializeField] private TMP_Text progressText;

    [Header("Mistakes")]
    [SerializeField] private ResultMarker[] mistakeMarkers;

    [Tooltip("Displays mistakes used / allowed, for example 1 / 3.")]
    [SerializeField] private TMP_Text mistakesText;

    [Header("Center Text")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private string waitingMessage = "WAIT";
    [SerializeField] private string readyMessage = "CLICK!";
    [SerializeField] private string completeMessage = "CONTROL REGAINED";

    [Header("Ring Colors")]
    [SerializeField]
    private Color waitingColor =
        new Color32(232, 225, 211, 255); // #E8E1D3

    [SerializeField]
    private Color readyColor =
        new Color32(242, 212, 155, 255); // #F2D49B

    [Header("General Feedback")]
    [Tooltip("Uses Ready and Complete triggers. Hit/Miss use marker Animators.")]
    [SerializeField] private Animator feedbackAnimator;

    private static readonly int ReadyTrigger =
        Animator.StringToHash("Ready");

    private static readonly int HitTrigger =
        Animator.StringToHash("Hit");

    private static readonly int MissTrigger =
        Animator.StringToHash("Miss");

    private static readonly int CompleteTrigger =
        Animator.StringToHash("Complete");

    private RhythmIndicatorState? currentState;

    private int displayedHits;
    private int displayedMistakes;

    /// <summary>Resets the panel and shows the markers and timer for a new challenge.</summary>
    public void Prepare(
        int requiredHits,
        int allowedMistakes,
        float duration)
    {
        ResetVisual();

        PrepareMarkers(hitMarkers, requiredHits);
        PrepareMarkers(mistakeMarkers, allowedMistakes);

        SetHits(0, requiredHits);
        SetMistakes(0, allowedMistakes);
        SetTime(duration, duration);

        ValidateMarkerCount(hitMarkers, requiredHits, "hit");
        ValidateMarkerCount(mistakeMarkers, allowedMistakes, "mistake");
    }

    /// <summary>Scales the shrinking ring from its starting size down to the target.</summary>
    public void SetProgress(float progress)
    {
        if (shrinkingRing == null)
            return;

        float scale = Mathf.Max(
            0f,
            Mathf.LerpUnclamped(startingScale, 1f, progress)
        );

        shrinkingRing.localScale = Vector3.one * scale;
    }

    /// <summary>Updates the radial timer fill and seconds text.</summary>
    public void SetTime(float remaining, float duration)
    {
        remaining = Mathf.Max(0f, remaining);

        if (timerFill != null)
        {
            timerFill.fillAmount = duration > 0f
                ? Mathf.Clamp01(remaining / duration)
                : 0f;
        }

        if (timerText != null)
            timerText.text = $"{Mathf.CeilToInt(remaining)}s";
    }

    /// <summary>Marks completed hits and updates the hit counter.</summary>
    public void SetHits(int completed, int required)
    {
        required = Mathf.Max(0, required);
        completed = Mathf.Clamp(completed, 0, required);

        RefreshMarkers(
            hitMarkers,
            visibleCount: required,
            markedCount: completed,
            previousCount: displayedHits,
            trigger: HitTrigger
        );

        displayedHits = completed;

        if (progressText != null)
            progressText.text = $"{completed} / {required}";

        if (completed > 0 && completed <= required)
            TriggerGeneral(HitTrigger);
    }

    /// <summary>Marks used mistakes and updates the mistake counter.</summary>
    public void SetMistakes(int used, int allowed)
    {
        used = Mathf.Max(0, used);
        allowed = Mathf.Max(0, allowed);

        // Slots represent tolerated mistakes.
        // The next mistake after all slots fill ends the challenge.
        int markedCount = Mathf.Min(used, allowed);

        RefreshMarkers(
            mistakeMarkers,
            visibleCount: allowed,
            markedCount: markedCount,
            previousCount: displayedMistakes,
            trigger: MissTrigger
        );

        // If the fatal mistake has no additional slot, briefly
        // animate all existing X markers again.
        if (used > allowed && used > displayedMistakes)
            PlayMarkedMistakes(allowed);

        displayedMistakes = used;

        if (mistakesText != null)
        {
            mistakesText.text = allowed == 0
                ? "No mistakes allowed"
                : $"{markedCount} / {allowed}";
        }

        if (used > 0)
            TriggerGeneral(MissTrigger);
    }

    /// <summary>Updates the status text and ring colour for a new state.</summary>
    public void SetState(RhythmIndicatorState state)
    {
        if (currentState == state)
            return;

        currentState = state;

        string message = waitingMessage;
        Color ringColor = waitingColor;

        switch (state)
        {
            case RhythmIndicatorState.Ready:
                message = readyMessage;
                ringColor = readyColor;
                //TriggerGeneral(ReadyTrigger);
                break;

            case RhythmIndicatorState.Hit:
            case RhythmIndicatorState.Miss:
                // Results appear on their markers.
                // The center stays neutral between attempts.
                message = waitingMessage;
                break;

            case RhythmIndicatorState.Complete:
                message = completeMessage;
                TriggerGeneral(CompleteTrigger);
                break;
        }

        if (statusText != null)
            statusText.text = message;

        if (shrinkingRingImage != null)
            shrinkingRingImage.color = ringColor;

        if (targetImage != null)
            targetImage.color = ringColor;
    }

    /// <summary>Freezes or resumes the animator and markers.</summary>
    public void SetFeedbackPaused(bool paused)
    {
        if (feedbackAnimator != null)
            feedbackAnimator.speed = paused ? 0f : 1f;

        SetMarkersPaused(hitMarkers, paused);
        SetMarkersPaused(mistakeMarkers, paused);
    }

    /// <summary>Hides markers, resets the animator and shows the waiting state.</summary>
    public void ResetVisual()
    {
        currentState = null;
        displayedHits = 0;
        displayedMistakes = 0;

        ResetGeneralAnimator();
        HideMarkers(hitMarkers);
        HideMarkers(mistakeMarkers);

        SetProgress(0f);
        SetTime(0f, 1f);
        SetState(RhythmIndicatorState.Waiting);

        if (progressText != null)
            progressText.text = string.Empty;

        if (mistakesText != null)
            mistakesText.text = string.Empty;
    }

    /// <summary>Shows the first markers and resets them all.</summary>
    private static void PrepareMarkers(
        ResultMarker[] markers,
        int visibleCount)
    {
        if (markers == null)
            return;

        for (int i = 0; i < markers.Length; i++)
        {
            ResultMarker marker = markers[i];

            if (marker == null)
                continue;

            marker.SetVisible(i < visibleCount);
            marker.ResetVisual();
        }
    }

    /// <summary>Shows and marks markers, animating only the newly marked ones.</summary>
    private static void RefreshMarkers(
        ResultMarker[] markers,
        int visibleCount,
        int markedCount,
        int previousCount,
        int trigger)
    {
        if (markers == null)
            return;

        for (int i = 0; i < markers.Length; i++)
        {
            ResultMarker marker = markers[i];

            if (marker == null)
                continue;

            bool visible = i < visibleCount;
            bool marked = visible && i < markedCount;

            marker.SetVisible(visible);
            marker.SetMarked(marked);

            // Animate only newly marked slots.
            if (marked && i >= previousCount)
                marker.Play(trigger);
        }
    }

    /// <summary>Replays the Miss animation on every mistake marker.</summary>
    private void PlayMarkedMistakes(int count)
    {
        if (mistakeMarkers == null)
            return;

        int limit = Mathf.Min(count, mistakeMarkers.Length);

        for (int i = 0; i < limit; i++)
            mistakeMarkers[i]?.Play(MissTrigger);
    }

    /// <summary>Resets and hides every marker.</summary>
    private static void HideMarkers(ResultMarker[] markers)
    {
        if (markers == null)
            return;

        foreach (ResultMarker marker in markers)
        {
            if (marker == null)
                continue;

            marker.ResetVisual();
            marker.SetVisible(false);
        }
    }

    /// <summary>Pauses or resumes every marker's animation.</summary>
    private static void SetMarkersPaused(
        ResultMarker[] markers,
        bool paused)
    {
        if (markers == null)
            return;

        foreach (ResultMarker marker in markers)
            marker?.SetPaused(paused);
    }

    /// <summary>Rebinds the general animator in unscaled time.</summary>
    private void ResetGeneralAnimator()
    {
        if (feedbackAnimator == null)
            return;

        feedbackAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        feedbackAnimator.speed = 1f;

        if (feedbackAnimator.isActiveAndEnabled &&
            feedbackAnimator.runtimeAnimatorController != null)
        {
            feedbackAnimator.Rebind();
            feedbackAnimator.Update(0f);
        }
    }

    /// <summary>Fires one general animator trigger after clearing the others.</summary>
    private void TriggerGeneral(int trigger)
    {
        if (feedbackAnimator == null ||
            !feedbackAnimator.isActiveAndEnabled ||
            feedbackAnimator.runtimeAnimatorController == null)
        {
            return;
        }

        feedbackAnimator.ResetTrigger(ReadyTrigger);
        feedbackAnimator.ResetTrigger(CompleteTrigger);
        feedbackAnimator.SetTrigger(trigger);
    }

    /// <summary>Warns if a marker array has fewer entries than needed.</summary>
    private void ValidateMarkerCount(
        ResultMarker[] markers,
        int required,
        string markerType)
    {
        for (int i = 0; i < required; i++)
        {
            if (markers == null ||
                i >= markers.Length ||
                markers[i] == null)
            {
                Debug.LogWarning(
                    $"{name}: Missing {markerType} marker at index {i}. " +
                    $"Assign the first {required} array entries.",
                    this
                );
            }
        }
    }
}
