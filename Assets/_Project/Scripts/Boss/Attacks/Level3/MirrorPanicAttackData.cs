/*
 * Program:        Echoes of Guilt
 * File:           MirrorPanicAttackData.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Siying Li
 * Date Modified:  2026-12-04
 * Description:    Level3 boss attack: the boss heals while channeling, then forces a panic mini-game. Success
 *                 damages the boss; failure damages the player and heals the boss.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 *   2026-12-04  Siying Li                   Adding Boss attack impact sounds and player death sound
 */
using UnityEngine;

/// <summary>Level3 boss attack: the boss channels healing, then forces a panic mini-game.</summary>
[CreateAssetMenu(menuName = "Game/Boss/Attacks/Level3/Mirror Panic")]
public sealed class MirrorPanicAttackData : BossAttackData
{
    [Header("Outcome Damage")]
    [SerializeField, Min(0f)] private float playerDamageOnFailure;
    [SerializeField, Min(0f)] private float bossDamageOnSuccess;
    [SerializeField, Min(0f)] private float healingAmount = 10f;
    [Header("Panic Challenge")]
    [SerializeField, Min(0f)] private float unavoidablePanicIncrease = .2f;
    [SerializeField, Range(0f, 3f)] private int increaseChallengeDificulty = 1;

    [Header("Challenge Selection")]
    [SerializeField] private bool overrideChallengeType;
    [SerializeField]
    private PanicChallengeType challengeType =
        PanicChallengeType.Sequence;

    [Header("Channeling")]
    [Tooltip("Health restored per second during the attack telegraph.")]
    [SerializeField, Min(0f)] private float channelHealingPerSecond = 5f;
    [SerializeField, Range(0f, 1f)] private float maxLifeHealtRecover = 1f;   

    [Header("Warning")]
    [SerializeField] private Vector3 warningOffset = new(0f, 1.5f, 0f);
    [SerializeField] private Vector3 warningSize = new(2f, 2f, 0.2f);
    [SerializeField, Min(0f)] private float lockedFxLeadTime = 0.4f;

    /// <summary>Creates the runtime for this attack.</summary>
    public override BossAttackRun CreateRun(IBossContext context)
    {
        return new Run(context, this);
    }

    /// <summary>Runtime that heals the boss during the telegraph and forces the panic on attack.</summary>
    private sealed class Run : BossAttackRun
    {
        private readonly MirrorPanicAttackData data;
        private BossTelegraph warning;
        private float timeUntilFxSwap;
        private float channelTimeRemaining;
        private bool hasSwappedFx;

        /// <summary>Stores the attack data.</summary>
        public Run(IBossContext context, MirrorPanicAttackData data)
            : base(context)
        {
            this.data = data;
        }

        /// <summary>Shows the warning and marks a forced panic as pending.</summary>
        public override void BeginTelegraph()
        {
            Vector3 center = Context.Health.transform.position + data.warningOffset;

            timeUntilFxSwap = Mathf.Max(0f, data.telegraphDuration - data.lockedFxLeadTime);
            channelTimeRemaining = Mathf.Max(0f, data.telegraphDuration);
            hasSwappedFx = false;
            warning = Context.ShowTelegraph(
                center,
                data.warningSize,
                data.telegraphDuration,
                data.telegraphOverride);

            if (timeUntilFxSwap == 0f)
                TickTelegraph(0f);

            if (Context.Player == null)
                return;

            var player = Context.Player.GetComponentInParent<PlayerController>();
            var panic = player != null ? player.PanicController : null;

            if (panic != null)
                panic.SetForcedPanicPending(true);
        }

        /// <summary>Heals the boss while channeling and moves the warning onto the player before the attack.</summary>
        public override void TickTelegraph(float deltaTime)
        {
            float channelDelta = Mathf.Clamp(deltaTime, 0f, channelTimeRemaining);
            channelTimeRemaining -= channelDelta;

            var bossHealth = Context.Health;
            if (channelDelta > 0f &&
                data.channelHealingPerSecond > 0f &&
                bossHealth != null &&
                bossHealth.NormalizedHealth > 0f &&
                bossHealth.NormalizedHealth < data.maxLifeHealtRecover)
            {
                bossHealth.Heal(data.channelHealingPerSecond * channelDelta);
            }

            if (warning == null)
                return;

            if (!hasSwappedFx)
            {
                timeUntilFxSwap -= deltaTime;
                if (timeUntilFxSwap > 0f)
                    return;
            }

            if (Context.Player == null)
                return;

            warning.transform.position = Context.Player.position + data.warningOffset;

            if (!hasSwappedFx)
            {
                warning.SwapToLockedFx();
                hasSwappedFx = true;
            }
        }

        /// <summary>Forces the player's panic and listens for its outcome.</summary>
        public override void BeginAttack()
        {
            channelTimeRemaining = 0f;
            warning = null;

            if (Context.Player == null)
                return;

            var player = Context.Player.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            var panic = player.PanicController;

            PanicChallengeType? requestedType = data.overrideChallengeType
                ? data.challengeType
                : null;

            panic.OnPanicResolved += ApplyOutcome;

            panic.SetForcedPanicPending(false);
            panic.TryForcePanic(
                data.unavoidablePanicIncrease,
                data.increaseChallengeDificulty,
                requestedType);
            Context.PlaySfx(data.impactSfx);
        }

        /// <summary>Damages the boss on success, or damages the player and heals the boss on failure.</summary>
        private void ApplyOutcome(PanicResult result)
        {
            var player = Context.Player.GetComponentInParent<PlayerController>();
            var bossHealth = Context.Health;
            player.PanicController.OnPanicResolved -= ApplyOutcome;
            Debug.Log("Panic resolved with result: " + result);
            if (bossHealth == null ||
                bossHealth.NormalizedHealth <= 0f)
            {
                return;
            }

            switch (result)
            {
                case PanicResult.Success:
                    if (data.bossDamageOnSuccess > 0f)
                        bossHealth.TakeDamage(data.bossDamageOnSuccess);
                    break;
                case PanicResult.Unavoidable:
                case PanicResult.Failure:
                    if (data.playerDamageOnFailure > 0f &&
                        player is IDamageable target)
                    {
                        target.TakeDamage(data.playerDamageOnFailure);
                    }
                    bossHealth.Heal(data.healingAmount);
                    break;
            }
        }
    }
}
