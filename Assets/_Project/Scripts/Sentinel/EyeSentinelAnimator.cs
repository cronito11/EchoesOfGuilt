/*
 * Program:        Echoes of Guilt
 * File:           EyeSentinelAnimator.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-18
 * Description:    Drives the Eye Sentinel model's Animator from its controller's state.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-18  Yu-Hsuan Chen  Add Eye Sentinel animation and stun
 */
using UnityEngine;

/// <summary>
/// Feeds AC_EyeSentinel (Tools > Echoes of Guilt > Build Eye Sentinel Animator) from
/// <see cref="EyeSentinelController"/>: awake/asleep, sideways movement, attack and stun.
/// </summary>
[RequireComponent(typeof(EyeSentinelController))]
public sealed class EyeSentinelAnimator : MonoBehaviour
{
    private static readonly int AwakeId = Animator.StringToHash("Awake");
    private static readonly int WakeId = Animator.StringToHash("Wake");
    private static readonly int MoveXId = Animator.StringToHash("MoveX");
    private static readonly int AttackingId = Animator.StringToHash("Attacking");
    private static readonly int StunnedId = Animator.StringToHash("Stunned");

    [Tooltip("The model's Animator. Auto-found in children if empty.")]
    [SerializeField] private Animator animator;
    [Tooltip("Swap WalkLeft/WalkRight if they look reversed on screen.")]
    [SerializeField] private bool invertSideways;
    [Tooltip("Seconds to smooth the walk blend (avoids flicker when the eye stops and starts).")]
    [SerializeField, Min(0f)] private float moveDamping = 0.1f;

    private EyeSentinelController sentinel;
    private Vector3 lastPosition;

    /// <summary>Finds the controller and the Animator.</summary>
    private void Awake()
    {
        sentinel = GetComponent<EyeSentinelController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    /// <summary>Listens for the wake-up.</summary>
    private void Start()
    {
        lastPosition = sentinel.MovedBody.position;
        sentinel.Woke += OnWoke;
        // "Start Active" may have woken the eye before this Start ran.
        if (sentinel.IsAwake) OnWoke();
    }

    /// <summary>Stops listening.</summary>
    private void OnDestroy()
    {
        if (sentinel != null) sentinel.Woke -= OnWoke;
    }

    /// <summary>Copies the controller's state into the Animator parameters.</summary>
    private void Update()
    {
        if (animator == null) return;

        var position = sentinel.MovedBody.position;
        var velocityX = Time.deltaTime > 0f ? (position.x - lastPosition.x) / Time.deltaTime : 0f;
        lastPosition = position;
        var maxSpeed = Mathf.Max(0.01f, sentinel.Data.chaseSpeed, sentinel.Patrol != null ? sentinel.Patrol.Speed : 0f);
        var moveX = Mathf.Clamp(velocityX / maxSpeed, -1f, 1f) * (invertSideways ? -1f : 1f);

        animator.SetBool(AwakeId, sentinel.IsAwake);
        animator.SetFloat(MoveXId, moveX, moveDamping, Time.deltaTime);
        animator.SetBool(AttackingId, sentinel.IsAttacking);
        animator.SetBool(StunnedId, sentinel.IsStunned);
    }

    private void OnWoke()
    {
        if (animator != null) animator.SetTrigger(WakeId);
    }
}
