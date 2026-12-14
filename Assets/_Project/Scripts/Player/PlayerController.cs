/*
 * Program:        Echoes of Guilt
 * File:           PlayerController.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Main player component: movement, jump, dash, crouch-to-heal, health, sanity and damage.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-01  Ernest Kukurudziak          base move
 *   2026-11-01  Ernest Kukurudziak          jump
 *   2026-11-05  Ernest Kukurudziak          change jumping, add dash
 *   2026-11-07  Yu-Hsuan Chen               Add Level1 Volume Profile and some platforms. Also Continuous Collision mode on PlayerController
 *   2026-11-07  Luis Eduardo Orjuela Rojas  Create initial sanity challenge, recover of health, time change and fail triggers to sanity
 *   2026-11-10  Yu-Hsuan Chen               Add Level1Boss telegraph and attack vfx
 *   2026-11-11  Yu-Hsuan Chen               Add Boss model and animations
 *   2026-11-11  Chiayi Lin                  Add EndMenu
 *   2026-11-12  Siying Li                   Add HUD hp, sanity bars, message box
 *   2026-11-12  Chiayi Lin                  Stop mini game while game over, and setting health recover and sanity reward
 *   2026-11-12  Yu-Hsuan Chen               Add player animations
 *   2026-11-12  Luis Eduardo Orjuela Rojas  Create Sanity Feedback
 *   2026-11-16  Yu-Hsuan Chen               Add speed modifiers and dash invulnerability for Level2 boss
 *   2026-11-18  Yu-Hsuan Chen               Implement Level2 Boss and eye logic
 *   2026-11-19  Yu-Hsuan Chen               No input or sanity drain until the fight starts (after the boss intro)
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Fixng panic control UI in both levels
 *   2026-11-30  Yu-Hsuan Chen               Fix edge sliding, wider ground check, add coyote time
 *   2026-12-02  Siying Li                   Dodge sound
 *   2026-12-02  Chiayi Lin                  Difficulty damage multiplier and health / sanity carried between bosses
 *   2026-12-03  Yu-Hsuan Chen               Add keyboard/controller input to mini games
 *   2026-12-03  Chiayi Lin                  Add difficulty effect
 *   2026-12-04  Siying Li                   Death sound
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 *   2026-12-06  Ernest Kukurudziak          Added cutscenes 2 and 3, between level scene
 */
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
// External code: VContainer (hadashiA, MIT) - injects TimeManager, PanicController and the encounter events.
using VContainer;

