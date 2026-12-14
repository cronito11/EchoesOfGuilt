/*
 * Program:        Echoes of Guilt
 * File:           BossHealth.cs
 * Author:         Chiayi Lin
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    Boss health component: damage, invulnerability, events and boss-clear score.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-01  Chiayi Lin                  Add attack
 *   2026-11-01  Siying Li                   Add Scoring
 *   2026-11-07  Chiayi Lin                  Add boss state machine
 *   2026-11-11  Chiayi Lin                  Add EndMenu
 *   2026-12-02  Siying Li                   Boss hit sound
 *   2026-12-04  Siying Li                   Hit sound can change per phase
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 */
using System;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects the score service and encounter timer.
using VContainer;

/// <summary>Boss health. Receives damage from player projectiles and awards the boss-clear score on death.</summary>
public sealed class BossHealth : MonoBehaviour, IDamageable, IHealable
{
    [SerializeField] private BossData bossData;
    [SerializeField] private Faction faction = Faction.Enemy;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip hitSfx;

    private Health health;

    public Faction Faction => faction;
    public float NormalizedHealth => health == null ? 0f : health.Current / health.Maximum;
    public bool IsInvulnerable { get; set; }
    public AudioClip HitSfx { set => hitSfx = value; }
    public event Action Damaged;
    public event Action Died;

    private IScoreService scoreService;

    // VContainer calls this after creation.
    /// <summary>Receives the score service and encounter timer.</summary>
    [Inject]
    public void Construct(IScoreService scoreService, EncounterTimer encounterTimer)
    {
        this.scoreService = scoreService;
    }

    /// <summary>Creates the health model from the boss data.</summary>
    private void Awake()
    {
        if (bossData == null)
            throw new System.InvalidOperationException($"{nameof(BossHealth)} requires boss data.");

        health = new Health(bossData.maxHealth);
        health.OnDeath += HandleDeath;
    }

    /// <summary>Unsubscribes from the death event.</summary>
    private void OnDestroy()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;
    }

    /// <summary>Applies damage unless invulnerable or already dead.</summary>
    public void TakeDamage(float amount)
    {
        if (IsInvulnerable || health == null || health.IsDead || amount <= 0f)
            return;

        health.Add(-amount);
        if (sfxSource != null && hitSfx != null)
            sfxSource.PlayOneShot(hitSfx);
        Damaged?.Invoke();
    }

    /// <summary>Awards the boss-clear score and raises Died.</summary>
    private void HandleDeath()
    {
        Debug.Log($"{name} has died.");
        scoreService.AddBossClearScore();
        Died?.Invoke();
    }

    /// <summary>Debug helper (Inspector context menu): deals 25% of max health.</summary>
    [ContextMenu("Debug/Damage 25%")]
    private void DebugDamage()
        => TakeDamage(health == null ? 0f : health.Maximum * 0.25f);

    /// <summary>Restores health and refreshes listeners.</summary>
    public void Heal(float amount)
    {
        health.Add(amount);
        Damaged?.Invoke();
    }
}
