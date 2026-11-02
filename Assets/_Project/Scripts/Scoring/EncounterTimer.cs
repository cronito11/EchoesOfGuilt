using UnityEngine;
using VContainer;

public class EncounterTimer : MonoBehaviour, IFrameTick
{
    private TimeManager timeManager;
    private ScoringManager scoring;

    private bool running; 

    public float Elapsed { get; private set; }

    [Inject]
    public void Construct(TimeManager timeManager, ScoringManager scoring)
    {
        this.timeManager = timeManager;
        this.scoring = scoring;
    }

    private void Start()
    {
        scoring.BeginEncounter();
        running = true;
        timeManager.RegisterFrame(this);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterFrame(this);
    }

    public void Tick(float deltaTime)
    {
        if (running)
            Elapsed += deltaTime;
    }

    public void Stop()
    {
        running = false;
        scoring.RegisterEncounterTime(Elapsed);
    }



}
