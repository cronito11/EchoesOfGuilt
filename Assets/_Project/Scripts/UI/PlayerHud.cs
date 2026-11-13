/*
 * Program:        Echoes of Guilt
 * File:           PlayerHud.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    Player HUD: animated health and sanity bars, low-sanity pulse and dash cooldown icon.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
using UnityEngine;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects TimeManager.
using VContainer;

/// <summary>Player HUD: health bar, sanity bar (pulses when low) and a radial dash cooldown icon.</summary>
public class PlayerHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private PlayerController player;
    [SerializeField] private HudBar healthBar;
    [SerializeField] private HudBar sanityBar;

    // GUI: purple = normal sanity; below the threshold the bar pulses between purple and pink-red as a warning.
    [Header("Sanity")]
    [SerializeField, Range(0f, 1f)] private float lowSanityThreshold = 0.3f;
    [SerializeField] private Color sanityColor = new(0.55f, 0.35f, 0.85f);
    [SerializeField] private Color lowSanityColor = new(0.85f, 0.2f, 0.45f);
    [SerializeField, Min(0f)] private float lowSanityPulseSpeed = 4f;

    // GUI: a radial fill around the dash icon refills during the cooldown; the icon is faded until dash is ready.
    [Header("Dash")]
    [Tooltip("Image Type = Filled (Radial 360). Fills up as the cooldown recovers.")]
    [SerializeField] private Image dashCooldownFill;
    [SerializeField] private Image dashIcon;
    [SerializeField] private Color dashReadyColor = Color.white;
    [SerializeField] private Color dashCooldownColor = new(1f, 1f, 1f, 0.35f);

    private TimeManager timeManager;
    private float pulseTime;

    // VContainer calls this after creation.
    /// <summary>Receives the TimeManager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    /// <summary>Subscribes to health and sanity changes and fills the bars.</summary>
    private void Start()
    {
        if (player == null)
            throw new System.InvalidOperationException($"{nameof(PlayerHud)} requires a player.");

        player.Health.OnChanged += HandleHealthChanged;
        player.Sanity.OnChanged += HandleSanityChanged;
        timeManager.RegisterFrame(this);

        healthBar.SetValue(player.Health.Current / player.Health.Maximum, true);
        sanityBar.SetValue(player.Sanity.Current / player.Sanity.Maximum, true);
    }

    /// <summary>Unsubscribes from events.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        if (player != null)
        {
            player.Health.OnChanged -= HandleHealthChanged;
            player.Sanity.OnChanged -= HandleSanityChanged;
        }
    }

    /// <summary>Animates the bars, sanity colour and dash icon.</summary>
    public void Tick(float deltaTime)
    {
        healthBar.Tick(deltaTime);
        sanityBar.Tick(deltaTime);
        UpdateSanityColor(deltaTime);
        UpdateDash();
    }

    /// <summary>Updates the health bar target.</summary>
    private void HandleHealthChanged(float current)
        => healthBar.SetValue(current / player.Health.Maximum);

    /// <summary>Updates the sanity bar target.</summary>
    private void HandleSanityChanged(float current)
        => sanityBar.SetValue(current / player.Sanity.Maximum);

    /// <summary>Pulses the sanity colour when sanity is low.</summary>
    private void UpdateSanityColor(float deltaTime)
    {
        if (sanityBar.Value > lowSanityThreshold)
        {
            pulseTime = 0f;
            sanityBar.SetColor(sanityColor);
            return;
        }

        pulseTime += deltaTime * lowSanityPulseSpeed;
        var pulse = (Mathf.Sin(pulseTime) + 1f) * 0.5f;
        sanityBar.SetColor(Color.Lerp(sanityColor, lowSanityColor, pulse));
    }

    /// <summary>Updates the dash cooldown fill and icon colour.</summary>
    private void UpdateDash()
    {
        var ready = player.DashCooldownNormalized <= 0f;

        if (dashCooldownFill != null)
            dashCooldownFill.fillAmount = 1f - player.DashCooldownNormalized;
        if (dashIcon != null)
            dashIcon.color = ready ? dashReadyColor : dashCooldownColor;
    }
}
