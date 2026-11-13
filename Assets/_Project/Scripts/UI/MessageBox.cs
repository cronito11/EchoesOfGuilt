/*
 * Program:        Echoes of Guilt
 * File:           MessageBox.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    HUD message box that queues short messages and fades them in and out.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
using System.Collections.Generic;
using TMPro;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager.
using VContainer;

/// <summary>HUD message box. Shows queued messages one at a time with a fade in, a hold and a fade out.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class MessageBox : MonoBehaviour, IHudMessageService, IUnscaledFrameTick
{
    [SerializeField] private TMP_Text messageText;

    [Header("Timing")]
    [SerializeField, Min(0.1f)] private float defaultDuration = 2.5f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.2f;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.6f;

    private readonly Queue<(string text, float duration)> queue = new();
    private TimeManager timeManager;
    // GUI: the CanvasGroup alpha fades the whole box (background and text) together.
    private CanvasGroup group;

    private float elapsed;
    private float holdDuration;
    private bool showing;

    // VContainer calls this after creation.
    /// <summary>Receives the TimeManager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    /// <summary>Hides the box and makes it ignore clicks.</summary>
    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        // GUI: the box only displays information and never blocks clicks on the UI.
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    /// <summary>Checks the text reference and registers for unscaled ticks.</summary>
    private void Start()
    {
        if (messageText == null)
            throw new System.InvalidOperationException($"{nameof(MessageBox)} requires a message text.");

        timeManager.RegisterUnscaled(this);
    }

    /// <summary>Unregisters from the time manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    /// <summary>Queues a message with the default duration.</summary>
    public void Show(string message)
        => Show(message, defaultDuration);

    /// <summary>Queues a message; shows it right away if nothing is showing.</summary>
    public void Show(string message, float duration)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        queue.Enqueue((message, Mathf.Max(0f, duration)));
        if (!showing)
            ShowNext();
    }

    /// <summary>Clears all messages and hides the box.</summary>
    public void Clear()
    {
        queue.Clear();
        showing = false;
        group.alpha = 0f;
    }

    // Unscaled so messages keep real-time timing while panic slows the game down.
    /// <summary>Updates the fade and moves to the next message when done.</summary>
    public void UnscaledTick(float deltaTime)
    {
        if (!showing || timeManager.IsPaused)
            return;

        elapsed += deltaTime;
        group.alpha = CurrentAlpha();

        if (elapsed >= fadeInDuration + holdDuration + fadeOutDuration)
            ShowNext();
    }

    /// <summary>Shows the next queued message, or hides the box if the queue is empty.</summary>
    private void ShowNext()
    {
        if (queue.Count == 0)
        {
            Clear();
            return;
        }

        var (text, duration) = queue.Dequeue();
        messageText.text = text;
        holdDuration = duration;
        elapsed = 0f;
        showing = true;
        group.alpha = CurrentAlpha();
    }

    /// <summary>Gets the alpha for the current fade step.</summary>
    private float CurrentAlpha()
    {
        if (elapsed < fadeInDuration)
            return elapsed / fadeInDuration;

        var fadeOutStart = fadeInDuration + holdDuration;
        if (elapsed < fadeOutStart)
            return 1f;

        return fadeOutDuration <= 0f ? 0f : Mathf.Clamp01(1f - (elapsed - fadeOutStart) / fadeOutDuration);
    }

    /// <summary>Debug helper (Inspector context menu): shows a test message.</summary>
    [ContextMenu("Debug/Show Test Message")]
    private void DebugShow()
        => Show("A panic attack is coming...");
}
