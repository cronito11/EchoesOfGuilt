/*
 * Program:        Echoes of Guilt
 * File:           MirrorShotAttackData.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level3 boss attack: the boss aims a warning line at the player and fires the player's own
 *                 projectile back along it.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 *   2026-12-04  Siying Li                   Adding Boss attack impact sounds and player death sound
 */
using UnityEngine;

/// <summary>Level3 boss attack: fires the player's own projectile back along an aimed warning line.</summary>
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

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context)
        => new Run(context, this);

    /// <summary>Runtime that aims the warning line and fires the mirrored shot.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly MirrorShotAttackData data;
        private Vector3 origin;
        private Vector3 direction;
        private bool hasAim;
        private BossTelegraph warning;

        /// <summary>Stores the attack data.</summary>
        public Run(IBossContext context, MirrorShotAttackData data)
            : base(context)
        {
            this.data = data;
        }

        /// <summary>Aims at the player and shows the warning line.</summary>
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

        /// <summary>Keeps the warning line aimed at the player during the telegraph.</summary>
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

        /// <summary>Fires the projectile along the aimed direction.</summary>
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

        /// <summary>Updates the muzzle position and aim; false if there is no projectile or player.</summary>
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
