using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

public class BossHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private BossController boss;
    [SerializeField] private GameObject root;
    [SerializeField] private HudBar healthBar;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private string bossName = "Boss 1";

    [Header("Phase Markers")]
    [Tooltip("Stretched over the bar; markers are anchored by each phase's health ratio.")]
    [SerializeField] private RectTransform markerContainer;
    [SerializeField] private Image markerPrefab;
    [SerializeField] private Color markerUpcomingColor = Color.white;
    [SerializeField] private Color markerPassedColor = new(1f, 1f, 1f, 0.25f);

    [Header("Colors")]
    [SerializeField] private Color healthColor = new(0.75f, 0.1f, 0.15f);
    [SerializeField] private Color invulnerableColor = new(0.5f, 0.5f, 0.55f);

    private readonly List<Image> markers = new();
    private TimeManager timeManager;

    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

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

    public void Tick(float deltaTime)
    {
        healthBar.Tick(deltaTime);
        healthBar.SetColor(boss.Health.IsInvulnerable ? invulnerableColor : healthColor);
    }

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
            rect.anchorMin = new Vector2(ratio, 0f);
            rect.anchorMax = new Vector2(ratio, 1f);
            rect.anchoredPosition = Vector2.zero;
            markers.Add(marker);
        }

        RefreshMarkers(boss.PhaseIndex);
    }

    private void RefreshMarkers(int phaseIndex)
    {
        for (var i = 0; i < markers.Count; i++)
            markers[i].color = i + 1 <= phaseIndex ? markerPassedColor : markerUpcomingColor;
    }

    private void HandleDamaged()
        => healthBar.SetValue(boss.Health.NormalizedHealth);

    private void HandlePhaseChanged(int phaseIndex)
        => RefreshMarkers(phaseIndex);

    private void HandleDied()
    {
        healthBar.SetValue(0f);
        if (root != null)
            root.SetActive(false);
    }
}
