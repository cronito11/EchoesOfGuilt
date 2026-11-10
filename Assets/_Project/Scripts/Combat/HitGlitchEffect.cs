using UnityEngine;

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

    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
            renderers = FindRenderers();
        block = new MaterialPropertyBlock();
    }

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

    private void OnDisable() => Stop();

    private void Stop()
    {
        if (!active)
            return;
        active = false;
        RemoveGlitchSlots();
    }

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
