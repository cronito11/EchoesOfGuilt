using UnityEngine;

public sealed class BossAnimator : MonoBehaviour
{
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");
    private static readonly int IdleStateId = Animator.StringToHash("Idle");

    [SerializeField] private Animator animator;

    private void Reset() => animator = GetComponentInChildren<Animator>();

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void PlayAttack(int index)
    {
        if (animator == null) return;
        animator.ResetTrigger(HitId);
        animator.SetInteger(AttackIndexId, index);
        animator.SetTrigger(AttackId);
    }

    public void PlayHit()
    {
        if (animator == null || animator.IsInTransition(0)) return;
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == IdleStateId)
            animator.SetTrigger(HitId);
    }

    public void PlayDeath()
    {
        if (animator == null) return;
        animator.ResetTrigger(AttackId);
        animator.ResetTrigger(HitId);
        animator.SetBool(DeadId, true);
    }
}
