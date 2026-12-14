/*
 * Program:        Echoes of Guilt
 * File:           BossProceduralMotion.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-19
 * Description:    Scripted boss effects on top of the model's own animation: red rim on telegraph, hit flash, death.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-18  Yu-Hsuan Chen  Add procedural motion for the Level 2 boss
 *   2026-11-18  Yu-Hsuan Chen  Telegraph only tints the rim; the model's own animation plays instead of the lunge
 *   2026-11-18  Yu-Hsuan Chen  Remove the idle bob
 *   2026-11-19  Yu-Hsuan Chen  Add Level2 Boss model and animations, block input when play intro, and eye move forward when awaking
 */
using UnityEngine;

/// <summary>Scripted telegraph, hit and death effects for a boss model without those animation clips.</summary>
public sealed class BossProceduralMotion : MonoBehaviour
{
    private static readonly int RimColorId = Shader.PropertyToID("_Rim_Color");
    private static readonly int RimPowerId = Shader.PropertyToID("_Rim_Power");

    [Header("References")]
    [SerializeField] private BossAnimator bossAnimator;
    [Tooltip("Non-animated pivot that holds the model. Only this transform is moved.")]
    [SerializeField] private Transform visual;

    [Header("Telegraph")]
    [ColorUsage(false, true)]
    [SerializeField] private Color telegraphRimColor = new(4f, 0.3f, 0.2f);
    [Tooltip("Lower = wider rim.")]
    [SerializeField] private float telegraphRimPower = 1.5f;
    [Tooltip("Seconds for the red rim to fade back after the telegraph.")]
    [SerializeField] private float rimFadeOutTime = 0.3f;
    [Tooltip("Optional effect spawned at the boss for the telegraph.")]
    [SerializeField] private GameObject telegraphVfx;

    [Header("Hit")]
    [ColorUsage(false, true)]
    [SerializeField] private Color hitRimColor = new(3f, 3f, 3f);
    [SerializeField] private float hitFlashTime = 0.12f;
    [SerializeField] private float hitShake = 0.04f;
    [SerializeField] private float hitShakeTime = 0.15f;

    [Header("Death")]
    [SerializeField] private float deathDuration = 2f;
    [SerializeField] private float deathSink = 1.2f;
    [SerializeField] private float deathEndScale = 0.3f;
    [SerializeField] private float deathShake = 0.08f;
    [ColorUsage(false, true)]
    [SerializeField] private Color deathRimColor = new(5f, 4f, 3f);
    [Tooltip("Optional effect spawned when the boss dies.")]
    [SerializeField] private GameObject deathVfx;

    private Vector3 basePosition;
    private Vector3 baseScale;
    private Renderer[] rimRenderers;
    private MaterialPropertyBlock block;
    private Color baseRimColor = Color.black;
    private float baseRimPower = 3f;

    private bool dead;
    private float deathTime;
    private float telegraphTime;
    private float telegraphDuration;
    private bool telegraphing;
    private float fadeTimer;
    private float hitTimer;
    private float shakeTimer;

    /// <summary>Remembers the pivot's rest pose and finds the rim-lit renderers.</summary>
    private void Awake()
    {
        if (bossAnimator == null) bossAnimator = GetComponent<BossAnimator>();
        if (visual == null)
        {
            Debug.LogWarning($"{nameof(BossProceduralMotion)} on {name}: no visual pivot assigned.", this);
            enabled = false;
            return;
        }
        basePosition = visual.localPosition;
        baseScale = visual.localScale;
        block = new MaterialPropertyBlock();
        CollectRimRenderers();
    }

    /// <summary>Listens to the boss animation events.</summary>
    private void OnEnable()
    {
        if (bossAnimator == null) return;
        bossAnimator.AttackPlayed += OnAttack;
        bossAnimator.HitPlayed += OnHit;
        bossAnimator.DeathPlayed += OnDeath;
    }

    /// <summary>Stops listening.</summary>
    private void OnDisable()
    {
        if (bossAnimator == null) return;
        bossAnimator.AttackPlayed -= OnAttack;
        bossAnimator.HitPlayed -= OnHit;
        bossAnimator.DeathPlayed -= OnDeath;
    }

