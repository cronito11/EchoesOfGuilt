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
    [SerializeField] private PlayerController player;
    [SerializeField] private BossHealth boss;

    private IScoreReader scoring;
    private EncounterTimer encounterTimer;
    private bool isOpen;
    private IGameSceneManager sceneManager;

    [Inject]
    public void Construct(IScoreReader scoring, EncounterTimer encounterTimer, IGameSceneManager sceneManager)
    {
        this.scoring = scoring;
        this.encounterTimer = encounterTimer;
        this.sceneManager = sceneManager;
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
            menuButton.onClick.AddListener(ToMenu);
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

    private void OnEnable()
    {
        if (player != null)
            player.Died += HandlePlayerDeath;
        if (boss != null)
            boss.Died += HandleBossDeath;
    }

    private void OnDisable()
    {
        if (player != null)
            player.Died -= HandlePlayerDeath;
        if (boss != null)
            boss.Died -= HandleBossDeath;
    }

    private void HandlePlayerDeath()
    {
        Open(false);
    }

    private void HandleBossDeath()
    {
        Open(true);
    }

    private void Start()
    {
        if (scoring == null)
            Debug.LogError($"{nameof(EndMenuUI)} could not receive {nameof(IScoreReader)}.", this);
    }

    private void Open(bool isWin)
    {
        if (isOpen)
            return;

        isOpen = true;
        encounterTimer.Stop();
        UpdateScore(isWin);
        endMenuPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
        Time.timeScale = 0f;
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
        Time.timeScale = 1f;
        if (!sceneManager.LoadScene("Level1Scene"))
        {
            Debug.LogError($"{nameof(EndMenuUI)}: return to Level1Scene was rejected.", this);
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (!sceneManager.LoadScene("MainMenu"))
        {
            Debug.LogError($"{nameof(EndMenuUI)}: return to MainMenu was rejected.", this);
        }
    }

    public void ToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenuScene");
    }
}
