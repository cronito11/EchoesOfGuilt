using System.Collections.Generic;
using UnityEngine;
using VContainer;

public class PickupSpawner : MonoBehaviour, IFrameTick
{
    [SerializeField] private float planeZ;

    [Header("Timed Drops")]
    [SerializeField] private DropTable timedTable;
    [SerializeField] private float interval = 10f;
    [SerializeField] private int maxTimedActive = 3;
    [SerializeField] private Vector3 areaCenter;
    [SerializeField] private Vector3 areaSize = new(10f, 5f, 0f);

    [Header("Boss Phase Drops")]
    [SerializeField] private DropTable[] phaseRewards;

    private readonly List<PickupBase> timedActive = new();

    private IObjectPoolService pool;
    private TimeManager timeManager;
    private IEncounterEvents encounterEvents;

    private float timer;
    private bool stopped;

    [Inject]
    public void Construct(IObjectPoolService pool, TimeManager timeManager, IEncounterEvents encounterEvents)
    {
        this.pool = pool;
        this.timeManager = timeManager;
        this.encounterEvents = encounterEvents;
    }

    private void Start()
    {
        timeManager.RegisterFrame(this);
        encounterEvents.PlayerDefeated += StopSpawning;
        encounterEvents.BossDefeated += StopSpawning;
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        if (encounterEvents != null)
        {
            encounterEvents.PlayerDefeated -= StopSpawning;
            encounterEvents.BossDefeated -= StopSpawning;
        }
    }

    public void StopSpawning() => stopped = true;

    public PickupBase Spawn(PickupBase prefab, Vector3 position)
    {
        position.z = planeZ;
        // TODO: add visual on spawn
        return pool.Spawn(prefab, position, prefab.transform.rotation);
    }

    public PickupBase SpawnFromTable(DropTable table, Vector3 position)
    {
        var prefab = table?.Roll();
        return prefab != null ? Spawn(prefab, position) : null;
    }

    public void Tick(float deltaTime)
    {
        if (stopped || interval <= 0f)
            return;

        timer += deltaTime;
        if (timer < interval)
            return;

        timer = 0f;
        timedActive.RemoveAll(p => p == null || !p.gameObject.activeInHierarchy);
        if (timedActive.Count >= maxTimedActive)
            return;

        var pickup = SpawnFromTable(timedTable, RandomPointInArea());
        if (pickup != null)
            timedActive.Add(pickup);
    }

    // TODO: subscribe to boss phase event once Boss exists
    public void OnBossPhaseChanged(int phase)
    {
        if (stopped || phaseRewards == null || phase < 0 || phase >= phaseRewards.Length)
            return;

        // TODO: drop at boss position instead of arena center
        SpawnFromTable(phaseRewards[phase], areaCenter);
    }

    private Vector3 RandomPointInArea()
    {
        var half = areaSize * 0.5f;
        return areaCenter + new Vector3(
            Random.Range(-half.x, half.x),
            Random.Range(-half.y, half.y),
            Random.Range(-half.z, half.z));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}
