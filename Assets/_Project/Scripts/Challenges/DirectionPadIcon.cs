/*
 * Program:        Echoes of Guilt
 * File:           DirectionPadIcon.cs
 * Author:         Yu-Hsuan Chen
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-03
 * Description:    Plus-shaped D-pad prompt for the panic mini-games. Missing arms are built as placeholder
 *                 images, and the flash uses unscaled time so it animates during panic slow motion.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-03  Yu-Hsuan Chen  Add keyboard/controller input to mini games
 */
using UnityEngine;
using UnityEngine.UI;

/// <summary>On-screen D-pad prompt that lights the arm matching the player's direction input.</summary>
// GUI: four arms and a centre square; idle arms are dim and the active arm is bright.
[RequireComponent(typeof(RectTransform))]
public sealed class DirectionPadIcon : MonoBehaviour
{
    [SerializeField] private Image up;
    [SerializeField] private Image right;
    [SerializeField] private Image down;
    [SerializeField] private Image left;
    [SerializeField] private Image center;
    [SerializeField] private Color idleColor = new Color32(232, 225, 211, 90);
    [SerializeField] private Color activeColor = new Color32(242, 212, 155, 255);
    [SerializeField, Min(0.01f)] private float flashDuration = 0.25f;

    private Vector2 heldDirection;
    private Vector2 flashDirection;
    private float flashRemaining;

    /// <summary>Creates a placeholder D-pad under a parent (used when none is assigned in the prefab).</summary>
    public static DirectionPadIcon Create(Transform parent, string name, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = Vector2.zero;
        var pad = go.AddComponent<DirectionPadIcon>();
        pad.EnsureVisuals();
        return pad;
    }

    /// <summary>Sets the idle and active arm colours.</summary>
    public void SetColors(Color idle, Color active)
    {
        idleColor = idle;
        activeColor = active;
        Refresh();
    }

    /// <summary>Builds any missing arm images.</summary>
    private void Awake() => EnsureVisuals();

    /// <summary>Clears any running flash when the icon is shown again.</summary>
    private void OnEnable()
    {
        flashRemaining = 0f;
        Refresh();
    }

    /// <summary>Shows or hides the whole D-pad.</summary>
    public void SetVisible(bool visible) => gameObject.SetActive(visible);

    /// <summary>Keeps one arm lit (zero = none).</summary>
    public void SetHighlight(Vector2 direction)
    {
        heldDirection = direction;
        Refresh();
    }

    /// <summary>Lights one arm briefly, then fades it back.</summary>
    public void Flash(Vector2 direction)
    {
        flashDirection = direction;
        flashRemaining = flashDuration;
        Refresh();
    }

    /// <summary>Fades the flash out in unscaled time.</summary>
    private void Update()
    {
        if (flashRemaining <= 0f) return;
        flashRemaining = Mathf.Max(0f, flashRemaining - Time.unscaledDeltaTime);
        Refresh();
    }

    /// <summary>Repaints every arm for the current highlight and flash.</summary>
    private void Refresh()
    {
        float flash = flashRemaining > 0f ? flashRemaining / flashDuration : 0f;
        Paint(up, Vector2.up, flash);
        Paint(right, Vector2.right, flash);
        Paint(down, Vector2.down, flash);
        Paint(left, Vector2.left, flash);
        if (center != null) center.color = idleColor;
    }

    /// <summary>Colours one arm: active when held, blended while flashing, idle otherwise.</summary>
    private void Paint(Image arm, Vector2 direction, float flash)
    {
        if (arm == null) return;
        if (heldDirection == direction) arm.color = activeColor;
        else if (flashDirection == direction && flash > 0f) arm.color = Color.Lerp(idleColor, activeColor, flash);
        else arm.color = idleColor;
    }

    /// <summary>Builds placeholder images for any arm not assigned in the Inspector.</summary>
    private void EnsureVisuals()
    {
        // Keep serialized (real art) references; only build what's missing.
        const float third = 1f / 3f;
        if (up == null) up = Part("Up", new Vector2(third, 2 * third), new Vector2(2 * third, 1f));
        if (right == null) right = Part("Right", new Vector2(2 * third, third), new Vector2(1f, 2 * third));
        if (down == null) down = Part("Down", new Vector2(third, 0f), new Vector2(2 * third, third));
        if (left == null) left = Part("Left", new Vector2(0f, third), new Vector2(third, 2 * third));
        if (center == null) center = Part("Center", new Vector2(third, third), new Vector2(2 * third, 2 * third));
        Refresh();
    }

    /// <summary>Creates one plain arm image anchored inside the D-pad.</summary>
    private Image Part(string partName, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(partName, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }
}
