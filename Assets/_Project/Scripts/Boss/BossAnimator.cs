/*
 * Program:        Echoes of Guilt
 * File:           BossAnimator.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-12
 * Description:    Wrapper around the boss Animator: attack, hit and death animations plus a death-finished event.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-11  Yu-Hsuan Chen  Add Boss model and animations
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 */
using System;
using UnityEngine;

/// <summary>Drives the boss Animator and reports when the death animation finishes.</summary>
public sealed class BossAnimator : MonoBehaviour
{
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");
    private static readonly int IdleStateId = Animator.StringToHash("Idle");
    private static readonly int DeathStateId = Animator.StringToHash("Death");

    [SerializeField] private Animator animator;

    private bool dead;
    private bool deathReported;

    public event Action DeathAnimationFinished;
    public bool HasAnimator => animator != null;

    /// <summary>Auto-fills the Animator when the component is added in the Editor.</summary>
    private void Reset() => animator = GetComponentInChildren<Animator>();

    /// <summary>Finds the Animator in children if it was not assigned.</summary>
    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    /// <summary>Watches for the end of the death animation after the boss dies.</summary>
    private void Update()
    {
        if (dead)
            CheckDeathAnimationFinished();
    }

    /// <summary>Plays an attack animation.</summary>
    public void PlayAttack(int index)
    {
        if (animator == null) return;
        animator.ResetTrigger(HitId);
        animator.SetInteger(AttackIndexId, index);
        animator.SetTrigger(AttackId);
    }

    /// <summary>Plays the hit reaction, only while idle so it does not interrupt attacks.</summary>
    public void PlayHit()
    {
        if (animator == null || animator.IsInTransition(0)) return;
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == IdleStateId)
            animator.SetTrigger(HitId);
    }

    /// <summary>Plays the death animation and stops other triggers.</summary>
    public void PlayDeath()
    {
        if (animator == null) return;
        animator.ResetTrigger(AttackId);
        animator.ResetTrigger(HitId);
        animator.SetBool(DeadId, true);
        dead = true;
    }

    /// <summary>Raises DeathAnimationFinished once the Death state reaches its end.</summary>
    private void CheckDeathAnimationFinished()
    {
        if (deathReported || animator.IsInTransition(0)) return;
        var info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != DeathStateId || info.normalizedTime < 1f) return;
        deathReported = true;
        DeathAnimationFinished?.Invoke();
    }
}
