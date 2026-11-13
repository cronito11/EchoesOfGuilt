using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

public class PlayerController : MonoBehaviour, IDamageable, IFrameTick, IPhysicsTick, ISanityModifiable, IHealable
{
    public event Action Died;
    public event Action Damaged;
    public Faction Faction => Faction.Player;
    public CharacterStatsConfig Config => config;
    public Health Health => health;
    public Sanity Sanity => sanity;
    public float MoveSpeedNormalized =>
        rb == null || effectiveStats.MoveSpeed <= 0f ? 0f : Mathf.Clamp01(Mathf.Abs(rb.linearVelocity.x) / effectiveStats.MoveSpeed);
    public float VerticalVelocity => rb == null ? 0f : rb.linearVelocity.y;
    public bool IsGrounded => isGrounded;
    public bool IsDashing => dashTimer > 0f;
    public float FacingDirection => facingDirection;
    public bool IsDead => health != null && health.IsDead;
    public PanicController Panic => panicController;
    public float DashCooldownNormalized =>
        effectiveStats.DashCooldown <= 0f ? 0f : dashCooldownTimer / effectiveStats.DashCooldown;
    [SerializeField] private CharacterStatsConfig config;
    [SerializeField] private ParticleSystem sanityParticleReference;
    [SerializeField] private float sanityParticleMaxEmissionRate = 100f;

    private Stats baseStats;
    private Stats effectiveStats;

    private Sanity sanity;
    private Health health;

    private TimeManager timeManager;

    private float invulnerabilityTime = 0f;

    //movement
    private InputActions inputActions;
    private Rigidbody rb;
    private Transform groundCheck;
    private int groundMask;
    private bool isGrounded = false;
    private float GroundCheckRadius = 0.15f;
    private float moveInputX;
    private float jumpBufferTimer;
    //dash
    private float facingDirection = 1f;
    private bool dashRequested;
    private float dashDirection;
    private float dashTimer;
    private float dashCooldownTimer;

    private PanicController panicController;

    [Header("Sanity Loss Glitch")]
    [Tooltip("Plays when sanity is lost from a hit or pickup (not the passive drain). Auto-found on this object if empty.")]
    [SerializeField] private HitGlitchEffect sanityGlitch;
    [SerializeField, Min(0.01f)] private float sanityGlitchDuration = 0.4f;
    [SerializeField, Range(0f, 1f)] private float sanityGlitchStrength = 1f;

    //Crouching
    [Header("Crouching")]
    [SerializeField, Min(0f)]
    private float stationarySpeedThreshold = 0.1f;

    public bool isCrouching;
    public bool isStationary;
    public bool recoveryInterrupted;


    [Inject]
    public void Construct(TimeManager timeManager, PanicController panicController)
    {
        this.timeManager = timeManager;
        this.panicController = panicController;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (sanityGlitch == null)
            sanityGlitch = GetComponent<HitGlitchEffect>();
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        groundCheck = transform.Find("GroundCheck");
        groundMask = LayerMask.GetMask("Ground");
        if (groundCheck == null) Debug.LogError("PlayerController: child 'GroundCheck' not found.", this);

        inputActions = config.InputActions;
        baseStats = config.BaseStats;
        effectiveStats = baseStats;

        sanity = new Sanity(effectiveStats.MaxSanity);
        health = new Health(effectiveStats.MaxHealth, effectiveStats.MaxHealth * .5f);
    }

    private void OnEnable()
    {
        if (inputActions.MoveAction != null) inputActions.MoveAction.action.Enable();
        if (inputActions.JumpAction != null) inputActions.JumpAction.action.Enable();
        if (inputActions.DashAction != null) inputActions.DashAction.action.Enable();
        if (inputActions.CrouchAction != null) inputActions.CrouchAction.action.Enable();
    }

