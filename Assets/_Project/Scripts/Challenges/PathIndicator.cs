using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Uses the same ResultMarker components and radial timer style as the other challenges.</summary>
public sealed class PathIndicator : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text mistakesText;
    [Header("Global timer")]
    [SerializeField] private Image timerFill;
    [SerializeField] private TMP_Text timerText;
    [Header("Reusable markers")]
    [SerializeField] private ResultMarker[] pathMarkers;
    [SerializeField] private ResultMarker[] mistakeMarkers;
    [Header("Optional endpoint rings and tracing dot")]
    [SerializeField] private RectTransform startMarker;
    [SerializeField] private RectTransform endMarker;
    [SerializeField] private RectTransform cursorMarker;
    [Header("Optional general Animator")]
    [Tooltip("Triggers: Ready, Hit, Miss, Complete, Failed")]
    [SerializeField] private Animator feedbackAnimator;
    private int oldPaths, oldMistakes;
    private static readonly int Hit = Animator.StringToHash("Hit");
    private static readonly int Miss = Animator.StringToHash("Miss");

    public bool ValidateSetup(int paths, int mistakes)
    {
        return Validate(pathMarkers, paths, "path") & Validate(mistakeMarkers, mistakes, "mistake");
    }
    public void Prepare(int paths, int mistakes, float duration)
    {
        ResetVisual();
        PrepareMarkers(pathMarkers, paths);
        PrepareMarkers(mistakeMarkers, mistakes);
        SetPaths(0, paths);
        SetMistakes(0, mistakes);
        SetTime(duration, duration);
    }
    public void SetTime(float remaining, float duration)
    {
        if (timerFill != null) timerFill.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        if (timerText != null) timerText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, remaining))}s";
    }
    public void SetPaths(int completed, int required)
    {
        Refresh(pathMarkers, required, completed);
        for (int i = oldPaths; i < completed; i++) pathMarkers[i].Play(Hit);
        oldPaths = completed;
        if (progressText != null) progressText.text = $"PATHS {completed} / {required}";
    }
    public void SetMistakes(int used, int allowed)
    {
        int marked = Mathf.Min(used, allowed);
        Refresh(mistakeMarkers, allowed, marked);
        for (int i = oldMistakes; i < marked; i++) mistakeMarkers[i].Play(Miss);
        if (used > allowed && used > oldMistakes)
            for (int i = 0; i < allowed; i++) mistakeMarkers[i].Play(Miss);
        oldMistakes = used;
        if (mistakesText != null)
            mistakesText.text = allowed == 0 ? "No mistakes allowed" : $"{marked} / {allowed}";
    }
    public void SetEndpoints(RectTransform area, Vector2 start, Vector2 end)
    {
        Place(startMarker, area, start);
        Place(endMarker, area, end);
        if (startMarker != null) startMarker.gameObject.SetActive(true);
        if (endMarker != null) endMarker.gameObject.SetActive(true);
    }
    public void SetCursor(RectTransform area, Vector2 point, bool visible)
    {
        if (cursorMarker == null) return;
        cursorMarker.gameObject.SetActive(visible);
        if (visible) Place(cursorMarker, area, point);
    }
    public void ShowReady()
    {
        Message("Hold START and trace to END. Stay inside the lines.", "READY");
        Play("Ready");
    }
    public void ShowTracing() => Message("Keep holding. Stay inside the lines.", "KEEP GOING");
    public void ShowStartHint() => Message("Press and hold the START circle.", "START HERE");
    public void ShowMistake(string reason)
    {
        Message(reason, "TRY AGAIN");
        Play("Miss");
    }
    public void ShowPathComplete()
    {
        Message("Get ready for the next path.", "PATH COMPLETE");
        Play("Hit");
    }
    public void ShowResult(bool success)
    {
        Message(string.Empty, success ? "CONTROL REGAINED" : "FOCUS LOST");
        Play(success ? "Complete" : "Failed");
    }
    public void SetPaused(bool paused)
    {
        if (feedbackAnimator != null) feedbackAnimator.speed = paused ? 0f : 1f;
        PauseMarkers(pathMarkers, paused);
        PauseMarkers(mistakeMarkers, paused);
    }
    public void ResetVisual()
    {
        oldPaths = oldMistakes = 0;
        if (feedbackAnimator != null)
        {
            feedbackAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            feedbackAnimator.speed = 1f;
            if (CanAnimate()) { feedbackAnimator.Rebind(); feedbackAnimator.Update(0f); }
        }
        PrepareMarkers(pathMarkers, 0);
        PrepareMarkers(mistakeMarkers, 0);
        if (startMarker != null) startMarker.gameObject.SetActive(false);
        if (endMarker != null) endMarker.gameObject.SetActive(false);
        if (cursorMarker != null) cursorMarker.gameObject.SetActive(false);
        Message(string.Empty, string.Empty);
        if (progressText != null) progressText.text = string.Empty;
        if (mistakesText != null) mistakesText.text = string.Empty;
        SetTime(0f, 1f);
    }
    private void Message(string instruction, string status)
    {
        if (instructionText != null) instructionText.text = instruction;
        if (statusText != null) statusText.text = status;
    }
    private static void Place(RectTransform marker, RectTransform area, Vector2 point)
    {
        if (marker != null) marker.position = area.TransformPoint(point);
    }
    private bool CanAnimate() => feedbackAnimator != null && feedbackAnimator.isActiveAndEnabled &&
        feedbackAnimator.runtimeAnimatorController != null;
    private void Play(string trigger)
    {
        if (!CanAnimate()) return;
        foreach (AnimatorControllerParameter parameter in feedbackAnimator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                feedbackAnimator.ResetTrigger(parameter.nameHash);
        feedbackAnimator.SetTrigger(trigger);
    }
    private bool Validate(ResultMarker[] markers, int count, string label)
    {
        for (int i = 0; i < count; i++)
        {
            if (markers == null || i >= markers.Length || markers[i] == null)
            {
                Debug.LogError($"{name}: assign the first {count} {label} markers without empty entries.", this);
                return false;
            }
        }
        return true;
    }
    private static void PrepareMarkers(ResultMarker[] markers, int visible)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visible);
            markers[i].ResetVisual();
        }
    }
    private static void Refresh(ResultMarker[] markers, int visible, int marked)
    {
        if (markers == null) return;
        for (int i = 0; i < markers.Length; i++)
        {
            if (markers[i] == null) continue;
            markers[i].SetVisible(i < visible);
            markers[i].SetMarked(i < visible && i < marked);
        }
    }
    private static void PauseMarkers(ResultMarker[] markers, bool paused)
    {
        if (markers == null) return;
        foreach (ResultMarker marker in markers) marker?.SetPaused(paused);
    }
}
