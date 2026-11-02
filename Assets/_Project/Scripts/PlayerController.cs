using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

public class PlayerController : MonoBehaviour, IDamageable, IFrameTick, ISanityModifiable, IHealable
{
    public Faction Faction => Faction.Player;
    [SerializeField] private CharacterStatsConfig config;

    private InputActions inputActions;
    private Stats baseStats;
    private Stats effectiveStats;

    private Sanity sanity;
    private Health health;

    private TimeManager timeManager;
    private Rigidbody rb;

    private float invulnerabilityTime = 0f;
    private bool isGrounded = false;


    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;

        inputActions = config.InputActions;
        baseStats = config.BaseStats;
        effectiveStats = baseStats;

        sanity = new Sanity(effectiveStats.MaxSanity);
        health = new Health(effectiveStats.MaxHealth);
        health.OnDeath += HandleDeath;
    }

    private void OnEnable()
    {
        if (inputActions.MoveAction != null)
            inputActions.MoveAction.action.Enable();
        if (inputActions.JumpAction != null)
        {
            inputActions.JumpAction.action.performed += OnJumpPressed;
            inputActions.JumpAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (inputActions.MoveAction != null)
            inputActions.MoveAction.action.Disable();
        if (inputActions.JumpAction != null)
        {
            inputActions.JumpAction.action.performed -= OnJumpPressed;
            inputActions.JumpAction.action.Disable();
        }
    }

    private void Start()
    {
        timeManager.RegisterFrame(this);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        health.OnDeath -= HandleDeath;
    }

    private void HandleDeath()
    {
        Debug.Log("Player has died.");
    }

    private void OnJumpPressed(InputAction.CallbackContext context)
    {
        if (isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, effectiveStats.JumpForce, 0f);
        }
    }

    public void TakeDamage(float amount)
    {
        if (invulnerabilityTime > 0 || amount <= 0)
            return;
        health.Add(amount);
        invulnerabilityTime = effectiveStats.InvulnerabilityDuration;
    }
    public void Heal(float amount)
    {
        if(amount <= 0)
            return;
        health.Add(amount);
    }
    public void Tick(float deltaTime)
    {
        HandleMovement();

        DrainSanity(
            effectiveStats.SanityDrainPerSecond * deltaTime
        );

        if(invulnerabilityTime > 0f)
        {
            invulnerabilityTime -= deltaTime;
        }
    }

    private void HandleMovement()
    {
        if (inputActions.MoveAction == null || rb == null)
            return;
        Vector2 moveInput = inputActions.MoveAction.action.ReadValue<Vector2>();
        Vector3 velocity = rb.linearVelocity;
        velocity.x = moveInput.x * effectiveStats.MoveSpeed;
        rb.linearVelocity = velocity;
    }

    public void DrainSanity(float amount)
    {
        if(amount <= 0)
            return;
        sanity.Add(-amount);
    }

    public void RecoverSanity(float amount)
    {
        if (amount <= 0)
            return;
        sanity.Add(amount);
    }

    private void OnCollisionEnter(Collision collision)
    {
        isGrounded = true;
    }

    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
    }    
}