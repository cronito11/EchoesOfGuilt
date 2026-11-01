using UnityEngine;

public sealed class BossHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private CharacterStatsConfig config;
    [SerializeField] private Faction faction = Faction.Enemy;

    private Health health;

    public Faction Faction => faction;

    private void Awake()
    {
        if (config == null)
            throw new System.InvalidOperationException($"{nameof(BossHealth)} requires a character stats config.");

        health = new Health(config.BaseStats.MaxHealth);
        health.OnDeath += HandleDeath;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;
    }

    public void TakeDamage(float amount)
    {
        if (amount > 0f)
            health.Add(-amount);
    }

    private void HandleDeath()
    {
        Debug.Log($"{name} has died.");
    }
}
