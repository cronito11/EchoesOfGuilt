using System.Collections.Generic;
using TMPro;
using UnityEngine;
using VContainer;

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
    private CanvasGroup group;

    private float elapsed;
    private float holdDuration;
    private bool showing;

    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void Start()
    {
        if (messageText == null)
            throw new System.InvalidOperationException($"{nameof(MessageBox)} requires a message text.");

        timeManager.RegisterUnscaled(this);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    public void Show(string message)
        => Show(message, defaultDuration);

    public void Show(string message, float duration)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        queue.Enqueue((message, Mathf.Max(0f, duration)));
        if (!showing)
            ShowNext();
    }

    public void Clear()
    {
        queue.Clear();
        showing = false;
        group.alpha = 0f;
    }

    // Unscaled so messages keep real-time timing while panic slows the game down.
    public void UnscaledTick(float deltaTime)
    {
        if (!showing || timeManager.IsPaused)
            return;

        elapsed += deltaTime;
        group.alpha = CurrentAlpha();

        if (elapsed >= fadeInDuration + holdDuration + fadeOutDuration)
            ShowNext();
    }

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

    private float CurrentAlpha()
    {
        if (elapsed < fadeInDuration)
            return elapsed / fadeInDuration;

        var fadeOutStart = fadeInDuration + holdDuration;
        if (elapsed < fadeOutStart)
            return 1f;

        return fadeOutDuration <= 0f ? 0f : Mathf.Clamp01(1f - (elapsed - fadeOutStart) / fadeOutDuration);
    }

    [ContextMenu("Debug/Show Test Message")]
    private void DebugShow()
        => Show("A panic attack is coming...");
}
