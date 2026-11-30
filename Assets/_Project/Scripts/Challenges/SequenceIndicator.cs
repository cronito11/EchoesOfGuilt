using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>Sequence presentation; reuses ResultMarker from Rhythm.</summary>
public sealed class SequenceIndicator : MonoBehaviour
{
    [Header("Global countdown")]
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text timerText;
    [Header("Pattern progress - dots, no symbols")]
    [SerializeField] private ResultMarker[] stepMarkers;
    [SerializeField] private TMP_Text stepText;
    [Header("Completed rounds - checks")]
    [SerializeField] private ResultMarker[] roundMarkers;
    [SerializeField] private TMP_Text roundsText;
    [Header("Tolerated mistakes - Xs")]
    [SerializeField] private ResultMarker[] mistakeMarkers;
    [SerializeField] private TMP_Text mistakesText;
    [Header("Instructions")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text statusText;
    [Header("Optional feedback")]
    [Tooltip("Triggers: Watch, Ready, Hit, Miss, RoundComplete, Complete, Failed.")]
    [SerializeField] private Animator feedbackAnimator;

    private int previousRounds;
    private int previousMistakes;
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Miss = Animator.StringToHash("Miss");

    public bool ValidateSetup(int length, int rounds, int mistakes)
    {
        return ValidateMarkers(stepMarkers, length, "step") &
               ValidateMarkers(roundMarkers, rounds, "round") &
               ValidateMarkers(mistakeMarkers, mistakes, "mistake");
    }

    public void Prepare(int length, int rounds, int mistakes, float duration)
    {
        ResetVisual();
        PrepareMarkers(stepMarkers, length);
        PrepareMarkers(roundMarkers, rounds);
        PrepareMarkers(mistakeMarkers, mistakes);
        SetSteps(0, length);
        SetRounds(0, rounds);
        SetMistakes(0, mistakes);
        SetTime(duration, duration);
    }

    public void SetTime(float remaining, float duration)
    {
        if (timerFill != null)
            timerFill.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        if (timerText != null) timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remaining))}s";
    }

    public void SetSteps(int completed, int length)
    {
        Refresh(stepMarkers, length, completed);
        if (stepText != null) stepText.text = $"STEP {completed} / {length}";
    }

    public void SetRounds(int completed, int required)
    {
        Refresh(roundMarkers, required, completed);
        for (int i = previousRounds; i < completed; i++)
            roundMarkers[i].Play(Hit);
        previousRounds = completed;
        if (roundsText != null) roundsText.text = $"{completed} / {required}";
    }

    public void SetMistakes(int used, int allowed)
    {
        int marked = Mathf.Min(used, allowed);
        Refresh(mistakeMarkers, allowed, marked);
        for (int i = previousMistakes; i < marked; i++)
            mistakeMarkers[i].Play(Miss);
        if (used > allowed && used > previousMistakes)
            for (int i = 0; i < allowed; i++) mistakeMarkers[i].Play(Miss);
        previousMistakes = used;
        if (mistakesText != null)
            mistakesText.text = allowed == 0 ? "No mistakes allowed" : $"{marked} / {allowed}";
    }

    public void ShowWatch()
    {
        SetMessage("Watch the pattern.", "WATCH");
        Play("Watch");
    }

    public void ShowInput()
    {
        SetMessage("Repeat the pattern.", "YOUR TURN");
        Play("Ready");
    }

    public void ShowHit() => Play("Hit");

    public void ShowMistake()
    {
        SetMessage("Watch the same pattern again.", "TRY AGAIN");
        Play("Miss");
    }

    public void ShowRoundComplete()
    {
        SetMessage("Get ready for the next pattern.", "PATTERN COMPLETE");
        Play("RoundComplete");
    }

    public void ShowResult(bool success)
    {
        SetMessage(string.Empty, success ? "CONTROL REGAINED" : "FOCUS LOST");
        Play(success ? "Complete" : "Failed");
    }

    public void SetFeedbackPaused(bool paused)
    {
        if (feedbackAnimator != null) feedbackAnimator.speed = paused ? 0f : 1f;
        PauseMarkers(stepMarkers, paused);
        PauseMarkers(roundMarkers, paused);
        PauseMarkers(mistakeMarkers, paused);
    }

    public void ResetVisual()
    {
        previousRounds = previousMistakes = 0;
        if (feedbackAnimator != null)
        {
            feedbackAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            feedbackAnimator.speed = 1f;
            if (CanAnimate())
            {
                feedbackAnimator.Rebind();
                feedbackAnimator.Update(0f);
            }
        }
        PrepareMarkers(stepMarkers, 0);
        PrepareMarkers(roundMarkers, 0);
        PrepareMarkers(mistakeMarkers, 0);
        SetTime(0f, 1f);
        SetMessage(string.Empty, string.Empty);
        if (stepText != null) stepText.text = string.Empty;
        if (roundsText != null) roundsText.text = string.Empty;
        if (mistakesText != null) mistakesText.text = string.Empty;
    }

    private void SetMessage(string instruction, string status)
    {
        if (instructionText != null) instructionText.text = instruction;
        if (statusText != null) statusText.text = status;
    }

    private bool CanAnimate() => feedbackAnimator != null &&
        feedbackAnimator.isActiveAndEnabled && feedbackAnimator.runtimeAnimatorController != null;

    private void Play(string trigger)
    {
        if (!CanAnimate()) return;
        // Reset other trigger parameters so feedback cannot leak into a later phase.
        foreach (AnimatorControllerParameter parameter in feedbackAnimator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                feedbackAnimator.ResetTrigger(parameter.nameHash);
        feedbackAnimator.SetTrigger(trigger);
    }

    private bool ValidateMarkers(ResultMarker[] markers, int required, string label)
    {
        for (int i = 0; i < required; i++)
        {
            if (markers == null || i >= markers.Length || markers[i] == null)
            {
                Debug.LogError($"{name}: assign at least {required} {label} markers, without empty slots.", this);
                return false;
            }
        }
        return true;
    }

    private static void PrepareMarkers(ResultMarker[] markers, int visibleCount)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visibleCount);
            markers[i].ResetVisual();
        }
    }

    private static void Refresh(ResultMarker[] markers, int visibleCount, int markedCount)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visibleCount);
            markers[i].SetMarked(i < visibleCount && i < markedCount);
        }
    }

    private static void PauseMarkers(ResultMarker[] markers, bool paused)
    {
        if (markers == null) return;
        foreach (ResultMarker marker in markers) marker?.SetPaused(paused);
    }
}
