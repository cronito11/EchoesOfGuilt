using TMPro;
using UnityEngine;
using VContainer;

public class ScoreHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private string format = "{0:N0}";
    [SerializeField, Min(0.01f)] private float countDuration = 0.3f;

    private TimeManager timeManager;
    private IScoreReader score;

    private float displayed;
    private float countSpeed;

    [Inject]
    public void Construct(TimeManager timeManager, IScoreReader score)
    {
        this.timeManager = timeManager;
        this.score = score;
    }

    private void Start()
    {
        score.OnScoreChanged += HandleScoreChanged;
        timeManager.RegisterFrame(this);

        displayed = score.TotalScore;
        Render();
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        if (score != null)
            score.OnScoreChanged -= HandleScoreChanged;
    }

    public void Tick(float deltaTime)
    {
        if (Mathf.Approximately(displayed, score.TotalScore))
            return;

        if (countSpeed <= 0f)
            HandleScoreChanged();

        displayed =Mathf.MoveTowards(displayed, score.TotalScore, countSpeed * deltaTime);
        Render();
    }

    private void HandleScoreChanged()
        => countSpeed = Mathf.Abs(score.TotalScore - displayed) / countDuration;

    private void Render()
        => scoreText.text = string.Format(format, Mathf.RoundToInt(displayed));
}
