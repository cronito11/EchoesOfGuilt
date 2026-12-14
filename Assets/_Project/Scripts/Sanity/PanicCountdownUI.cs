/*
 * Program:        Echoes of Guilt
 * File:           PanicCountdownUI.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-12-04
 * Description:    World-space panic HUD above the player: countdown ring, phase label, sanity, Red Lock and
 *                 forced-panic warning.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-27  Luis Eduardo Orjuela Rojas  Fixing panic attacks feedback, and rhytm UI updated
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Finish Panic attack interfaces
 *   2026-11-29  Luis Eduardo Orjuela Rojas  Fixng panic control UI in both levels
 *   2026-12-04  Yu-Hsuan Chen               Update UI for redlock
 *   2026-12-04  Luis Eduardo Orjuela Rojas  add level 3 boss interaction
 */
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

/// <summary>World-space panic HUD: countdown ring, phase label, sanity, Red Lock and forced-panic warning.</summary>
public class PanicCountdownUI : MonoBehaviour
{
    // GUI: "FORCED!" warning that pulses when a boss forces the next panic.
    [Header("Forced Panic Feedback")]
    [SerializeField] private GameObject forcedWarning;
    [SerializeField] private RectTransform forcedPulseTarget;
    [SerializeField, Min(0.01f)] private float forcedPulseDuration = 0.35f;
    [SerializeField, Min(0f)] private float forcedPulseAmount = 0.15f;

    private bool showingForcedWarning;
    private Vector3 forcedPulseBaseScale;
    private float forcedPulseElapsed;

    // GUI: label above the ring (PANIC IN / FOCUS IN / BRACE / LOCKED / FORCED!).
    [Header("Phase Labels")]
    [SerializeField] private TMP_Text countdownLabel;
    [SerializeField] private string waitingLabel = "PANIC IN";
    [SerializeField] private string transitionLabel = "FOCUS IN";
    [Tooltip("Buildup label when the coming panic is a Red Lock (no mini-game).")]
    [SerializeField] private string braceLabel = "BRACE";
    [Tooltip("Label while a Red Lock holds the player in place.")]
    [SerializeField] private string lockedLabel = "LOCKED";
    [SerializeField] private string forcedLabel = "FORCED!";

    [Header("Red Lock")]
    [SerializeField]
    private Color lockedColor =
        new Color32(201, 91, 106, 255);

    [Tooltip("How fast the LOCKED ring pulses.")]
    [SerializeField, Min(0f)] private float lockPulseSpeed = 8f;

    [Tooltip("HUD message shown when a Red Lock starts.")]
    [SerializeField] private string lockedMessage = "Frozen in fear... you can't move!";

    private PanicController panicController;
    private IHudMessageService hudMessages;

    // GUI: the HUD follows the player and turns to face the camera.
    [Header("World Position")]
    [SerializeField] private Transform followTarget;
    [SerializeField] private Transform worldRoot;

    [SerializeField]
    private Vector3 worldOffset =
        new Vector3(0f, 0.6f, 0f);

    [SerializeField] private Camera facingCamera;
    [SerializeField] private bool faceCamera = true;

    // GUI: radial ring and seconds text; the ring changes from cream to red as panic gets close.
    [Header("Countdown")]
    [Tooltip("Child containing the ring, label and seconds. Not this script.")]
    [SerializeField] private GameObject countdownRoot;

    [SerializeField] private Image countdownFill;
    [SerializeField] private TMP_Text secondsText;

    [Header("Sanity")]
    [SerializeField] private TMP_Text sanityText;

    [Tooltip("Keep sanity visible outside the countdown.")]
    [SerializeField] private bool showSanityWhileWaiting = true;

    [Header("Countdown Colors")]
    [SerializeField]
    private Color startColor =
        new Color32(232, 225, 211, 255);

    [SerializeField]
    private Color imminentColor =
        new Color32(182, 83, 83, 255);

    [Header("Countdown Particles")]
    [SerializeField] private ParticleSystem[] countdownParticles;

    [SerializeField, Min(0f)]
    private float maximumEmissionRate = 1.5f;

    private bool particlesActive;

    // VContainer calls this after creation (External Code: VContainer).
    /// <summary>Receives the panic controller and, if registered, the HUD message service.</summary>
    [Inject]
    public void Construct(PanicController panicController, IObjectResolver resolver)
    {
        this.panicController = panicController;
        resolver.TryResolve(out hudMessages);
    }

    /// <summary>Sets up particles and subscribes to panic events.</summary>
    private void Start()
    {
        if (facingCamera == null)
            facingCamera = Camera.main;

        ConfigureParticles();
        ResetVisual();

        if (panicController != null)
        {
            panicController.OnChallengeRequested += HandleChallengeRequested;
            panicController.OnForcedPanicPendingChanged += OnForcedPanicPendingChanged;
        }

        RefreshCountdown(0f);
    }

    /// <summary>Unsubscribes from panic events.</summary>
    private void OnDestroy()
    {
        if (panicController != null)
        {
            panicController.OnChallengeRequested -= HandleChallengeRequested;
            panicController.OnForcedPanicPendingChanged -= OnForcedPanicPendingChanged;
        }
    }

