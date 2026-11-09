using UnityEngine;

public interface IBossContext
{
    BossData Data { get; }
    BossHealth Health { get; }
    Transform Player { get; }
    // Transform FirePoint { get; }
    Vector3 ArenaCenter { get; }
    Vector3 ArenaSize { get; }
    IObjectPoolService Pool { get; }
    BossPhaseData CurrentPhase { get; }
    BossAttackRun CurrentAttack { get; set; }
    void ChangeState(IBossState state);
    ProjectileBase FireHazard(ProjectileAttackData attack, Vector3 position, Quaternion rotation);
    void ClearHazards();
    BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration);
    void ClearTelegraphs();
}