/// <summary>Main player component: 2.5D movement, health, sanity, damage and crouch healing.</summary>
public class PlayerController : MonoBehaviour, IDamageable, IFrameTick, IPhysicsTick, ISanityModifiable, IHealable,
    IMovementModifiable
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
    /// <summary>False during the boss intro, a panic challenge, and after death: the player can't act.</summary>
    public bool CanAct => FightStarted && !IsDead && !InChallenge;
    public float DashCooldownNormalized =>
        effectiveStats.DashCooldown <= 0f ? 0f : dashCooldownTimer / effectiveStats.DashCooldown;
    [SerializeField] private CharacterStatsConfig config;
    // GUI: particle effect around the player that gets stronger as sanity drops (visual feedback for low sanity).
    [SerializeField] private ParticleSystem sanityParticleReference;
    [SerializeField] private float sanityParticleMaxEmissionRate = 100f;

    private Stats baseStats;
    private Stats effectiveStats;

    private Sanity sanity;
    private Health health;

    private TimeManager timeManager;
    private DifficultySettings difficulty;
    private PlayerCarryOver carryOver;

    private float invulnerabilityTime = 0f;

    // Slows applied by hazards (e.g. grasping shadows); scales the walking speed only, not the dash.
    private readonly SpeedModifierStack speedModifiers = new();

    //movement
    private InputActions inputActions;
    private Rigidbody rb;
    private Collider bodyCollider;
    private int groundMask;
    private bool isGrounded = false;
    // True when there is ground right below the body's center (false while hanging over a ledge).
    private bool centerSupported = false;
    private float moveInputX;
    private float jumpBufferTimer;
    private float coyoteTimer;
    //dash
    private float facingDirection = 1f;
    private bool dashRequested;
    private float dashDirection;
    private float dashTimer;
    private float dashCooldownTimer;

    private PanicController panicController;
    private IEncounterEvents encounterEvents;

    /// <summary>False during the boss intro: the player can't act and sanity doesn't drain yet.</summary>
    private bool FightStarted => encounterEvents == null || encounterEvents.IsStarted;

    /// <summary>True while a panic minigame is on screen: its keyboard/gamepad input must not move the player.</summary>
    private bool InChallenge => panicController != null && panicController.State == PanicState.Challenge;

    // GUI: glitch shader feedback when sanity is lost from a hit or pickup.
    [Header("Sanity Loss Glitch")]
    [Tooltip("Plays when sanity is lost from a hit or pickup (not the passive drain). Auto-found on this object if empty.")]
    [SerializeField] private HitGlitchEffect sanityGlitch;
    [SerializeField, Min(0.01f)] private float sanityGlitchDuration = 0.4f;
    [SerializeField, Range(0f, 1f)] private float sanityGlitchStrength = 1f;

    [Header("Ground Check")]
    [Tooltip("Width of the ground check as a fraction of the collider's width. Below 1 so walls are not counted as ground.")]
    [SerializeField, Range(0f, 1f)] private float groundCheckWidth = 0.9f;
    [Tooltip("How far above/below the feet the ground check reaches.")]
    [SerializeField, Min(0.001f)] private float groundCheckSkin = 0.05f;

    [Header("Crouching")]
    [SerializeField, Min(0f)]
    private float stationarySpeedThreshold = 0.1f;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip dodgeSfx;
    [SerializeField] private AudioClip deathSfx;

    public bool isCrouching;
    public bool isStationary;
    public bool recoveryInterrupted;
    
    public PanicController PanicController => panicController;


    // VContainer calls this after creation.
    /// <summary>Receives the services the player needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IObjectResolver resolver,
        DifficultySettings difficulty, PlayerCarryOver carryOver)
    {
        this.difficulty = difficulty;
        this.carryOver = carryOver;
        this.timeManager = timeManager;
        resolver.TryResolve(out panicController);
        resolver.TryResolve(out encounterEvents);
    }

    /// <summary>Sets up the Rigidbody, the ground check, and the health and sanity models.</summary>
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (sanityGlitch == null)
            sanityGlitch = GetComponent<HitGlitchEffect>();
        // Lock rotation and Z so the player stays on the 2.5D plane; gravity is applied by this script.
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        // The body collider lives on the "Capsule" child.
        bodyCollider = GetComponentInChildren<CapsuleCollider>();
        groundMask = LayerMask.GetMask("Ground");
        if (bodyCollider == null) Debug.LogError("PlayerController: no Collider found for the ground check.", this);

        inputActions = config.InputActions;
        baseStats = config.BaseStats;
        effectiveStats = baseStats;

        sanity = new Sanity(effectiveStats.MaxSanity);
        // The player starts at half health and must crouch to heal.
        health = new Health(effectiveStats.MaxHealth, effectiveStats.MaxHealth);
    }

    /// <summary>Enables the input actions.</summary>
    private void OnEnable()
    {
        if (inputActions.MoveAction != null) inputActions.MoveAction.action.Enable();
        if (inputActions.JumpAction != null) inputActions.JumpAction.action.Enable();
        if (inputActions.DashAction != null) inputActions.DashAction.action.Enable();
        if (inputActions.CrouchAction != null) inputActions.CrouchAction.action.Enable();
    }

    /// <summary>Disables input (e.g. after death) and stops crouching.</summary>
    private void OnDisable()
    {//prevent movement after death
        if (inputActions.MoveAction != null) inputActions.MoveAction.action.Disable();
        if (inputActions.JumpAction != null) inputActions.JumpAction.action.Disable();
        if (inputActions.DashAction != null) inputActions.DashAction.action.Disable();
        if (inputActions.CrouchAction != null) inputActions.CrouchAction.action.Disable();

        SetCrouching(false);
        isStationary = false;
    }

    /// <summary>Registers ticks and subscribes to events. EncounterFlow starts the panic system when the fight begins.</summary>
    private void Start()
    {
        if (panicController != null) panicController.OnPanicResolved += HandlePanicResolved;

        timeManager.RegisterFrame(this);
        timeManager.RegisterPhysics(this);
        health.OnDeath += HandleDeath;
        sanity.OnChanged += HandleSanityChanged;

        ApplyCarryOver();
        HandleSanityChanged(sanity.Current);
    }

    /// <summary>Unregisters ticks and events.</summary>
    private void OnDestroy()
    {
        if (panicController != null) panicController.OnPanicResolved -= HandlePanicResolved;

        if (timeManager != null)
        {
            timeManager.UnregisterFrame(this);
            timeManager.UnregisterPhysics(this);
        }
        health.OnDeath -= HandleDeath;
        sanity.OnChanged -= HandleSanityChanged;
    }

    /// <summary>Stops all movement and raises Died.</summary>
    private void HandleDeath()
    {
        moveInputX = 0f;
        dashRequested = false;
        dashTimer = 0f;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        speedModifiers.Clear();

        rb.linearVelocity = Vector3.zero;

        if (sfxSource != null && deathSfx != null)
            sfxSource.PlayOneShot(deathSfx);

        Debug.Log("Player has died.");
        Died?.Invoke();
    }

    #region Sanity
    /// <summary>Updates the panic chance and the low-sanity particles.</summary>
    private void HandleSanityChanged(float current)
    {
        if (panicController != null)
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

    // Only the dash counts here: hazards that see this let the player pass through (see ProjectileBase).
    // The short after-hit window below is separate, so normal projectiles still despawn on a just-hit player.
    public bool IsInvulnerable => effectiveStats.DashGrantsInvulnerability && dashTimer > 0f;

    /// <summary>Takes damage unless dead, dashing with invulnerability, or still in the hit invulnerability window.</summary>
    public void TakeDamage(float amount)
    {
        // Difficulty: Easy 0.8x, Medium 1x, Hard 1.5x (DifficultyConfig).
        if (difficulty != null)
            amount *= difficulty.Rules.damageMultiplier;

        if (health.IsDead || IsInvulnerable || invulnerabilityTime > 0f || amount <= 0f)
            return;

        // Set these before health.Add(), which may invoke death listeners.
        invulnerabilityTime = effectiveStats.InvulnerabilityDuration;
        recoveryInterrupted = true;

        health.Add(-amount);
        if (!health.IsDead)
            Damaged?.Invoke();
    }

    /// <summary>Applies the health and sanity carried over from the previous boss, if any.</summary>
    private void ApplyCarryOver()
    {
        if (carryOver == null || !carryOver.TryGet(SceneManager.GetActiveScene().name, out float startHealth, out float startSanity))
            return;

        health.Add(startHealth - health.Current);
        sanity.Add(startSanity - sanity.Current);
    }

    /// <summary>Restores health.</summary>
    public void Heal(float amount)
    {
        if (amount <= 0)
            return;
        health.Add(amount);
    }



    /// <summary>Reads input, applies passive sanity drain, counts down invulnerability and updates healing.</summary>
    public void Tick(float deltaTime)
    {
        if (!isActiveAndEnabled || health.IsDead)
            return;

        // Boss intro: stand still (gravity still runs in FixedTick), no drain or healing yet.
        if (!FightStarted)
        {
            ClearInput();
            coyoteTimer = 0f;
            return;
        }

        // Panic challenge: the minigame owns the keyboard/gamepad; drain and recovery keep running.
        if (InChallenge)
            ClearInput();
        else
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

    /// <summary>Drops all buffered movement input (boss intro, panic challenge).</summary>
    private void ClearInput()
    {
        moveInputX = 0f;
        dashRequested = false;
        jumpBufferTimer = 0f;
        SetCrouching(false);
    }

    /// <summary>Reads move, crouch, dash and jump input; crouching blocks moving and jumping.</summary>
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

    /// <summary>Physics step: ground check, timers, dash, then horizontal and vertical movement.</summary>
    public void FixedTick(float fixedDeltaTime)
    {
        if (!isActiveAndEnabled || health.IsDead)
            return;

        CheckGround();

        // Coyote time: a jump still works for a moment after leaving the ground.
        coyoteTimer = isGrounded
            ? effectiveStats.CoyoteTime
            : Mathf.Max(0f, coyoteTimer - fixedDeltaTime);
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


    /// <summary>Starts a dash if requested and the cooldown is ready.</summary>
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

        if (sfxSource != null && dodgeSfx != null)
            sfxSource.PlayOneShot(dodgeSfx);
    }

    /// <summary>Moves at dash speed with no gravity until the dash ends.</summary>
    private Vector3 HandleDash(Vector3 velocity, float dt)
    {
        dashTimer -= dt;

        velocity.x = dashDirection * effectiveStats.DashSpeed;
        velocity.y = 0f;

        if (dashTimer <= 0f) velocity.x = dashDirection * effectiveStats.MoveSpeed;

        return velocity;
    }

    /// <summary>Accelerates towards the input speed (different rates on ground and in the air).</summary>
    private float HandleHorizontal(float vx, float dt)
    {
        float target = moveInputX * effectiveStats.MoveSpeed * speedModifiers.Multiplier;
        bool hasInput = Mathf.Abs(moveInputX) > 0.01f;

        float rate = isGrounded
            ? (hasInput ? effectiveStats.GroundAcceleration : effectiveStats.GroundDeceleration)
            : (hasInput ? effectiveStats.AirAcceleration : effectiveStats.AirDeceleration);

        return Mathf.MoveTowards(vx, target, rate * dt);
    }

    /// <summary>Applies a buffered jump (with coyote time), ledge hold and capped gravity.</summary>
    private float HandleVertical(float vy, float dt)
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            vy = effectiveStats.JumpForce;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            return vy;
        }

        // Ledge hold: feet still on the platform but the center is past the edge.
        // Skipping gravity here stops the rounded capsule from being pushed off the corner.
        if (isGrounded && !centerSupported && vy <= 0f)
            return 0f;

        //multiply vert speed when falling but cap it
        float g = effectiveStats.Gravity * (vy < 0f ? effectiveStats.FallGravityMultiplier : 1f);
        return Mathf.Max(vy - g * dt, -effectiveStats.MaxFallSpeed);
    }


    /// <summary>Checks for ground under the feet and right below the body's center.</summary>
    private void CheckGround()
    {
        if (bodyCollider == null) return;

        var bounds = bodyCollider.bounds;
        var feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        var halfExtents = new Vector3(
            bounds.extents.x * groundCheckWidth,
            groundCheckSkin,
            bounds.extents.z * groundCheckWidth);

        isGrounded = Physics.CheckBox(feet, halfExtents, Quaternion.identity, groundMask, QueryTriggerInteraction.Ignore);
        centerSupported = isGrounded && Physics.Raycast(
            bounds.center, Vector3.down, bounds.extents.y + groundCheckSkin, groundMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Drains sanity and plays the glitch effect.</summary>
    public void DrainSanity(float amount)
    {
        if (amount <= 0)
            return;
        sanity.Add(-amount);
        if (sanityGlitch != null)
            sanityGlitch.Play(sanityGlitchDuration, sanityGlitchStrength);
    }
    /// <summary>Restores sanity.</summary>
    public void RecoverSanity(float amount)
    {
        if (amount <= 0)
            return;
        sanity.Add(amount);
    }
    /// <summary>Applies a hazard's slow (see <see cref="SpeedModifierStack"/> for how slows combine).</summary>
    public void AddSpeedModifier(object source, float multiplier) => speedModifiers.Set(source, multiplier);

    /// <summary>Removes a hazard's slow.</summary>
    public void RemoveSpeedModifier(object source) => speedModifiers.Remove(source);

    /// <summary>Stops crouch healing until the player crouches again.</summary>
    public void InterruptRecovery()
    {
        recoveryInterrupted = true;
    }

    /// <summary>Sets crouching; releasing crouch clears the interruption.</summary>
    public void SetCrouching(bool crouching)
    {
        isCrouching = crouching;

        if (!crouching)
            recoveryInterrupted = false;
    }

    /// <summary>Sets the stationary flag.</summary>
    public void SetStationary(bool stationary)
    {
        isStationary = stationary;
    }
    /// <summary>Heals over time while crouching, grounded, still and not interrupted.</summary>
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

    /// <summary>Gives the sanity reward after a successful panic challenge.</summary>
    private void HandlePanicResolved(PanicResult result)
    {
        if (result == PanicResult.Success)
            RecoverSanity(effectiveStats.sanityReward);
    }
}