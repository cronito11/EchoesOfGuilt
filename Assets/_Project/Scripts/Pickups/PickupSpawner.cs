/*
 * Program:        Echoes of Guilt
 * File:           PickupSpawner.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Chiayi Lin
 * Date Modified:  2026-12-03
 * Description:    Spawns pickups on a timer inside an area and as boss-phase rewards.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-10-31  Yu-Hsuan Chen  Add random drop table and pickups
 *   2026-11-06  Yu-Hsuan Chen  Add Level1Scene and use ObjectPool for pickup
 *   2026-11-12  Yu-Hsuan Chen  Add player animations
 *   2026-11-12  Yu-Hsuan Chen  Add Encounter scripts
 *   2026-11-19  Yu-Hsuan Chen  No timed drops until the fight starts
 *   2026-12-02  Chiayi Lin     No memory fragments on Easy difficulty
 *   2026-12-03  Chiayi Lin     Add difficulty effect
 */
using System.Collections.Generic;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects the pool, TimeManager and encounter events.
using VContainer;

/// <summary>Spawns timed pickups in an area and boss-phase rewards until the encounter ends.</summary>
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
    private DifficultySettings difficulty;

    private float timer;
    private bool stopped;

    // VContainer calls this after creation.
    /// <summary>Receives the services this spawner needs.</summary>
    [Inject]
    public void Construct(IObjectPoolService pool, TimeManager timeManager, IEncounterEvents encounterEvents,
        DifficultySettings difficulty)
    {
        this.difficulty = difficulty;
        this.pool = pool;
        this.timeManager = timeManager;
        this.encounterEvents = encounterEvents;
    }

    /// <summary>Registers for ticks and stops spawning when the encounter ends.</summary>
    private void Start()
    {
        timeManager.RegisterFrame(this);
        encounterEvents.PlayerDefeated += StopSpawning;
        encounterEvents.BossDefeated += StopSpawning;
    }

    /// <summary>Unregisters the tick and event handlers.</summary>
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

    /// <summary>Stops all future spawns (used when the encounter ends).</summary>
    public void StopSpawning() => stopped = true;

    /// <summary>Spawns a pickup on the gameplay plane.</summary>
    public PickupBase Spawn(PickupBase prefab, Vector3 position)
    {
        position.z = planeZ;
        // TODO: add visual on spawn
        return pool.Spawn(prefab, position, prefab.transform.rotation);
    }

    /// <summary>Rolls a drop table and spawns the result.</summary>
    public PickupBase SpawnFromTable(DropTable table, Vector3 position)
    {
        var prefab = table?.Roll(IsAllowed);
        return prefab != null ? Spawn(prefab, position) : null;
    }

    /// <summary>Memory fragments only spawn when the difficulty allows them (not on Easy).</summary>
    private bool IsAllowed(PickupBase prefab)
    {
        return difficulty == null || difficulty.Rules.memoryFragments || prefab is not MemoryFragmentPickup;
    }

    /// <summary>Spawns a timed drop every interval while below the active limit.</summary>
    public void Tick(float deltaTime)
    {
        // Nothing spawns during the boss intro.
        if (stopped || interval <= 0f || (encounterEvents != null && !encounterEvents.IsStarted))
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
    /// <summary>Spawns the reward for a boss phase.</summary>
    public void OnBossPhaseChanged(int phase)
    {
        if (stopped || phaseRewards == null || phase < 0 || phase >= phaseRewards.Length)
            return;

        // TODO: drop at boss position instead of arena center
        SpawnFromTable(phaseRewards[phase], areaCenter);
    }

    /// <summary>Picks a random point inside the spawn area.</summary>
    private Vector3 RandomPointInArea()
    {
        var half = areaSize * 0.5f;
        return areaCenter + new Vector3(
            Random.Range(-half.x, half.x),
            Random.Range(-half.y, half.y),
            Random.Range(-half.z, half.z));
    }

    /// <summary>Draws the spawn area in the Scene view when selected.</summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(areaCenter, areaSize);
    }
}
