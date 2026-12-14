/*
 * Program:        Echoes of Guilt
 * File:           ResultMarker.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-27
 * Description:    One hit, round or mistake slot in the panic mini-game UI, with an optional feedback animation.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 */
using UnityEngine;


/// <summary>One hit, round or mistake slot in the mini-game UI, with an optional feedback animation.</summary>
public class ResultMarker : MonoBehaviour
{
    // GUI: the fill and symbol show when the slot is marked.
    [Header("Visuals")]
    [SerializeField] private GameObject fill;
    [SerializeField] private GameObject symbol;

    [Header("Optional Feedback")]
    [SerializeField] private Animator feedbackAnimator;

    /// <summary>Shows or hides the marker.</summary>
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }

    /// <summary>Shows or hides the fill and symbol.</summary>
    public void SetMarked(bool marked)
    {
        if (fill != null)
            fill.SetActive(marked);

        if (symbol != null)
            symbol.SetActive(marked);
    }

    /// <summary>Clears the mark and resets the animator to unscaled time.</summary>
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

    /// <summary>Plays one animator trigger.</summary>
    public void Play(int trigger)
    {
        if (!CanAnimate())
            return;

        feedbackAnimator.ResetTrigger(trigger);
        feedbackAnimator.SetTrigger(trigger);
    }

    /// <summary>Freezes or resumes the animation.</summary>
    public void SetPaused(bool paused)
    {
        if (feedbackAnimator != null)
            feedbackAnimator.speed = paused ? 0f : 1f;
    }

    /// <summary>True if the animator can play triggers.</summary>
    private bool CanAnimate()
    {
        return feedbackAnimator != null &&
               feedbackAnimator.isActiveAndEnabled &&
               feedbackAnimator.runtimeAnimatorController != null;
    }
}