    /// <summary>Shows the HUD message when a Red Lock starts.</summary>
    private void HandleChallengeRequested(bool showMinigame)
    {
        if (showMinigame || hudMessages == null)
            return;

        // Clear the queue so an older message can't delay this past the short lock.
        hudMessages.Clear();
        hudMessages.Show(lockedMessage, panicController.LockDuration);
    }

    /// <summary>Redraws the countdown when a forced panic becomes pending or clears.</summary>
    private void OnForcedPanicPendingChanged(bool pending)
    {
        if (isActiveAndEnabled)
            RefreshCountdown(0f);
    }

    /// <summary>Follows the player and refreshes the countdown every frame.</summary>
    private void LateUpdate()
    {
        FollowPlayer();
        RefreshCountdown(Time.unscaledDeltaTime);
    }

    /// <summary>Shows the right label, ring, seconds and particles for the current panic stage.</summary>
    private void RefreshCountdown(float unscaledDeltaTime)
    {
        bool systemActive =
            panicController != null &&
            panicController.IsRunning &&
            panicController.isActiveAndEnabled;

        if (!systemActive)
        {
            ResetVisual();
            return;
        }

        bool transitioning = panicController.IsBuildingUp;
        bool locked = panicController.IsLocked;
        bool forcedPending = panicController.IsForcedPanicPending && !transitioning && !locked;
        bool countingDown = panicController.IsCountingDown;
        bool showCountdown = forcedPending || countingDown || transitioning || locked;

        UpdateSanity(showCountdown);
        SetCountdownVisible(showCountdown);
        SetForcedWarningVisible(forcedPending);

        if (forcedPending)
        {
            SetCountdownLabel(forcedLabel, imminentColor);

            if (countdownFill != null)
            {
                countdownFill.fillAmount = 1f;
                countdownFill.color = imminentColor;
            }

            if (secondsText != null)
                secondsText.text = string.Empty;

            StartParticlesIfNeeded();
            SetEmission(maximumEmissionRate);

            if (!panicController.IsPaused)
                UpdateForcedPulse(unscaledDeltaTime);
        }
        else if (transitioning)
        {
            SetCountdownLabel(
                panicController.IsUnavoidable ? braceLabel : transitionLabel,
                imminentColor
            );

            UpdateCountdown(
                panicController.BuildupProgress,
                panicController.BuildupRemaining,
                true);

            StartParticlesIfNeeded();
            SetEmission(maximumEmissionRate);
        }
        else if (locked)
        {
            UpdateLock();

            StartParticlesIfNeeded();
            SetEmission(maximumEmissionRate);
        }
        else if (countingDown)
        {
            float progress = panicController.PanicCountdownProgress;

            SetCountdownLabel(waitingLabel, startColor);
            UpdateCountdown(progress, panicController.PanicCountdownRemaining, false);

            StartParticlesIfNeeded();
            SetEmission(progress * maximumEmissionRate);
        }
        else
        {
            StopParticles();
        }

        SetParticlesPaused(panicController.IsPaused);
    }

    /// <summary>Hides everything when disabled.</summary>
    private void OnDisable()
    {
        ResetVisual();
    }

    /// <summary>Moves the HUD above the player and faces it toward the camera.</summary>
    private void FollowPlayer()
    {
        if (worldRoot == null)
            return;

        if (followTarget != null)
            worldRoot.position = followTarget.position + worldOffset;

        if (faceCamera && facingCamera != null)
            worldRoot.rotation = facingCamera.transform.rotation;
    }

    /// <summary>Shows the sanity percentage.</summary>
    private void UpdateSanity(bool countingDown)
    {
        if (sanityText == null)
            return;

        bool visible = showSanityWhileWaiting || countingDown;

        if (sanityText.gameObject.activeSelf != visible)
            sanityText.gameObject.SetActive(visible);

        if (!visible)
            return;

        int percentage = Mathf.RoundToInt(
            panicController.SanityRatio * 100f
        );

        sanityText.text = $"SANITY {percentage}%";
    }

    /// <summary>Shows or hides the countdown group.</summary>
    private void SetCountdownVisible(bool visible)
    {
        if (countdownRoot != null &&
            countdownRoot.activeSelf != visible)
        {
            countdownRoot.SetActive(visible);
        }
    }

    /// <summary>Updates the ring fill, seconds text and colour.</summary>
    private void UpdateCountdown(
    float progress,
    float remaining,
    bool transitioning)
    {
        progress = Mathf.Clamp01(progress);
        remaining = Mathf.Max(0f, remaining);

        Color color = transitioning
            ? imminentColor
            : Color.Lerp(startColor, imminentColor, progress);

        if (countdownFill != null)
        {
            countdownFill.fillAmount = transitioning
                ? 1f - progress
                : progress;

            countdownFill.color = color;
        }

        if (secondsText != null)
        {
            secondsText.text = $"{Mathf.CeilToInt(remaining)}s";
            secondsText.color = color;
        }
    }