    private void OnDisable()
    {//prevent movement after death
        if (inputActions.MoveAction != null) inputActions.MoveAction.action.Disable();
        if (inputActions.JumpAction != null) inputActions.JumpAction.action.Disable();
        if (inputActions.DashAction != null) inputActions.DashAction.action.Disable();
        if (inputActions.CrouchAction != null) inputActions.CrouchAction.action.Disable();

        SetCrouching(false);
        isStationary = false;
    }

    private void Start()
    {
        timeManager.RegisterFrame(this);
        timeManager.RegisterPhysics(this);
        health.OnDeath += HandleDeath;
        sanity.OnChanged += HandleSanityChanged;

        HandleSanityChanged(sanity.Current);
        panicController.StartPanicSystem();
        panicController.OnPanicResolved += HandlePanicResolved;

    }

    private void OnDestroy()
    {
        if (timeManager != null)
        {
            timeManager.UnregisterFrame(this);
            timeManager.UnregisterPhysics(this);
        }
        health.OnDeath -= HandleDeath;
        sanity.OnChanged -= HandleSanityChanged;
        panicController.OnPanicResolved -= HandlePanicResolved;
    }

    private void HandleDeath()
    {
        moveInputX = 0f;
        dashRequested = false;
        dashTimer = 0f;
        jumpBufferTimer = 0f;

        rb.linearVelocity = Vector3.zero;

        Debug.Log("Player has died.");
        Died?.Invoke();
    }

    #region Sanity
    private void HandleSanityChanged(float current)
    {
        panicController.SetSanity(current, sanity.Maximum);
        if (sanityParticleReference != null)
        {
            var emission = sanityParticleReference.emission;
            float sanityRatio = sanity.Maximum > 0f
            ? Mathf.Clamp01((float)current / sanity.Maximum)
            : 0f;

            emission.rateOverTime =
                (1f - sanityRatio) * sanityParticleMaxEmissionRate;
        }
    }
    #endregion

    public bool IsInvulnerable => false;

