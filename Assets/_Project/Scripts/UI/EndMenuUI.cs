using System.Collections;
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
    [SerializeField] private PlayerController player;
    [SerializeField] private BossHealth boss;
    [Header("Player Death")]
    [Tooltip("Extra pause after the death animation finishes before the menu appears.")]
    [SerializeField, Min(0f)] private float deathMenuDelay = 0.5f;
    [Tooltip("Safety limit: open the menu after this many seconds even if the death animation never reports finishing.")]
    [SerializeField, Min(0f)] private float maxDeathWait = 8f;

    private IScoreReader scoring;
    private EncounterTimer encounterTimer;
    private TimeManager timeManager;
    private PanicController panicController;
    private LevelCatalog levelCatalog;
    private bool isOpen;
    private bool playerDying;
    private IGameSceneManager sceneManager;

    [Inject]
    public void Construct(IScoreReader scoring,
        EncounterTimer encounterTimer,
        IGameSceneManager sceneManager,
        TimeManager timeManager,
        PanicController panicController,
        LevelCatalog levelCatalog)
    {
        this.scoring = scoring;
        this.encounterTimer = encounterTimer;
        this.sceneManager = sceneManager;
        this.timeManager = timeManager;
        this.panicController = panicController;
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
        if (playerDying || isOpen)
            return;
        playerDying = true;
        // Freeze the score timer and stop panic popups right away; the menu waits for the death animation.
        encounterTimer.Stop();
        panicController.StopPanicSystem();

        var playerAnimator = player.GetComponent<PlayerAnimator>();
        if (playerAnimator == null || !playerAnimator.HasAnimator)
        {
            Open(false);
            return;
        }
        StartCoroutine(OpenAfterDeathAnimation(playerAnimator));
    }

    private IEnumerator OpenAfterDeathAnimation(PlayerAnimator playerAnimator)
    {
        var finished = false;
        void OnFinished() => finished = true;
        playerAnimator.DeathAnimationFinished += OnFinished;

        // Scaled time, so it stays in step with the Animator under TimeManager's time scale.
        var waited = 0f;
        while (!finished && waited < maxDeathWait)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        playerAnimator.DeathAnimationFinished -= OnFinished;

        if (deathMenuDelay > 0f)
            yield return new WaitForSeconds(deathMenuDelay);
        Open(false);
    }

    private void HandleBossDeath()
    {
        // A player who already died stays lost, even if the boss dies during the death animation.
        if (playerDying)
            return;
        Open(true);
    }

    private void Start()
    {
        if (scoring == null)
            Debug.LogError($"{nameof(EndMenuUI)} could not receive {nameof(IScoreReader)}.", this);

        if (levelNameText != null && levelCatalog != null)
            levelNameText.text = levelCatalog.GetDisplayName(SceneManager.GetActiveScene().name);
    }

    private void Open(bool isWin)
    {
        if (isOpen)
            return;

        isOpen = true;
        panicController.StopPanicSystem();
        encounterTimer.Stop();
        UpdateScore(isWin);
        endMenuPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
        timeManager.SetPaused(true);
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
