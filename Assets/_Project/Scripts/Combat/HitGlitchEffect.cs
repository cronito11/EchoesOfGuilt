/*
 * Program:        Echoes of Guilt
 * File:           HitGlitchEffect.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-11-10
 * Description:    Hit feedback that temporarily adds a glitch material to a character's renderers.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-10  Yu-Hsuan Chen  Add Level1Boss telegraph and attack vfx
 *   2026-11-10  Yu-Hsuan Chen  Fix vfx error and warning
 */
using UnityEngine;

/// <summary>Briefly adds a glitch material to the target's renderers when it is hit, then removes it again.</summary>
public sealed class HitGlitchEffect : MonoBehaviour
{
    private static readonly int GlitchAmountId = Shader.PropertyToID("_GlitchAmount");

    [SerializeField] private Material glitchMaterial;
    [Tooltip("Renderers to glitch. Empty = every MeshRenderer / SkinnedMeshRenderer under this object.")]
    [SerializeField] private Renderer[] renderers;
    [Tooltip("Glitch strength over the effect's duration (0-1 on both axes).")]
    [SerializeField]
    private AnimationCurve intensity = new(
        new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f));

    private MaterialPropertyBlock block;
    private int[] glitchSlots;
    private float duration;
    private float strength;
    private float elapsed;
    private bool active;

    /// <summary>Collects renderers automatically when none are assigned in the Inspector.</summary>
    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = FindRenderers();
        block = new MaterialPropertyBlock();
    }

    /// <summary>Starts (or restarts) the glitch.</summary>
    public void Play(float duration, float strength)
    {
        if (glitchMaterial == null || renderers == null || renderers.Length == 0)
            return;

        this.duration = Mathf.Max(0.01f, duration);
        this.strength = Mathf.Clamp01(strength);
        elapsed = 0f;
        if (!active)
            AddGlitchSlots();
        active = true;
        Apply(intensity.Evaluate(0f) * this.strength);
    }

    /// <summary>Advances the effect and evaluates the intensity curve; stops when the duration has passed.</summary>
    private void Update()
    {
        if (!active)
            return;

        elapsed += Time.deltaTime;
        var t = elapsed / duration;
        if (t >= 1f)
        {
            Stop();
            return;
        }
        Apply(intensity.Evaluate(t) * strength);
    }

    /// <summary>Removes the glitch material when disabled (e.g. returned to a pool).</summary>
    private void OnDisable() => Stop();

    /// <summary>Ends the effect and removes the glitch material slots.</summary>
    private void Stop()
    {
        if (!active)
            return;
        active = false;
        RemoveGlitchSlots();
    }

    /// <summary>Adds the glitch material as an extra material slot on every renderer.</summary>
    private void AddGlitchSlots()
    {
        glitchSlots = new int[renderers.Length];
        for (var i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer == null)
                continue;
            var materials = renderer.sharedMaterials;
            var extended = new Material[materials.Length + 1];
            materials.CopyTo(extended, 0);
            extended[materials.Length] = glitchMaterial;
            renderer.sharedMaterials = extended;
            glitchSlots[i] = materials.Length;
        }
    }

    /// <summary>Removes the extra glitch material slot from every renderer.</summary>
    private void RemoveGlitchSlots()
    {
        if (glitchSlots == null)
            return;
        for (var i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer == null)
                continue;
            var materials = renderer.sharedMaterials;
            var slot = glitchSlots[i];
            if (slot >= materials.Length || materials[slot] != glitchMaterial)
                continue;
            // Clear the per-slot block while the slot still exists, so it does not linger on a slot reused later.
            renderer.SetPropertyBlock(null, slot);
            var trimmed = new Material[materials.Length - 1];
            for (int src = 0, dst = 0; src < materials.Length; src++)
                if (src != slot)
                    trimmed[dst++] = materials[src];
            renderer.sharedMaterials = trimmed;
        }
        glitchSlots = null;
    }

    /// <summary>Writes the current glitch amount to each renderer's glitch slot.</summary>
    private void Apply(float amount)
    {
        for (var i = 0; i < renderers.Length; i++)
        {
            var renderer = renderers[i];
            if (renderer == null)
                continue;
            renderer.GetPropertyBlock(block, glitchSlots[i]);
            block.SetFloat(GlitchAmountId, amount);
            renderer.SetPropertyBlock(block, glitchSlots[i]);
        }
    }

    /// <summary>Gets every MeshRenderer and SkinnedMeshRenderer under this object.</summary>
    private Renderer[] FindRenderers()
    {
        var meshes = GetComponentsInChildren<MeshRenderer>(true);
        var skinned = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var all = new Renderer[meshes.Length + skinned.Length];
        meshes.CopyTo(all, 0);
        skinned.CopyTo(all, meshes.Length);
        return all;
    }
}
