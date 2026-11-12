using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class HudBar : MonoBehaviour
{
    [Tooltip("Sliced image, child of its own clip object under this bar.")]
    [SerializeField] private Image fill;
    [Tooltip("Optional. Sliced image, child of its own clip object under this bar.")]
    [SerializeField] private Image trail;

    [Header("Track")]
    [Tooltip("Pixels of frame before and after the fill. Pixel Bars: bar 3/3, boss 16/3.")]
    [SerializeField, Min(0f)] private float trackStart = 3f;
    [SerializeField, Min(0f)] private float trackEnd = 3f;

    [Header("Animation")]
    [SerializeField, Min(0f)] private float fillSpeed = 4f;
    [SerializeField, Min(0f)] private float trailDelay = 0.4f;
    [SerializeField, Min(0f)] private float trailSpeed = 1f;

    private RectTransform rect;
    private RectTransform fillClip;
    private RectTransform trailClip;

    private float target;
    private float shown;
    private float trailShown;
    private float trailTimer;

    public float Value => target;

    private void Awake()
    {
        rect = (RectTransform)transform;
        fillClip = PrepareClip(fill);
        if (trail != null)
            trailClip = PrepareClip(trail);
    }

    public void SetValue(float normalized, bool instant = false)
    {
        normalized = Mathf.Clamp01(normalized);
        if (normalized < target)
            trailTimer = trailDelay;
        target = normalized;

        if (!instant)
            return;

        shown = trailShown = target;
        Layout();
    }

    public void SetColor(Color color)
        => fill.color = color;

    public void Tick(float deltaTime)
    {
        shown = Mathf.MoveTowards(shown, target, fillSpeed * deltaTime);

        if (trailShown < shown)
        {
            trailShown = shown;
        }
        else
        {
            trailTimer = Mathf.Max(0f, trailTimer - deltaTime);
            if (trailTimer <= 0f)
                trailShown = Mathf.MoveTowards(trailShown, shown, trailSpeed * deltaTime);
        }

        Layout();
    }

    private RectTransform PrepareClip(Image image)
    {
        var clip = image.transform.parent as RectTransform;
        if (clip == null || clip == rect || clip.parent != rect)
            throw new System.InvalidOperationException(
                $"{nameof(HudBar)} on {name}: {image.name} must be inside a clip object directly under the bar.");

        if (!clip.TryGetComponent<RectMask2D>(out _))
            clip.gameObject.AddComponent<RectMask2D>();

        Pin(clip);
        Pin(image.rectTransform);
        return clip;
    }

    private static void Pin(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }

    private void Layout()
    {
        var size = rect.rect.size;

        Resize(fill.rectTransform, size);
        Resize(fillClip, new Vector2(OnTrack(shown, size.x), size.y));

        if (trail == null)
            return;

        Resize(trail.rectTransform, size);
        Resize(trailClip, new Vector2(OnTrack(trailShown, size.x), size.y));
    }

    private float OnTrack(float ratio, float width)
    {
        if (ratio <= 0f || width <= trackStart + trackEnd)
            return 0f;
        return Mathf.Round(trackStart + ratio * (width - trackStart - trackEnd));
    }

    private static void Resize(RectTransform rt, Vector2 size)
    {
        if (rt.sizeDelta != size)
            rt.sizeDelta = size;
    }
}
