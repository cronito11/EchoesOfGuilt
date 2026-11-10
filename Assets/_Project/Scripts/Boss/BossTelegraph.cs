using UnityEngine;

public class BossTelegraph : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private Renderer rend;
    [SerializeField] private Color color = Color.red;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.15f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.6f;
    [SerializeField] private float blinkSpeedStart = 2f;
    [SerializeField] private float blinkSpeedEnd = 10f;
    [Tooltip("Pushes the quad behind the play plane so it does not cover characters.")]
    [SerializeField] private float zOffset = 0.1f;

    [Header("Particle FX (optional)")]
    [Tooltip("Child effect shown while the telegraph is active (e.g. a ring tracking the player).")]
    [SerializeField] private GameObject trackingFx;
    [Tooltip("Child effect swapped in by SwapToLockedFx (e.g. the ring after it locks). Keep it inactive in the prefab.")]
    [SerializeField] private GameObject lockedFx;

    private MaterialPropertyBlock block;
    private Color currentColor;
    private float duration;
    private float elapsed;
    private float phase;
    private bool searchedRenderer;

    public void Show(Vector3 center, Vector3 size, float duration)
    {
        this.duration = Mathf.Max(0.01f, duration);
        elapsed = 0f;
        phase = 0f;
        currentColor = color;
        transform.localScale = new Vector3(size.x, size.y, 1f);
        SetCenter(center);
        Apply(minAlpha);

        // Restart after moving, so pooled reuse never streaks from the previous position.
        Restart(trackingFx);
        if (lockedFx != null)
            lockedFx.SetActive(false);
    }

    public void SetCenter(Vector3 center) => transform.position = center + new Vector3(0f, 0f, zOffset);

    public void SetColor(Color newColor) => currentColor = newColor;

    public void SwapToLockedFx()
    {
        if (lockedFx == null)
            return;
        if (trackingFx != null)
            trackingFx.SetActive(false);
        Restart(lockedFx);
    }

    private static void Restart(GameObject fx)
    {
        if (fx == null)
            return;
        fx.SetActive(false);
        fx.SetActive(true);
    }

    public void Tick(float deltaTime)
    {
        elapsed += deltaTime;
        var progress = Mathf.Clamp01(elapsed / duration);
        phase += deltaTime * Mathf.Lerp(blinkSpeedStart, blinkSpeedEnd, progress) * Mathf.PI * 2f;
        var blink = (Mathf.Sin(phase) + 1f) * 0.5f;
        Apply(Mathf.Lerp(minAlpha, maxAlpha, Mathf.Max(blink, progress * progress)));
    }

    private void Apply(float alpha)
    {
        // Only a quad (MeshRenderer) is tinted; particle renderers keep their own colours.
        if (rend == null && !searchedRenderer)
        {
            rend = GetComponentInChildren<MeshRenderer>();
            searchedRenderer = true;
        }
        if (rend == null) return;
        block ??= new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);
        var c = currentColor;
        c.a = alpha;
        block.SetColor(BaseColorId, c);
        rend.SetPropertyBlock(block);
    }
}
