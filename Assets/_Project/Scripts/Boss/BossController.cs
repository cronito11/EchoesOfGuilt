using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

public sealed class BossController : MonoBehaviour, IBossContext, IFrameTick
{
    [SerializeField] private BossData data;
    [SerializeField] private BossHealth health;
    [Tooltip("Optional. Drives the boss model's Animator from the state machine.")]
    [SerializeField] private BossAnimator anim;
    // [SerializeField] private Transform firePoint;
    [SerializeField] private Transform player;
    [SerializeField] private Vector3 arenaCenter;
    [SerializeField] private Vector3 arenaSize = new(10f, 5f, 0f);
    [SerializeField] private BossTelegraph telegraphPrefab;
    [Tooltip("Child object shown while the boss is invulnerable (intro, phase transitions). Keep it inactive.")]
    [SerializeField] private GameObject invulnerableShield;
    [SerializeField] private string currentStatusDebug;

    private readonly List<ProjectileBase> hazards = new();
    private readonly List<BossTelegraph> telegraphs = new();
    private TimeManager timeManager;
    private IObjectPoolService pool;
    private PickupSpawner pickupSpawner;
    private IBossState state;
    private IBossState pendingState;
    private int phaseIndex;
    private bool defeated;
    private bool standingDown;
    private PlayerController playerController;

    public BossData Data => data;
    public BossHealth Health => health;
    public BossAnimator Anim => anim;
    public Transform Player => player;
    // public Transform FirePoint => firePoint;
    public Vector3 ArenaCenter => arenaCenter;
    public Vector3 ArenaSize => arenaSize;
    public IObjectPoolService Pool => pool;
    public BossPhaseData CurrentPhase =>
        data != null && data.phases != null && phaseIndex < data.phases.Length ? data.phases[phaseIndex] : null;
    public BossAttackRun CurrentAttack { get; set; }
    public int PhaseIndex => phaseIndex;
    public event Action<int> PhaseChanged;

    [Inject]
    public void Construct(TimeManager timeManager, IObjectPoolService pool, PickupSpawner pickupSpawner)
    {
        this.timeManager = timeManager;
        this.pool = pool;
        this.pickupSpawner = pickupSpawner;
    }

    private void Start()
    {
        if (data == null || health == null || data.phases == null || data.phases.Length == 0)
            throw new InvalidOperationException($"{nameof(BossController)} requires boss data, health, and phases.");
        if (telegraphPrefab == null)
            Debug.LogWarning($"{nameof(BossController)} has no telegraph prefab; attack warnings will not be shown.", this);
        SetShieldVisible(false);
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        playerController = player != null ? player.GetComponent<PlayerController>() : null;
        if (playerController != null)
            playerController.Died += OnPlayerDied;
        timeManager.RegisterFrame(this);
        // State changes apply on the next Tick, so protect the boss now rather than a frame later.
        health.IsInvulnerable = true;
        ChangeState(new BossIntroductionState(this));
    }

    private void OnDestroy()
    {
        if (timeManager != null) timeManager.UnregisterFrame(this);
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
        if (playerController != null)
            playerController.Died -= OnPlayerDied;
    }

    public void Tick(float deltaTime)
    {
        if (pendingState != null)
        {
            state?.Exit();
            state = pendingState;
            pendingState = null;
            state.Enter();
        }
        state?.Tick(deltaTime);
        for (var i = 0; i < telegraphs.Count; i++)
            if (telegraphs[i] != null)
                telegraphs[i].Tick(deltaTime);
        currentStatusDebug = state?.GetType().Name;
    }

    public void ChangeState(IBossState next)
    {
        if (!defeated && !standingDown && next != null)
            pendingState = next;
    }

    private void OnDamaged()
    {
        if (standingDown) return;
        var next = phaseIndex;
        for (var i = phaseIndex + 1; i < data.phases.Length; i++)
            if (health.NormalizedHealth <= data.phases[i].enterAtHealthRatio)
                next = i;
        if (!defeated && anim != null) anim.PlayHit();
        if (next == phaseIndex) return;
        phaseIndex = next;
        pickupSpawner?.OnBossPhaseChanged(phaseIndex);
        PhaseChanged?.Invoke(phaseIndex);
        // Block further hits immediately: the transition state only enters on the next Tick, and other
        // projectiles landing this frame would otherwise carry damage past the threshold (or skip a phase).
        health.IsInvulnerable = data.invulnerableDuringTransition;
        ChangeState(new BossPhaseTransitionState(this));
    }

    private void OnPlayerDied()
    {
        // Stop attacking while the player's death animation plays.
        if (defeated || standingDown) return;
        standingDown = true;
        pendingState = new BossStandDownState(this);
    }

    private void OnDied()
    {
        defeated = true;
        if (anim != null) anim.PlayDeath();
        pendingState = new BossDefeatedState(this);
    }

    public ProjectileBase FireHazard(ProjectileAttackData attack, Vector3 position, Quaternion rotation)
    {
        hazards.RemoveAll(h => h == null || !h.gameObject.activeSelf);
        if (pool == null || attack == null)
            return null;
        var hazard = pool.FireProjectile(attack, position, rotation, Faction.Enemy);
        hazards.Add(hazard);
        return hazard;
    }

    public void DespawnHazard(ProjectileBase hazard)
    {
        if (hazard == null)
            return;
        hazards.Remove(hazard);
        if (hazard.gameObject.activeSelf)
            pool.Despawn(hazard);
    }

    public void ClearHazards()
    {
        foreach (var hazard in hazards)
            if (hazard != null && hazard.gameObject.activeSelf)
                pool.Despawn(hazard);
        hazards.Clear();
    }

    public BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration, BossTelegraph prefab = null)
    {
        var source = prefab != null ? prefab : telegraphPrefab;
        if (pool == null || source == null)
            return null;
        var telegraph = pool.Spawn(source, center, Quaternion.identity);
        telegraph.Show(center, size, duration);
        telegraphs.Add(telegraph);
        return telegraph;
    }

    public void ClearTelegraphs()
    {
        foreach (var telegraph in telegraphs)
            if (telegraph != null && telegraph.gameObject.activeSelf)
                pool.Despawn(telegraph);
        telegraphs.Clear();
    }

    public void SetShieldVisible(bool visible)
    {
        if (invulnerableShield != null)
            invulnerableShield.SetActive(visible);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(arenaCenter, arenaSize);
        CurrentAttack?.DrawGizmos();
    }
}
