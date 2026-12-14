/*
 * Program:        Echoes of Guilt
 * File:           PublicExposureAttackData.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Boss attack: a capture frame tracks the player, locks in place, then strikes.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-07  Yu-Hsuan Chen  Try to add level1boss in Level1Scene and fix boss so bug
 *   2026-11-07  Yu-Hsuan Chen  Add BossTelegraph
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-16  Yu-Hsuan Chen  Use shared hazard sizing
 *   2026-11-18  Yu-Hsuan Chen  Implement Level2 Boss and eye logic
 *   2026-12-04  Siying Li      Impact sound
 */
using UnityEngine;

/// <summary>"Public Exposure" attack: a warning tracks the player, locks, then a hazard lands there.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Public Exposure")]
public sealed class PublicExposureAttackData : BossAttackData
{
    public ProjectileAttackData frame;
    public float trackDuration = 1.5f;
    [Tooltip("Size of the warning area; match it to the frame hazard's size.")]
    public Vector3 areaSize = Vector3.one;
    [Tooltip("Warning colour once the position stops tracking the player.")]
    public Color lockedColor = Color.white;
    [Tooltip("One-shot effect at the locked position when the capture lands (e.g. a flash circle).")]
    public GameObject impactVfx;
    [Min(0f)] public float impactVfxDuration = 0.2f;
    [Tooltip("After emission stops, longest time the impact may keep fading before it is cleared.")]
    [Min(0f)] public float impactVfxFadeTime = 0.3f;
    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context) => new Run(context, this);

    /// <summary>Runtime of the Public Exposure attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly PublicExposureAttackData data;
        private Vector3 lockedPosition;
        private float elapsed;
        private bool locked;
        private BossTelegraph telegraph;
        /// <summary>Creates the run.</summary>
        public Run(IBossContext context, PublicExposureAttackData data) : base(context) => this.data = data;

        /// <summary>Shows the warning at the player position.</summary>
        public override void BeginTelegraph()
        {
            lockedPosition = Context.Player != null ? Context.Player.position : Context.ArenaCenter;
            telegraph = Context.ShowTelegraph(lockedPosition, data.areaSize, data.telegraphDuration, data.telegraphOverride);
        }

        /// <summary>Tracks the player, then locks the warning so the player knows to dodge.</summary>
        public override void TickTelegraph(float deltaTime)
        {
            elapsed += deltaTime;
            if (elapsed <= data.trackDuration)
            {
                if (Context.Player != null)
                    lockedPosition = Context.Player.position;
                if (telegraph != null)
                    telegraph.SetCenter(lockedPosition);
            }
            else if (!locked)
            {
                locked = true;
                if (telegraph != null)
                {
                    telegraph.SetColor(data.lockedColor);
                    telegraph.SwapToLockedFx();
                }
            }
        }

        /// <summary>Spawns the impact VFX and the frame hazard at the locked position.</summary>
        public override void BeginAttack()
        {
            telegraph = null;
            TimedVfx.Spawn(data.impactVfx, lockedPosition, Quaternion.identity, data.impactVfxDuration, null, data.impactVfxFadeTime);
            Context.PlaySfx(data.impactSfx);
            if (data.frame == null) return;
            var hazard = Context.FireHazard(data.frame, lockedPosition, Quaternion.identity);
            hazard.ApplySize(data.areaSize); // no resizer on this prefab, so it scales like before
        }

        /// <summary>Draws the locked area in the Scene view.</summary>
        public override void DrawGizmos()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(lockedPosition, data.areaSize);
        }
    }
}