    public void TakeDamage(float amount)
    {
        if (health.IsDead || invulnerabilityTime > 0f || amount <= 0f)
            return;

        // Set these before health.Add(), which may invoke death listeners.
        invulnerabilityTime = effectiveStats.InvulnerabilityDuration;
        recoveryInterrupted = true;

        health.Add(-amount);
        if (!health.IsDead)
            Damaged?.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount <= 0)
            return;
        health.Add(amount);
    }



    public void Tick(float deltaTime)
    {
        if (!isActiveAndEnabled || health.IsDead)
            return;

        ReadInput();

        // Passive drain goes straight to Sanity so it doesn't trigger the hit glitch every frame.
        var passiveDrain = effectiveStats.SanityDrainPerSecond * deltaTime;
        if (passiveDrain > 0f)
            sanity.Add(-passiveDrain);

        invulnerabilityTime = Mathf.Max(
            0f,
            invulnerabilityTime - deltaTime
        );

        UpdateRecovery(deltaTime);
    }

    private void ReadInput()
    {
        moveInputX = inputActions.MoveAction != null
            ? inputActions.MoveAction.action.ReadValue<Vector2>().x
            : 0f;

        bool crouchHeld = inputActions.CrouchAction != null &&
            inputActions.CrouchAction.action.IsPressed();

        SetCrouching(crouchHeld);

        if (inputActions.DashAction != null &&
            inputActions.DashAction.action.WasPressedThisFrame())
        {
            dashRequested = true;
        }

        if (isCrouching)
        {
            moveInputX = 0f;
            jumpBufferTimer = 0f;
            return;
        }

        if (Mathf.Abs(moveInputX) > 0.01f)
            facingDirection = Mathf.Sign(moveInputX);

        if (inputActions.JumpAction != null &&
            inputActions.JumpAction.action.WasPressedThisFrame())
        {
            jumpBufferTimer = effectiveStats.JumpBufferTime;
        }
    }

    public void FixedTick(float fixedDeltaTime)
    {
        if (!isActiveAndEnabled || health.IsDead)
            return;

        CheckGround();

        jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - fixedDeltaTime);
        dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - fixedDeltaTime);

        TryStartDash();

        Vector3 velocity = rb.linearVelocity;

        if (dashTimer > 0f)
        {
            velocity = HandleDash(velocity, fixedDeltaTime);
        }
        else
        {
            velocity.x = HandleHorizontal(velocity.x, fixedDeltaTime);
            velocity.y = HandleVertical(velocity.y, fixedDeltaTime);
        }
        velocity.z = 0f;
        rb.linearVelocity = velocity;
    }


    private void TryStartDash()
    {
        bool wanted = dashRequested;
        dashRequested = false;

        if (!wanted || dashTimer > 0f || dashCooldownTimer > 0f)
            return;

        recoveryInterrupted = true;

        dashDirection = facingDirection;
        dashTimer = effectiveStats.DashDuration;
        dashCooldownTimer = effectiveStats.DashCooldown;
    }

    private Vector3 HandleDash(Vector3 velocity, float dt)
    {
        dashTimer -= dt;

        velocity.x = dashDirection * effectiveStats.DashSpeed;
        velocity.y = 0f;

        if (dashTimer <= 0f) velocity.x = dashDirection * effectiveStats.MoveSpeed;

        return velocity;
    }

    private float HandleHorizontal(float vx, float dt)
    {
        float target = moveInputX * effectiveStats.MoveSpeed;
        bool hasInput = Mathf.Abs(moveInputX) > 0.01f;

        float rate = isGrounded
            ? (hasInput ? effectiveStats.GroundAcceleration : effectiveStats.GroundDeceleration)
            : (hasInput ? effectiveStats.AirAcceleration : effectiveStats.AirDeceleration);

        return Mathf.MoveTowards(vx, target, rate * dt);
    }

    private float HandleVertical(float vy, float dt)
    {
        if (jumpBufferTimer > 0f && isGrounded)
        {
            vy = effectiveStats.JumpForce;
            jumpBufferTimer = 0f;
        }

        //multiply vert speed when falling but cap it
        float g = effectiveStats.Gravity * (vy < 0f ? effectiveStats.FallGravityMultiplier : 1f);
        return Mathf.Max(vy - g * dt, -effectiveStats.MaxFallSpeed);
    }


    private void CheckGround()
    {
        if (groundCheck == null) return;
        isGrounded = Physics.CheckSphere(groundCheck.position, GroundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
    }

    public void DrainSanity(float amount)
    {
        if (amount <= 0)
            return;
        sanity.Add(-amount);
        if (sanityGlitch != null)
            sanityGlitch.Play(sanityGlitchDuration, sanityGlitchStrength);
    }
    public void RecoverSanity(float amount)
    {
        if (amount <= 0)
            return;
        sanity.Add(amount);
    }
    public void InterruptRecovery()
    {
        recoveryInterrupted = true;
    }

    public void SetCrouching(bool crouching)
    {
        isCrouching = crouching;

        if (!crouching)
            recoveryInterrupted = false;
    }

    public void SetStationary(bool stationary)
    {
        isStationary = stationary;
    }
    private void UpdateRecovery(float deltaTime)
    {
        isStationary =
            isGrounded &&
            dashTimer <= 0f &&
            Mathf.Abs(rb.linearVelocity.x) <= stationarySpeedThreshold;

        if (health.IsDead ||
            !isCrouching ||
            !isStationary ||
            recoveryInterrupted ||
            health.Current >= health.Maximum)
        {
            return;
        }

        Heal(effectiveStats.HealthRecoveryPerSecond * deltaTime);
    }

    private void HandlePanicResolved(PanicResult result)
    {
        if (result == PanicResult.Success)
            RecoverSanity(effectiveStats.sanityReward);
    }
}