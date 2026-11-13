/*
 * Program:        Echoes of Guilt
 * File:           BossHud.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    Boss HUD: name, animated health bar, phase markers and shield colour.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects TimeManager.
using VContainer;

/// <summary>Boss HUD: name, health bar, phase markers and shield colour.</summary>
public class BossHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private BossController boss;
    // GUI: root panel of the boss HUD; hidden when the boss dies.
    [SerializeField] private GameObject root;
    [SerializeField] private HudBar healthBar;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private string bossName = "Boss 1";

    // GUI: thin vertical markers on the bar show where each new phase starts, so the player can see how close the next
    // phase is.
    [Header("Phase Markers")]
    [Tooltip("Stretched over the bar; markers are anchored by each phase's health ratio.")]
    [SerializeField] private RectTransform markerContainer;
    [SerializeField] private Image markerPrefab;
    [SerializeField] private Color markerUpcomingColor = Color.white;
    [SerializeField] private Color markerPassedColor = new(1f, 1f, 1f, 0.25f);

    // GUI: dark red = can be damaged; grey = shielded (shots are blocked).
    [Header("Colors")]
    [SerializeField] private Color healthColor = new(0.75f, 0.1f, 0.15f);
    [SerializeField] private Color invulnerableColor = new(0.5f, 0.5f, 0.55f);

    private readonly List<Image> markers = new();
    private TimeManager timeManager;

    // VContainer calls this after creation.
    /// <summary>Receives the TimeManager.</summary>
    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

    /// <summary>Sets the name, builds the markers, fills the bar and subscribes to boss events.</summary>
    private void Start()
    {
        if (boss == null)
            throw new System.InvalidOperationException($"{nameof(BossHud)} requires a boss.");

        if (nameText != null)
            nameText.text = bossName;

        BuildMarkers();
        healthBar.SetValue(boss.Health.NormalizedHealth, true);

        boss.Health.Damaged += HandleDamaged;
        boss.Health.Died += HandleDied;
        boss.PhaseChanged += HandlePhaseChanged;
        timeManager.RegisterFrame(this);
    }

    /// <summary>Unsubscribes from events.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        if (boss != null)
        {
            boss.Health.Damaged -= HandleDamaged;
            boss.Health.Died -= HandleDied;
            boss.PhaseChanged -= HandlePhaseChanged;
        }
    }

    /// <summary>Animates the bar and sets its colour by invulnerability.</summary>
    public void Tick(float deltaTime)
    {
        healthBar.Tick(deltaTime);
        healthBar.SetColor(boss.Health.IsInvulnerable ? invulnerableColor : healthColor);
    }

    /// <summary>Creates one marker per phase (except the first) at that phase's health ratio.</summary>
    private void BuildMarkers()
    {
        var phases = boss.Data.phases;
        if (markerContainer == null || markerPrefab == null || phases == null)
            return;

        // Phase 0 starts at full health, so it gets no marker.
        for (var i = 1; i < phases.Length; i++)
        {
            var marker = Instantiate(markerPrefab, markerContainer);
            var rect = marker.rectTransform;
            var ratio = phases[i].enterAtHealthRatio;
            // GUI: anchoring min/max X to the ratio places the marker at that percentage of the bar width at any
            // resolution.
            rect.anchorMin = new Vector2(ratio, 0f);
            rect.anchorMax = new Vector2(ratio, 1f);
            rect.anchoredPosition = Vector2.zero;
            markers.Add(marker);
        }

        RefreshMarkers(boss.PhaseIndex);
    }

    /// <summary>Fades markers for phases that have already started.</summary>
    private void RefreshMarkers(int phaseIndex)
    {
        for (var i = 0; i < markers.Count; i++)
            markers[i].color = i + 1 <= phaseIndex ? markerPassedColor : markerUpcomingColor;
    }

    /// <summary>Updates the bar when the boss takes damage.</summary>
    private void HandleDamaged()
        => healthBar.SetValue(boss.Health.NormalizedHealth);

    /// <summary>Updates the markers when the phase changes.</summary>
    private void HandlePhaseChanged(int phaseIndex)
        => RefreshMarkers(phaseIndex);

    /// <summary>Empties the bar and hides the boss HUD when the boss dies.</summary>
    private void HandleDied()
    {
        healthBar.SetValue(0f);
        if (root != null)
            root.SetActive(false);
    }
}
