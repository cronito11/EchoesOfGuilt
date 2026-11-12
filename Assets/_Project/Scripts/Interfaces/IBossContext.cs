using UnityEngine;

public interface IBossContext
{
    BossData Data { get; }
    BossHealth Health { get; }
    BossAnimator Anim { get; }
    Transform Player { get; }
    // Transform FirePoint { get; }
    Vector3 ArenaCenter { get; }
    Vector3 ArenaSize { get; }
    IObjectPoolService Pool { get; }
    BossPhaseData CurrentPhase { get; }
    BossAttackRun CurrentAttack { get; set; }
    void ChangeState(IBossState state);
    ProjectileBase FireHazard(ProjectileAttackData attack, Vector3 position, Quaternion rotation);
    void DespawnHazard(ProjectileBase hazard);
    void ClearHazards();
    BossTelegraph ShowTelegraph(Vector3 center, Vector3 size, float duration, BossTelegraph prefab = null);
    void ClearTelegraphs();
    void SetShieldVisible(bool visible);
}
