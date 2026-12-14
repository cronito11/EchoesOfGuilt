/*
 * Program:        Echoes of Guilt
 * File:           FlockingAttackData.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-05
 * Description:    Level3 boss attack: a ring of flocking projectiles gathers around the boss during the warning,
 *                 then swarms the player.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-05  Luis Eduardo Orjuela Rojas  Add folk attack
 */
using System.Collections.Generic;
using UnityEngine;

/// <summary>Level3 boss attack: a ring of flocking projectiles gathers by the boss, then swarms the player.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Flocking")]
public sealed class FlockingAttackData : BossAttackData
{
    [SerializeField] private ProjectileAttackData projectile;
    [SerializeField, Min(1)] private int flockSize = 6;
    [SerializeField, Min(0.01f)] private float spawnRadius = 0.75f;
    [SerializeField] private Vector3 spawnOffset = new(0f, 1.5f, 0f);
    [SerializeField] private Vector3 warningSize = new(2f, 2f, 0.2f);

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context)
    {
        return new Run(context, this);
    }

    /// <summary>Runtime that spawns the flock during the telegraph and releases it on attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly FlockingAttackData data;
        private List<FlockingHazard> flock;
        private Vector3 spawnOrigin;
        private int memberCount;
        private int nextMember;
        private float spawnInterval;
        private float elapsed;

        /// <summary>Stores the attack data.</summary>
        public Run(IBossContext context, FlockingAttackData data) : base(context)
        {
            this.data = data;
        }

        /// <summary>Shows the warning and prepares the flock spawn timing.</summary>
        public override void BeginTelegraph()
        {
            spawnOrigin = Context.Health.transform.position + data.spawnOffset;
            memberCount = Mathf.Max(1, data.flockSize);
            spawnInterval = Mathf.Max(0f, data.telegraphDuration) / memberCount;
            elapsed = 0f;
            nextMember = 0;
            flock = new List<FlockingHazard>(memberCount);

            Context.ShowTelegraph(spawnOrigin, data.warningSize, data.telegraphDuration, data.telegraphOverride);
            TickTelegraph(0f);
        }

        /// <summary>Spawns flock members in a ring over the telegraph time.</summary>
        public override void TickTelegraph(float deltaTime)
        {
            var projectile = data.projectile;
            var player = Context.Player;
            if (flock == null || projectile == null ||
                !(projectile.prefab is FlockingHazard) || player == null)
            {
                return;
            }

            elapsed += Mathf.Max(0f, deltaTime);
            while (nextMember < memberCount && elapsed >= nextMember * spawnInterval)
            {
                float angle = nextMember * Mathf.PI * 2f / memberCount;
                nextMember++;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * data.spawnRadius;
                Vector3 position = spawnOrigin + (Vector3)offset;
                Vector2 direction = (Vector2)(player.position - position);

                if (Context.FireHazard(projectile, position, Quaternion.identity) is FlockingHazard member)
                    member.StageInFlock(flock, player, direction);
            }
        }

        /// <summary>Releases every staged member so the flock starts flying.</summary>
        public override void BeginAttack()
        {
            if (flock == null)
                return;

            foreach (var member in flock)
            {
                if (member != null && member.isActiveAndEnabled)
                    member.Release();
            }

            flock = null;
        }
    }
}
