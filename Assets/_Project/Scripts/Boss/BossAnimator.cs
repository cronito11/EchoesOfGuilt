/*
 * Program:        Echoes of Guilt
 * File:           BossAnimator.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-04
 * Description:    Wrapper around the boss Animator: attack, hit and death animations plus a death-finished event.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-11  Yu-Hsuan Chen  Add Boss model and animations
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 *   2026-11-18  Yu-Hsuan Chen  Add events for procedural boss motion
 *   2026-11-19  Yu-Hsuan Chen  Intro animation and skip
 *   2026-12-04  Yu-Hsuan Chen  Skip intro blends straight to Idle
 */
using System;
using UnityEngine;

/// <summary>
/// Drives the boss Animator and reports when the death animation finishes.
/// Also raises events so a boss without attack/hit/death clips can react in code (see <see cref="BossProceduralMotion"/>).
/// </summary>
public sealed class BossAnimator : MonoBehaviour
{
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");
    private static readonly int IdleStateId = Animator.StringToHash("Idle");
    private static readonly int LocomotionId = Animator.StringToHash("Locomotion");
    private static readonly int HitStateId = Animator.StringToHash("Hit");
    private static readonly int DeathStateId = Animator.StringToHash("Death");
    private static readonly int IntroId = Animator.StringToHash("Intro");
    private const float SkipIntroBlend = 0.2f; // same as the controllers' Intro -> Idle blend

    [SerializeField] private Animator[] animator;

    private int currentAnimatorIndex = 0;
    private bool dead;
    private bool deathReported;

    public event Action DeathAnimationFinished;
    /// <summary>Raised when an attack starts; the value is the wind-up (telegraph) time in seconds.</summary>
    public event Action<float> AttackPlayed;
    /// <summary>Raised when the boss takes a hit.</summary>
    public event Action HitPlayed;
    /// <summary>Raised when the boss dies.</summary>
    public event Action DeathPlayed;

    private Animator CurrentAnimator =>
    animator != null &&
    currentAnimatorIndex >= 0 &&
    currentAnimatorIndex < animator.Length
        ? animator[currentAnimatorIndex]
        : null;

    public bool HasAnimator => CurrentAnimator != null;

    /// <summary>True if the controller has its own Death state (otherwise something must call <see cref="ReportDeathFinished"/>).</summary>
    private bool HasDeathState => animator != null && animator[currentAnimatorIndex].HasState(0, DeathStateId);

    /// <summary>Auto-fills the Animator when the component is added in the Editor.</summary>
    private void Reset() => animator = GetComponentsInChildren<Animator>();

    /// <summary>Finds the Animator in children if it was not assigned.</summary>
    private void Awake()
    {
        if (animator == null)
            animator = GetComponentsInChildren<Animator>();
    }


    /// <summary>Watches for the end of the death animation after the boss dies.</summary>
    private void Update()
    {
        if (dead && HasDeathState)
            CheckDeathAnimationFinished();
    }

    public bool TrySelectAnimator(int index)
    {
        if (index == currentAnimatorIndex)
            return HasAnimator;

        if(index >= animator.Length)
         index = animator.Length - 1;

        if (dead || index < 0 || animator[index] == null)
        {
            return false;
        }

        for(int idx = 0; idx < animator.Length; idx++)
        {
            if (animator[idx] != null)
                animator[idx].gameObject.SetActive(idx == index);
        }
        currentAnimatorIndex = index;
        return true;
    }
    
    /// <summary>Plays the entrance animation, if the controller has an Intro state.</summary>
    public void PlayIntro()
    {
        if (animator != null && animator[currentAnimatorIndex].HasState(0, IntroId))
            animator[currentAnimatorIndex].SetTrigger(IntroId);
    }

    /// <summary>
    /// Intro skipped: blends straight into Idle.
    /// (Jumping Intro to normalizedTime 1 would restart its exit-time check, so the boss would hold the
    /// last intro frame for a whole clip length before going to Idle.)
    /// </summary>
    public void SkipIntro()
    {
        var anim = CurrentAnimator;
        if (anim == null || !anim.HasState(0, IntroId)) return;
        anim.ResetTrigger(IntroId);
        if (anim.HasState(0, IdleStateId))
            anim.CrossFadeInFixedTime(IdleStateId, SkipIntroBlend, 0);
        else if (anim.HasState(0, LocomotionId))
            anim.CrossFadeInFixedTime(LocomotionId, SkipIntroBlend, 0);
        else
            anim.Play(IntroId, 0, 1f); // no Idle/Locomotion state: best effort
    }

    /// <summary>Plays an attack animation. <paramref name="windup"/> is the telegraph time.</summary>
    public void PlayAttack(int index, float windup = 0f)
    {
        AttackPlayed?.Invoke(windup);
        if (animator == null) return;
        animator[currentAnimatorIndex].ResetTrigger(HitId);
        // A controller with no attack states (idle only) would keep the trigger set forever.
        if (!animator[currentAnimatorIndex].HasState(0, Animator.StringToHash("Attack" + (index + 1))) && 
        !animator[currentAnimatorIndex].HasState(1, Animator.StringToHash("Attack" + (index + 1)))) return;
        animator[currentAnimatorIndex].SetInteger(AttackIndexId, index);
        animator[currentAnimatorIndex].SetTrigger(AttackId);
    }

    /// <summary>Plays the hit reaction, only while idle so it does not interrupt attacks.</summary>
    public void PlayHit()
    {
        HitPlayed?.Invoke();
        if (animator == null || animator[currentAnimatorIndex].IsInTransition(0) || !animator[currentAnimatorIndex].HasState(0, HitStateId)) return;
        int stateName = animator[currentAnimatorIndex].GetCurrentAnimatorStateInfo(0).shortNameHash;
        if (stateName == IdleStateId || stateName == LocomotionId)
            animator[currentAnimatorIndex].SetTrigger(HitId);
    }

    /// <summary>Plays the death animation and stops other triggers.</summary>
    public void PlayDeath()
    {
        DeathPlayed?.Invoke();
        if (animator == null) return;
        animator[currentAnimatorIndex].ResetTrigger(AttackId);
        animator[currentAnimatorIndex].ResetTrigger(HitId);
        animator[currentAnimatorIndex].SetBool(DeadId, true);
        dead = true;
    }

    /// <summary>For a controller without a Death state: called when the scripted death has finished.</summary>
    public void ReportDeathFinished()
    {
        if (deathReported) return;
        deathReported = true;
        DeathAnimationFinished?.Invoke();
    }

    

    /// <summary>Raises DeathAnimationFinished once the Death state reaches its end.</summary>
    private void CheckDeathAnimationFinished()
    {
        if (deathReported || animator[currentAnimatorIndex].IsInTransition(0)) return;
        var info = animator[currentAnimatorIndex].GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != DeathStateId || info.normalizedTime < 1f) return;
        ReportDeathFinished();
    }
}
