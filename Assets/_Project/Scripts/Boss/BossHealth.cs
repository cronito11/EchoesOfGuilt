using System;
using UnityEngine;
using VContainer;

public sealed class BossHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private BossData bossData;
    [SerializeField] private Faction faction = Faction.Enemy;

    private Health health;

    public Faction Faction => faction;
    public float NormalizedHealth => health == null ? 0f : health.Current / health.Maximum;
    public bool IsInvulnerable { get; set; }
    public event Action Damaged;
    public event Action Died;

    private IScoreService scoreService;
    private EncounterTimer encounterTimer;

    [Inject]
    public void Construct(IScoreService scoreService, EncounterTimer encounterTimer)
    {
        this.scoreService = scoreService;
        this.encounterTimer = encounterTimer;
    }

    private void Awake()
    {
        if (bossData == null)
            throw new System.InvalidOperationException($"{nameof(BossHealth)} requires boss data.");

        health = new Health(bossData.maxHealth);
        health.OnDeath += HandleDeath;
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;
    }

    public void TakeDamage(float amount)
    {
        if (IsInvulnerable || health == null || health.IsDead || amount <= 0f)
            return;

        health.Add(-amount);
        Damaged?.Invoke();
    }

    private void HandleDeath()
    {
        Debug.Log($"{name} has died.");
        scoreService.AddBossClearScore();
        encounterTimer.Stop();
        Died?.Invoke();
    }

    [ContextMenu("Debug/Damage 25%")]
    private void DebugDamage()
        => TakeDamage(health == null ? 0f : health.Maximum * 0.25f);
}
