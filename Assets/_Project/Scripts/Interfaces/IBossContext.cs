/*
 * Program:        Echoes of Guilt
 * File:           IBossContext.cs
 * Author:         Chiayi Lin
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Contract exposing the boss's shared data and services to its state machine states.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-07  Yu-Hsuan Chen  Add RumourWave VFX for Level1Boss
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-11  Yu-Hsuan Chen  Add Boss model and animations
 *   2026-11-16  Yu-Hsuan Chen  Track non-projectile hazards for Level2 boss attacks
 *   2026-11-19  Yu-Hsuan Chen  Report the end of the boss intro
 */
using UnityEngine;

/// <summary>Data and services that boss states use to run attacks.</summary>
public interface IBossContext
{
    BossData Data { get; }
    BossHealth Health { get; }
    BossAnimator Anim { get; }
    Transform Player { get; }
    Vector3 ArenaCenter { get; }
    Vector3 ArenaSize { get; }
    IObjectPoolService Pool { get; }
    BossPhaseData CurrentPhase { get; }
    BossAttackRun CurrentAttack { get; set; }
    /// <summary>Switches the boss state machine to a new state.</summary>
    void ChangeState(IBossState state);
    /// <summary>Spawns a pooled hazard projectile for an attack.</summary>
    ProjectileBase FireHazard(ProjectileAttackData attack, Vector3 position, Quaternion rotation);
    /// <summary>
    /// Spawns a pooled hazard that is not a projectile (e.g. a lingering floor zone). It is tracked like
    /// projectile hazards, so ClearHazards removes it too. The caller configures it after spawning.
    /// </summary>
    T SpawnHazard<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component;
    /// <summary>Returns a hazard to the pool and stops tracking it.</summary>
    void DespawnHazard(Component hazard);
    /// <summary>Despawns every active hazard (used on phase change or boss death).</summary>
    void ClearHazards();
    /// <summary>Shows a warning area before an attack lands.</summary>
    BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration, BossTelegraph prefab = null);
    /// <summary>Removes all visible telegraphs.</summary>
    void ClearTelegraphs();
    /// <summary>Shows or hides the boss's shield visual.</summary>
    void SetShieldVisible(bool visible);
    /// <summary>Called by the intro state when the intro is over (the fight starts).</summary>
    void NotifyIntroFinished();
}
