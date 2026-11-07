using System;
using UnityEngine;

public abstract class BossAttackData : ScriptableObject
{
    public string attackName;
    public float telegraphDuration = 1f;
    public float attackDuration = 1f;
    public float recoveryDuration = 1f;
    public abstract BossAttackRun CreateRun(IBossContext context);
}

[Serializable]
public struct BossAttackEntry
{
    public BossAttackData attack;
    public float weight;
}

[Serializable]
public class BossPhaseData
{
    [Range(0f, 1f)] public float enterAtHealthRatio = 1f;
    public BossAttackEntry[] attacks;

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

[CreateAssetMenu(menuName = "Game/Boss/Boss Data")]
public sealed class BossData : ScriptableObject
{
    public int maxHealth = 100;
    public float introDuration = 2f;
    public float phaseTransitionDuration = 1f;
    public bool invulnerableDuringTransition = true;
    public BossPhaseData[] phases;
}
