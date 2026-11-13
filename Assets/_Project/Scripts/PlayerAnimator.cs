using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public sealed class PlayerAnimator : MonoBehaviour
{
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
    private static readonly int CrouchId = Animator.StringToHash("Crouch");
    private static readonly int DashingId = Animator.StringToHash("Dashing");
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");
    private static readonly int PanicId = Animator.StringToHash("Panic");
    private static readonly int ShootingId = Animator.StringToHash("Shooting");
    private static readonly int DeathStateId = Animator.StringToHash("Death");
    private const float ShootBlendTime = 0.1f;

    public event System.Action DeathAnimationFinished;
    public bool HasAnimator => animator != null;
    public DeathSequenceTiming DeathTiming => deathTiming;

    [Tooltip("The model's Animator. Auto-found in children if empty.")]
    [SerializeField] private Animator animator;
    [Tooltip("Transform rotated to face left/right. Defaults to the Animator's transform.")]
    [SerializeField] private Transform model;
    [Tooltip("Local Y rotation when facing right. Flip the sign if the model faces the wrong way.")]
    [SerializeField] private float facingYaw = 90f;
    [SerializeField, Min(0f)] private float turnTime = 0.1f;
    [Tooltip("How long the shooting pose is held after a shot.")]
    [SerializeField, Min(0f)] private float shootHoldTime = 0.3f;
    [Tooltip("How long the end menu waits for the player's death animation.")]
    [SerializeField] private DeathSequenceTiming deathTiming = DeathSequenceTiming.Default;

    private PlayerController player;
    private PlayerShooter shooter;
    private PanicController panic;
    private float lastShotTime = float.NegativeInfinity;
    private float currentYaw;
    private float yawVelocity;
    private bool deathReported;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        shooter = GetComponent<PlayerShooter>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (model == null && animator != null) model = animator.transform;
        currentYaw = facingYaw;
    }

    private void Start()
    {
        player.Damaged += OnDamaged;
        player.Died += OnDied;
        if (shooter != null) shooter.Fired += OnFired;
        panic = player.Panic;
        if (panic != null)
        {
            panic.OnPanicStarted += OnPanicStarted;
            panic.OnPanicEnded += OnPanicEnded;
        }
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.Damaged -= OnDamaged;
            player.Died -= OnDied;
        }
        if (shooter != null) shooter.Fired -= OnFired;
        if (panic != null)
        {
            panic.OnPanicStarted -= OnPanicStarted;
            panic.OnPanicEnded -= OnPanicEnded;
        }
    }

    private void Update()
    {
        if (animator == null) return;
        if (player.IsDead)
        {
            CheckDeathAnimationFinished();
            return;
        }

        animator.SetFloat(SpeedId, player.MoveSpeedNormalized, 0.05f, Time.deltaTime);
        animator.SetBool(GroundedId, player.IsGrounded);
        animator.SetFloat(VerticalSpeedId, player.VerticalVelocity);
        animator.SetBool(CrouchId, player.isCrouching);
        animator.SetBool(DashingId, player.IsDashing);
        var shooting = (shooter != null && shooter.IsCharging) || Time.time - lastShotTime < shootHoldTime;
        animator.SetBool(ShootingId, shooting);
        // Layer 1 (upper body) only exists once a Shoot clip has been added to the builder.
        if (animator.layerCount > 1)
        {
            var weight = Mathf.MoveTowards(animator.GetLayerWeight(1), shooting ? 1f : 0f, Time.deltaTime / ShootBlendTime);
            animator.SetLayerWeight(1, weight);
        }

        UpdateFacing();
    }

    private void CheckDeathAnimationFinished()
    {
        if (deathReported || animator.IsInTransition(0)) return;
        var info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != DeathStateId || info.normalizedTime < 1f) return;
        deathReported = true;
        DeathAnimationFinished?.Invoke();
    }

    private void UpdateFacing()
    {
        if (model == null) return;
        var target = facingYaw * player.FacingDirection;
        currentYaw = turnTime > 0f
            ? Mathf.SmoothDampAngle(currentYaw, target, ref yawVelocity, turnTime)
            : target;
        var euler = model.localEulerAngles;
        model.localRotation = Quaternion.Euler(euler.x, currentYaw, euler.z);
    }

    private void OnDamaged()
    {
        if (animator != null) animator.SetTrigger(HitId);
    }

    private void OnDied()
    {
        if (animator == null) return;
        animator.ResetTrigger(HitId);
        animator.SetBool(DashingId, false);
        animator.SetBool(ShootingId, false);
        if (animator.layerCount > 1) animator.SetLayerWeight(1, 0f);
        animator.SetBool(DeadId, true);
    }

    private void OnFired() => lastShotTime = Time.time;
    private void OnPanicStarted() { if (animator != null) animator.SetBool(PanicId, true); }
    private void OnPanicEnded() { if (animator != null) animator.SetBool(PanicId, false); }
}
