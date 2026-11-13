using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;

public class EndMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject endMenuPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private TMP_Text bossCompletionText;
    [SerializeField] private TMP_Text timeBonusText;
    [SerializeField] private TMP_Text fragmentPointsText;
    [SerializeField] private TMP_Text panicPreventionPointsText;
    [SerializeField] private TMP_Text bonusPointsText;
    [SerializeField] private TMP_Text totalScoreText;
    [SerializeField] private TMP_Text encounterTimeText;
    [SerializeField] private TMP_Text ResultText;
    [SerializeField] private TMP_Text levelNameText;

    private IScoreReader scoring;
    private IEncounterEvents encounterEvents;
    private TimeManager timeManager;
    private LevelCatalog levelCatalog;
    private bool isOpen;
    private IGameSceneManager sceneManager;

    [Inject]
    public void Construct(IScoreReader scoring,
        IEncounterEvents encounterEvents,
        IGameSceneManager sceneManager,
        TimeManager timeManager,
        LevelCatalog levelCatalog)
    {
        this.scoring = scoring;
        this.encounterEvents = encounterEvents;
        this.sceneManager = sceneManager;
        this.timeManager = timeManager;
        this.levelCatalog = levelCatalog;
    }

    private void Awake()
    {
        if (endMenuPanel == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires an EndMenuPanel reference.", this);
        else
            endMenuPanel.SetActive(false);

        if (retryButton == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires a retry button.", this);
        else
            retryButton.onClick.AddListener(Retry);

        if (menuButton == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires a menu button.", this);
        else
            menuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (retryButton == null || menuButton == null)
            return;

        var retryButtonText = retryButton.GetComponentInChildren<TMP_Text>();
        var menuButtonText = menuButton.GetComponentInChildren<TMP_Text>();
        retryButtonText.color = EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == retryButton.gameObject
            ? Color.black
            : Color.white;

        menuButtonText.color = EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == menuButton.gameObject
            ? Color.black
            : Color.white;
    }

    private void Start()
    {
        if (scoring == null)
            Debug.LogError($"{nameof(EndMenuUI)} could not receive {nameof(IScoreReader)}.", this);

        if (levelNameText != null && levelCatalog != null)
            levelNameText.text = levelCatalog.GetDisplayName(SceneManager.GetActiveScene().name);

        encounterEvents.Ended += Open;
    }

    private void OnDestroy()
    {
        if (encounterEvents != null)
            encounterEvents.Ended -= Open;
    }

    private void Open(EncounterOutcome outcome)
    {
        if (isOpen)
            return;

        isOpen = true;
        UpdateScore(outcome == EncounterOutcome.Win);
        endMenuPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
    }

    private void UpdateScore(bool isWin)
    {
        bossCompletionText.text = scoring.BossCompletionPoints.ToString();
        timeBonusText.text = scoring.TimeBonus.ToString();
        fragmentPointsText.text = scoring.FragmentPoints.ToString();
        panicPreventionPointsText.text = scoring.PanicPreventionPoints.ToString();
        bonusPointsText.text = scoring.BonusPoints.ToString();
        totalScoreText.text = scoring.TotalScore.ToString();
        encounterTimeText.text = $"{scoring.EncounterTime:F1}s";
        ResultText.text = isWin ? "YOU WIN!" : "YOU LOSE!";
    }

    public void Retry()
    {
        timeManager.SetPaused(false);
        if (!sceneManager.LoadScene(SceneManager.GetActiveScene().name))
        {
            Debug.LogError(
                $"{nameof(EndMenuUI)}: retry scene '{SceneManager.GetActiveScene().name}' was rejected.",
                this);
        }
    }

    public void ReturnToMainMenu()
    {
        timeManager.SetPaused(false);
        if (!sceneManager.LoadScene("MainMenu"))
        {
            Debug.LogError($"{nameof(EndMenuUI)}: return to MainMenu was rejected.", this);
        }
    }
}