    /// <summary>Builds this frame's pivot offset and rim colour.</summary>
    private void Update()
    {
        var dt = Time.deltaTime;
        if (dt <= 0f) return; // paused
        if (hitTimer > 0f) hitTimer -= dt;
        if (shakeTimer > 0f) shakeTimer -= dt;

        if (dead)
        {
            UpdateDeath(dt);
            return;
        }

        var offset = Vector3.zero;
        if (shakeTimer > 0f)
            offset += Random.insideUnitSphere * hitShake;

        // Telegraph tint: 0 → 1 over the wind-up, then 1 → 0 over the fade-out.
        var red = 0f;
        if (telegraphing)
        {
            telegraphTime += dt;
            red = Smooth(telegraphTime / telegraphDuration);
            if (telegraphTime >= telegraphDuration)
            {
                telegraphing = false;
                fadeTimer = rimFadeOutTime;
            }
        }
        else if (fadeTimer > 0f)
        {
            fadeTimer -= dt;
            red = rimFadeOutTime > 0f ? Smooth(fadeTimer / rimFadeOutTime) : 0f;
        }

        var rimColor = Color.Lerp(baseRimColor, telegraphRimColor, red);
        var rimPower = Mathf.Lerp(baseRimPower, telegraphRimPower, red);
        if (hitTimer > 0f)
            rimColor = Color.Lerp(rimColor, hitRimColor, hitTimer / hitFlashTime);

        visual.localPosition = basePosition + offset;
        ApplyRim(rimColor, rimPower);
    }

    /// <summary>Sinks, shrinks and shakes the model, then finishes the death.</summary>
    private void UpdateDeath(float dt)
    {
        deathTime += dt;
        var t = deathDuration > 0f ? Mathf.Clamp01(deathTime / deathDuration) : 1f;
        visual.localPosition = basePosition + Vector3.down * (deathSink * t * t) + Random.insideUnitSphere * (deathShake * (1f - t));
        visual.localScale = baseScale * Mathf.Lerp(1f, deathEndScale, t * t);
        ApplyRim(Color.Lerp(deathRimColor, baseRimColor, t), baseRimPower);
        if (t >= 1f) FinishDeath();
    }

    /// <summary>Starts the telegraph tint and optional VFX for an attack wind-up.</summary>
    private void OnAttack(float windupDuration)
    {
        if (dead) return;
        telegraphDuration = Mathf.Max(0.01f, windupDuration);
        telegraphTime = 0f;
        telegraphing = true;
        fadeTimer = 0f;
        if (telegraphVfx != null)
        {
            var vfx = Instantiate(telegraphVfx, visual.position, Quaternion.identity, transform);
            Destroy(vfx, telegraphDuration + 0.2f);
        }
    }

    /// <summary>Starts the hit flash and shake.</summary>
    private void OnHit()
    {
        // Keep the red telegraph readable and ignore hits once dead.
        if (telegraphing || dead) return;
        hitTimer = hitFlashTime;
        shakeTimer = hitShakeTime;
    }

    /// <summary>Starts the death effect.</summary>
    private void OnDeath()
    {
        if (dead) return;
        dead = true;
        deathTime = 0f;
        if (deathVfx != null)
            Instantiate(deathVfx, visual.position, Quaternion.identity);
    }

    /// <summary>Hides the model and reports that the death animation finished.</summary>
    private void FinishDeath()
    {
        visual.gameObject.SetActive(false);
        enabled = false;
        if (bossAnimator != null) bossAnimator.ReportDeathFinished();
    }

    /// <summary>Finds the renderers whose materials have a rim light and remembers its base values.</summary>
    private void CollectRimRenderers()
    {
        var found = new System.Collections.Generic.List<Renderer>();
        var first = true;
        foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || !m.HasProperty(RimColorId)) continue;
                if (first)
                {
                    baseRimColor = m.GetColor(RimColorId);
                    if (m.HasProperty(RimPowerId)) baseRimPower = m.GetFloat(RimPowerId);
                    first = false;
                }
                found.Add(r);
                break;
            }
        }
        rimRenderers = found.ToArray();
    }

    /// <summary>Sets the rim colour and power on every rim renderer.</summary>
    private void ApplyRim(Color color, float power)
    {
        foreach (var r in rimRenderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(RimColorId, color);
            block.SetFloat(RimPowerId, power);
            r.SetPropertyBlock(block);
        }
    }

    private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
}
