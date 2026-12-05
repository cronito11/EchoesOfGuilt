/*
 * Program:        Echoes of Guilt
 * File:           MirrorShotAttackData.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level3 boss attack: a knife appears and a warning line marks its path, then the knife is thrown.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-22  Siying Li  Add knife throw attack
 *   2026-11-22  Siying Li  Use shared KnifePath helpers
 *   2026-11-22  Siying Li  Show the knife in front of the boss before it is thrown
 *   2026-11-22  Siying Li  Knife and line follow the player, then lock. knife drawn in front of the line
 *   2026-12-04  Siying Li  Impact sound
 */
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Mirror Shot")]
public sealed class MirrorShotAttackData : BossAttackData
{
    [Tooltip("Assign the player's normal or charged ProjectileAttackData.")]
    [SerializeField] private ProjectileAttackData projectile;

    [Tooltip("Offset from the boss. X is mirrored toward the player.")]
    [SerializeField] private Vector2 muzzleOffset = new Vector2(0.6f, 1.2f);

    [SerializeField, Min(0.01f)] private float warningLength = 12f;
    [SerializeField, Min(0.01f)] private float warningWidth = 0.15f;

    private float telegraphElapsed;

    public override BossAttackRun CreateRun(IBossContext context)
        => new Run(context, this);

    private sealed class Run : BossAttackRun
    {
        private readonly MirrorShotAttackData data;
        private Vector3 origin;
        private Vector3 direction;
        private bool hasAim;
        private BossTelegraph warning;

        public Run(IBossContext context, MirrorShotAttackData data)
            : base(context)
        {
            this.data = data;
        }

        public override void BeginTelegraph()
        {
            warning = null;

            if (!UpdateAim())
                return;

            Vector3 end = origin + direction * data.warningLength;
            Vector3 path = end - origin;
            Vector3 center = (origin + end) * 0.5f;
            Vector3 size = new(path.magnitude, data.warningWidth, 1f);

            warning = Context.ShowTelegraph(
                center,
                size,
                data.telegraphDuration,
                data.telegraphOverride);

            if (warning != null)
                warning.transform.rotation = Quaternion.Euler(
                    0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
        }

        public override void TickTelegraph(float deltaTime)
        {
            if (!UpdateAim())
                return;

            if (warning != null && warning.gameObject.activeSelf)
            {
                Vector3 end = origin + direction * data.warningLength;
                Vector3 path = end - origin;
                warning.SetCenter((origin + end) * 0.5f);
                warning.SetSize(new Vector3(path.magnitude, data.warningWidth, 1f));
                warning.transform.rotation = Quaternion.Euler(
                    0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
            }
        }

        public override void BeginAttack()
        {
            if (!hasAim || Context.Player == null)
                return;

            Context.FireHazard(
                data.projectile,
                origin,
                KnifePath.Rotation(direction));
            Context.PlaySfx(data.impactSfx);
        }

        private bool UpdateAim()
        {
            hasAim = data.projectile != null && Context.Player != null;
            if (!hasAim)
                return false;

            Vector3 boss = Context.Health.transform.position;
            Vector3 target = Context.Player.position;
            float side = target.x < boss.x ? -1f : 1f;

            origin = new Vector3(
                boss.x + data.muzzleOffset.x * side,
                boss.y + data.muzzleOffset.y,
                Context.ArenaCenter.z);

            target.z = origin.z;
            Vector3 aim = target - origin;
            direction = aim.sqrMagnitude > 0.0001f
                ? aim.normalized
                : Vector3.right * side;

            return true;
        }
    }
}
