/*
 * Program:        Echoes of Guilt
 * File:           BossAttackData.cs
 * Author:         Chiayi Lin
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Base ScriptableObject for boss attacks, plus weighted attack entries and phase data.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Chiayi Lin     Add boss state machine
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-11  Yu-Hsuan Chen  Add Boss model and animations
 *   2026-12-04  Siying Li      Attack impact sound
 */
using System;
using UnityEngine;

/// <summary>Base data for a boss attack (timing, animation, telegraph); subclasses create the runtime.</summary>
public abstract class BossAttackData : ScriptableObject
{
    public string attackName;
    public float telegraphDuration = 1f;
    public float attackDuration = 1f;
    public float recoveryDuration = 1f;
    [Tooltip("Which boss attack animation plays when this attack fires: 0 = Attack1, 1 = Attack2, 2 = Attack3.")]
    [Range(0, 2)] public int animationIndex;
    [Tooltip("Telegraph prefab for this attack. Leave empty to use the boss's default warning.")]
    public BossTelegraph telegraphOverride;
    public AudioClip impactSfx;
    /// <summary>Creates the runtime object that performs this attack.</summary>
    public abstract BossAttackRun CreateRun(IBossContext context);
}

[Serializable]
/// <summary>An attack and its relative chance of being chosen.</summary>
public struct BossAttackEntry
{
    public BossAttackData attack;
    public float weight;
}

[Serializable]
/// <summary>One boss phase: when it starts and which attacks it can use.</summary>
public class BossPhaseData
{
    [Range(0f, 1f)] public float enterAtHealthRatio = 1f;
    public BossAttackEntry[] attacks;

    /// <summary>Picks a random attack based on weight.</summary>
    public BossAttackData PickAttack()
    {
        if (attacks == null || attacks.Length == 0)
            return null;

        var total = 0f;
        foreach (var entry in attacks)
            if (entry.attack != null && entry.weight > 0f)
                total += entry.weight;
        if (total <= 0f)
            return null;

        var roll = UnityEngine.Random.value * total;
        foreach (var entry in attacks)
        {
            if (entry.attack == null || entry.weight <= 0f)
                continue;
            roll -= entry.weight;
            if (roll <= 0f)
                return entry.attack;
        }
        return null;
    }
}
