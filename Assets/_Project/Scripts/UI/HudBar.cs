/*
 * Program:        Echoes of Guilt
 * File:           HudBar.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    Animated HUD bar (HP/Sanity/Boss) with a delayed "damage trail" fill.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
/// <summary>Animated HUD bar (HP, sanity, boss) with a delayed damage trail.</summary>
public class HudBar : MonoBehaviour
{
    // GUI: fill and trail are each inside their own clip object with a RectMask2D, so the bar is cropped instead of
    // squashed and sliced pixel-art edges stay sharp.
    [Tooltip("Sliced image, child of its own clip object under this bar.")]
    [SerializeField] private Image fill;
    [Tooltip("Optional. Sliced image, child of its own clip object under this bar.")]
    [SerializeField] private Image trail;

    // GUI: track start/end leave room for the frame border of the pixel-art bar sprite.
    [Header("Track")]
    [Tooltip("Pixels of frame before and after the fill. Pixel Bars: bar 3/3, boss 16/3.")]
    [SerializeField, Min(0f)] private float trackStart = 3f;
    [SerializeField, Min(0f)] private float trackEnd = 3f;

    // GUI: the fill moves fast; the trail waits a moment then drains slowly, so the player can see how much was lost.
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

    /// <summary>Sets up the clip objects for the fill and trail.</summary>
    private void Awake()
    {
        rect = (RectTransform)transform;
        fillClip = PrepareClip(fill);
        if (trail != null)
            trailClip = PrepareClip(trail);
    }

    /// <summary>Sets the target value.</summary>
    public void SetValue(float normalized, bool instant = false)
    {
        normalized = Mathf.Clamp01(normalized);
        // Losing value restarts the trail delay, so the trail stays behind the fill.
        if (normalized < target)
            trailTimer = trailDelay;
        target = normalized;

        if (!instant)
            return;

        shown = trailShown = target;
        Layout();
    }

    /// <summary>Changes the fill colour (e.g. low sanity or a shielded boss).</summary>
    public void SetColor(Color color)
        => fill.color = color;

    /// <summary>Animates the fill and trail towards the target.</summary>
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

    /// <summary>Validates the image's clip object, adds a RectMask2D and pins it to the left.</summary>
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

    /// <summary>Anchors a RectTransform to the bottom-left so it grows to the right.</summary>
    private static void Pin(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }

    /// <summary>Resizes the clip objects to match the shown values.</summary>
    private void Layout()
    {
        var size = rect.rect.size;

        // GUI: the image always keeps the full bar size; only the clip width changes, which crops the image.
        Resize(fill.rectTransform, size);
        Resize(fillClip, new Vector2(OnTrack(shown, size.x), size.y));

        if (trail == null)
            return;

        Resize(trail.rectTransform, size);
        Resize(trailClip, new Vector2(OnTrack(trailShown, size.x), size.y));
    }

    /// <summary>Converts a 0-1 value to a clip width in pixels within the track.</summary>
    private float OnTrack(float ratio, float width)
    {
        if (ratio <= 0f || width <= trackStart + trackEnd)
            return 0f;
        // Rounded to whole pixels so pixel-art edges are not blurry.
        return Mathf.Round(trackStart + ratio * (width - trackStart - trackEnd));
    }

    /// <summary>Sets a RectTransform size only if it changed (avoids extra layout rebuilds).</summary>
    private static void Resize(RectTransform rt, Vector2 size)
    {
        if (rt.sizeDelta != size)
            rt.sizeDelta = size;
    }
}
