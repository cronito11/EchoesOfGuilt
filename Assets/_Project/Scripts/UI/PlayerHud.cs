using UnityEngine;
using UnityEngine.UI;
using VContainer;

public class PlayerHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private PlayerController player;
    [SerializeField] private HudBar healthBar;
    [SerializeField] private HudBar sanityBar;

    [Header("Sanity")]
    [SerializeField, Range(0f, 1f)] private float lowSanityThreshold = 0.3f;
    [SerializeField] private Color sanityColor = new(0.55f, 0.35f, 0.85f);
    [SerializeField] private Color lowSanityColor = new(0.85f, 0.2f, 0.45f);
    [SerializeField, Min(0f)] private float lowSanityPulseSpeed = 4f;

    [Header("Dash")]
    [Tooltip("Image Type = Filled (Radial 360). Fills up as the cooldown recovers.")]
    [SerializeField] private Image dashCooldownFill;
    [SerializeField] private Image dashIcon;
    [SerializeField] private Color dashReadyColor = Color.white;
    [SerializeField] private Color dashCooldownColor = new(1f, 1f, 1f, 0.35f);

    private TimeManager timeManager;
    private float pulseTime;

    [Inject]
    public void Construct(TimeManager timeManager)
    {
        this.timeManager = timeManager;
    }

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

    public void Tick(float deltaTime)
    {
        healthBar.Tick(deltaTime);
        sanityBar.Tick(deltaTime);
        UpdateSanityColor(deltaTime);
        UpdateDash();
    }

    private void HandleHealthChanged(float current)
        => healthBar.SetValue(current / player.Health.Maximum);

    private void HandleSanityChanged(float current)
        => sanityBar.SetValue(current / player.Sanity.Maximum);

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

    private void UpdateDash()
    {
        var ready = player.DashCooldownNormalized <= 0f;

        if (dashCooldownFill != null)
            dashCooldownFill.fillAmount = 1f - player.DashCooldownNormalized;
        if (dashIcon != null)
            dashIcon.color = ready ? dashReadyColor : dashCooldownColor;
    }
}