    /// <summary>Pulsing red LOCKED ring that drains until the Red Lock ends.</summary>
    private void UpdateLock()
    {
        // Pulse in real time: game time is slowed during the lock. Freeze the pulse while paused.
        float pulse = panicController.IsPaused
            ? 1f
            : Mathf.PingPong(Time.unscaledTime * lockPulseSpeed, 1f);

        Color color = lockedColor;
        color.a = Mathf.Lerp(0.45f, 1f, pulse);

        SetCountdownLabel(lockedLabel, color);

        if (countdownFill != null)
        {
            countdownFill.fillAmount = 1f - panicController.LockProgress;
            countdownFill.color = color;
        }

        if (secondsText != null)
        {
            // One decimal: the whole lock is only about 1.5 s.
            secondsText.text = $"{panicController.LockRemaining:0.0}s";
            secondsText.color = color;
        }
    }

    /// <summary>Shows or hides the forced-panic warning and starts its pulse.</summary>
    private void SetForcedWarningVisible(bool visible)
    {
        if (forcedWarning != null && forcedWarning.activeSelf != visible)
            forcedWarning.SetActive(visible);

        if (showingForcedWarning == visible)
            return;

        showingForcedWarning = visible;

        if (visible)
        {
            forcedPulseElapsed = 0f;

            if (forcedPulseTarget != null)
                forcedPulseBaseScale = forcedPulseTarget.localScale;
        }
        else if (forcedPulseTarget != null)
        {
            forcedPulseTarget.localScale = forcedPulseBaseScale;
        }
    }

    /// <summary>Scales the forced-panic warning in a single pulse.</summary>
    private void UpdateForcedPulse(float unscaledDeltaTime)
    {
        if (forcedPulseTarget == null)
            return;

        float duration = Mathf.Max(0.01f, forcedPulseDuration);
        forcedPulseElapsed = Mathf.Min(forcedPulseElapsed + unscaledDeltaTime, duration);

        float progress = forcedPulseElapsed / duration;
        float pulse = Mathf.Sin(progress * Mathf.PI) * forcedPulseAmount;

        forcedPulseTarget.localScale = progress >= 1f
            ? forcedPulseBaseScale
            : forcedPulseBaseScale * (1f + pulse);
    }

    /// <summary>Sets the phase label text and colour.</summary>
    private void SetCountdownLabel(string message, Color color)
    {
        if (countdownLabel == null)
            return;

        if (countdownLabel.text != message)
            countdownLabel.text = message;

        countdownLabel.color = color;
    }

    /// <summary>Hides the countdown, warning, particles and sanity text.</summary>
    private void ResetVisual()
    {
        SetForcedWarningVisible(false);
        SetCountdownVisible(false);
        StopParticles();

        if (countdownFill != null)
            countdownFill.fillAmount = 0f;

        if (secondsText != null)
            secondsText.text = string.Empty;

        if (sanityText != null &&
            sanityText.gameObject.activeSelf)
        {
            sanityText.gameObject.SetActive(false);
        }
    }

    /// <summary>Sets the countdown particles to loop in unscaled time with no emission.</summary>
    private void ConfigureParticles()
    {
        if (countdownParticles == null)
            return;

        foreach (ParticleSystem particles in countdownParticles)
        {
            if (particles == null)
                continue;

            particles.Stop(
                false,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            var main = particles.main;
            main.useUnscaledTime = true;
            main.loop = true;
            main.playOnAwake = false;
            main.prewarm = false;
            main.startDelay = 0f;

            var emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new ParticleSystem.Burst[0]);
        }

        particlesActive = false;
    }

    /// <summary>Starts the countdown particles if they are not running.</summary>
    private void StartParticlesIfNeeded()
    {
        if (particlesActive)
            return;

        particlesActive = true;

        if (countdownParticles == null)
            return;

        foreach (ParticleSystem particles in countdownParticles)
        {
            if (particles == null)
                continue;

            particles.Stop(
                false,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            var emission = particles.emission;
            emission.rateOverTime = 0f;

            particles.Play(false);
        }
    }

    /// <summary>Sets the particle emission rate.</summary>
    private void SetEmission(float rate)
    {
        if (countdownParticles == null)
            return;

        foreach (ParticleSystem particles in countdownParticles)
        {
            if (particles == null)
                continue;

            var emission = particles.emission;
            emission.rateOverTime = Mathf.Max(0f, rate);
        }
    }

    /// <summary>Pauses or resumes the particles with the game.</summary>
    private void SetParticlesPaused(bool paused)
    {
        if (!particlesActive || countdownParticles == null)
            return;

        foreach (ParticleSystem particles in countdownParticles)
        {
            if (particles == null)
                continue;

            if (paused && particles.isPlaying)
                particles.Pause(false);
            else if (!paused && particles.isPaused)
                particles.Play(false);
        }
    }

    /// <summary>Stops and clears the countdown particles.</summary>
    private void StopParticles()
    {
        if (!particlesActive)
            return;

        particlesActive = false;

        if (countdownParticles == null)
            return;

        foreach (ParticleSystem particles in countdownParticles)
        {
            if (particles == null)
                continue;

            var emission = particles.emission;
            emission.rateOverTime = 0f;

            particles.Stop(
                false,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }
}