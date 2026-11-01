using UnityEngine;
using VContainer;

public class PlayerController : MonoBehaviour, IDamageable, IFrameTick, ISanityModifiable, IHealable
{
    public Faction Faction => Faction.Player;
    [SerializeField] private CharacterStatsConfig config;

    private Stats baseStats;
    private Stats effectiveStats;

    private Sanity sanity;
    private Health health;

    private TimeManager timeManager;
    
    private float invulnerabilityTime = 0f;


    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    private void Awake()
    {
        baseStats = config.BaseStats;
        effectiveStats = baseStats;

        sanity = new Sanity(effectiveStats.MaxSanity);
        health = new Health(effectiveStats.MaxHealth);
        health.OnDeath += HandleDeath;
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
        DrainSanity(
            effectiveStats.SanityDrainPerSecond * deltaTime
        );

        if(invulnerabilityTime > 0f)
        {
            invulnerabilityTime -= deltaTime;
        }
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
}