using System.Collections.Generic;
using UnityEngine;
using VContainer;

public sealed class BossController : MonoBehaviour, IBossContext, IFrameTick
{
    [SerializeField] private BossData data;
    [SerializeField] private BossHealth health;
    // [SerializeField] private Transform firePoint;
    [SerializeField] private Transform player;
    [SerializeField] private Vector3 arenaCenter;
    [SerializeField] private Vector3 arenaSize = new(10f, 5f, 0f);
    [SerializeField] private BossTelegraph telegraphPrefab;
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

    public BossData Data => data;
    public BossHealth Health => health;
    public Transform Player => player;
    // public Transform FirePoint => firePoint;
    public Vector3 ArenaCenter => arenaCenter;
    public Vector3 ArenaSize => arenaSize;
    public IObjectPoolService Pool => pool;
    public BossPhaseData CurrentPhase =>
        data != null && data.phases != null && phaseIndex < data.phases.Length ? data.phases[phaseIndex] : null;
    public BossAttackRun CurrentAttack { get; set; }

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
            throw new System.InvalidOperationException($"{nameof(BossController)} requires boss data, health, and phases.");
        if (telegraphPrefab == null)
            Debug.LogWarning($"{nameof(BossController)} has no telegraph prefab; attack warnings will not be shown.", this);
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        timeManager.RegisterFrame(this);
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
        if (!defeated && next != null)
            pendingState = next;
    }

    private void OnDamaged()
    {
        var next = phaseIndex;
        for (var i = phaseIndex + 1; i < data.phases.Length; i++)
            if (health.NormalizedHealth <= data.phases[i].enterAtHealthRatio)
                next = i;
        if (next == phaseIndex) return;
        phaseIndex = next;
        pickupSpawner?.OnBossPhaseChanged(phaseIndex);
        ChangeState(new BossPhaseTransitionState(this));
    }

    private void OnDied()
    {
        defeated = true;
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

    public void ClearHazards()
    {
        foreach (var hazard in hazards)
            if (hazard != null && hazard.gameObject.activeSelf)
                pool.Despawn(hazard);
        hazards.Clear();
    }

    public BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration)
    {
        if (pool == null || telegraphPrefab == null)
            return null;
        var telegraph = pool.Spawn(telegraphPrefab, center, Quaternion.identity);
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

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(arenaCenter, arenaSize);
        CurrentAttack?.DrawGizmos();
    }
}
