using UnityEngine;


public class ResultMarker : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject fill;
    [SerializeField] private GameObject symbol;

    [Header("Optional Feedback")]
    [SerializeField] private Animator feedbackAnimator;

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    public void SetMarked(bool marked)
    {
        if (fill != null)
            fill.SetActive(marked);

        if (symbol != null)
            symbol.SetActive(marked);
    }

    public void ResetVisual()
    {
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

        SetMarked(false);
    }

    public void Play(int trigger)
    {
        if (!CanAnimate())
            return;

        feedbackAnimator.ResetTrigger(trigger);
        feedbackAnimator.SetTrigger(trigger);
    }

    public void SetPaused(bool paused)
    {
        if (feedbackAnimator != null)
            feedbackAnimator.speed = paused ? 0f : 1f;
    }

    private bool CanAnimate()
    {
        return feedbackAnimator != null &&
               feedbackAnimator.isActiveAndEnabled &&
               feedbackAnimator.runtimeAnimatorController != null;
    }
}