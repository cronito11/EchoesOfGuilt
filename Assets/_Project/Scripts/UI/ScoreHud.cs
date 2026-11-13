/*
 * Program:        Echoes of Guilt
 * File:           ScoreHud.cs
 * Author:         Siying Li
 * Last Modified:  Siying Li
 * Date Modified:  2026-11-12
 * Description:    HUD score counter that counts up smoothly to the new total.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Siying Li  Add HUD hp, sanity bars, message box
 */
using TMPro;
using UnityEngine;
// External code: VContainer (hadashiA, MIT) - injects TimeManager and the score reader.
using VContainer;

/// <summary>HUD score counter that counts up smoothly to the new total.</summary>
public class ScoreHud : MonoBehaviour, IFrameTick
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private string format = "{0:N0}";
    [SerializeField, Min(0.01f)] private float countDuration = 0.3f;

    private TimeManager timeManager;
    private IScoreReader score;

    private float displayed;
    private float countSpeed;

    // VContainer calls this after creation.
    /// <summary>Receives the services the HUD needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IScoreReader score)
    {
        this.timeManager = timeManager;
        this.score = score;
    }

    /// <summary>Subscribes to score changes and shows the current score.</summary>
    private void Start()
    {
        score.OnScoreChanged += HandleScoreChanged;
        timeManager.RegisterFrame(this);

        displayed = score.TotalScore;
        Render();
    }

    /// <summary>Unsubscribes from events.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
        if (score != null)
            score.OnScoreChanged -= HandleScoreChanged;
    }

    /// <summary>Moves the shown number towards the real total.</summary>
    public void Tick(float deltaTime)
    {
        if (Mathf.Approximately(displayed, score.TotalScore))
            return;

        if (countSpeed <= 0f)
            HandleScoreChanged();

        displayed =Mathf.MoveTowards(displayed, score.TotalScore, countSpeed * deltaTime);
        Render();
    }

    /// <summary>Sets the count speed so the animation always takes countDuration.</summary>
    private void HandleScoreChanged()
        => countSpeed = Mathf.Abs(score.TotalScore - displayed) / countDuration;

    /// <summary>Writes the shown number to the text.</summary>
    private void Render()
        => scoreText.text = string.Format(format, Mathf.RoundToInt(displayed));
}
