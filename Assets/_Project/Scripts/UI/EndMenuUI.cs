/*
 * Program:        Echoes of Guilt
 * File:           EndMenuUI.cs
 * Author:         Chiayi Lin
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    End-of-encounter menu: result, score breakdown, and Retry / Main Menu buttons.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-11  Chiayi Lin                  Add EndMenu
 *   2026-11-11  Chiayi Lin                  Select Retry button when open EndMenu and change the text color
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 *   2026-11-12  Chiayi Lin                  Stop mini game while game over, and setting health recover and sanity reward
 *   2026-11-12  Yu-Hsuan Chen               Add player animations
 *   2026-11-12  Chiayi Lin                  Add Level2Scene
 *   2026-11-12  Yu-Hsuan Chen               Add Encounter scripts
 *   2026-11-27  Chiayi Lin                  Add next level in EndMenu and modify PauseMenu
 *   2026-12-03  Chiayi Lin                  Add difficulty effect
 *   2026-12-04  Yu-Hsuan Chen               Modify sequence and path challenge and fix level3 next btn in EndMenu
 *   2026-12-05  Ernest Kukurudziak          Inject RunProgress
 *   2026-12-06  Ernest Kukurudziak          Next button is shown after level 3
 */
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
// External code: VContainer (hadashiA, MIT) - injects score, encounter events, scene manager, TimeManager and
// LevelCatalog.
using VContainer;

/// <summary>End menu: result, level name, score breakdown, time, and Retry / Main Menu buttons.</summary>
public class EndMenuUI : MonoBehaviour
{
    // GUI layout: one panel with the result title, level name, a score table (one text per category), then two
    // buttons.
    [SerializeField] private GameObject endMenuPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextLevelButton;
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
    private RunProgress runProgress;
    private bool isOpen;
    private string nextLevel;
    private IGameSceneManager sceneManager;

    // VContainer calls this after creation.
    /// <summary>Receives the services the menu needs.</summary>
    [Inject]
    public void Construct(IScoreReader scoring,
        IEncounterEvents encounterEvents,
        IGameSceneManager sceneManager,
        TimeManager timeManager,
        LevelCatalog levelCatalog,
        RunProgress runProgress)
    {
        this.scoring = scoring;
        this.encounterEvents = encounterEvents;
        this.sceneManager = sceneManager;
        this.timeManager = timeManager;
        this.levelCatalog = levelCatalog;
        this.runProgress = runProgress;
    }

    /// <summary>Hides the panel and hooks up the buttons.</summary>
    private void Awake()
    {
        // nextLevel = levelCatalog.GetNextLevel(SceneManager.GetActiveScene().name);
        // if (string.IsNullOrEmpty(nextLevel))
        // {
        //     nextLevelButton.gameObject.SetActive(false);
        // }

        if (endMenuPanel == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires an EndMenuPanel reference.", this);
        else
            endMenuPanel.SetActive(false);

        if (retryButton == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires a retry button.", this);
        else
            retryButton.onClick.AddListener(Retry);

        if (nextLevelButton == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires a next level button.", this);
        else
            nextLevelButton.onClick.AddListener(() =>
            {
                string activeSceneName = SceneManager.GetActiveScene().name;
                runProgress.MarkBeaten(activeSceneName);
                timeManager.SetPaused(false);
                if (!sceneManager.LoadScene(levelCatalog.restRoomScene))
                {
                    Debug.LogError($"{nameof(EndMenuUI)}: next level was rejected.", this);
                    return;
                }
            });

        if (menuButton == null)
            Debug.LogError($"{nameof(EndMenuUI)} requires a menu button.", this);
        else
            menuButton.onClick.AddListener(ReturnToMainMenu);
    }

    /// <summary>Highlights the selected button text so keyboard/gamepad navigation is clear.</summary>
    private void Update()
    {
        if (retryButton == null || menuButton == null)
            return;

        var retryButtonText = retryButton.GetComponentInChildren<TMP_Text>();
        var menuButtonText = menuButton.GetComponentInChildren<TMP_Text>();
        var nextLevelButtonText = nextLevelButton.GetComponentInChildren<TMP_Text>();
        // GUI: the selected button's highlight is light, so its text turns black; the other button keeps white text.
        retryButtonText.color = EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == retryButton.gameObject
            ? Color.black
            : Color.white;

        menuButtonText.color = EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == menuButton.gameObject
            ? Color.black
            : Color.white;

        nextLevelButtonText.color = EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == nextLevelButton.gameObject
            ? Color.black
            : Color.white;
    }

    /// <summary>Sets the level name and waits for the encounter to end.</summary>
    private void Start()
    {
        if (scoring == null)
            Debug.LogError($"{nameof(EndMenuUI)} could not receive {nameof(IScoreReader)}.", this);

        if (levelNameText != null && levelCatalog != null)
            levelNameText.text = levelCatalog.GetDisplayName(SceneManager.GetActiveScene().name);

        encounterEvents.Ended += Open;
    }

    /// <summary>Unsubscribes from the encounter event.</summary>
    private void OnDestroy()
    {
        if (encounterEvents != null)
            encounterEvents.Ended -= Open;
    }

    /// <summary>Opens the menu once with the final score.</summary>
    private void Open(EncounterOutcome outcome)
    {
        if (isOpen)
            return;

        isOpen = true;
        UpdateScore(outcome == EncounterOutcome.Win);
        endMenuPanel.SetActive(true);
        // GUI: pre-select Retry so keyboard/gamepad players can confirm right away.
        EventSystem.current?.SetSelectedGameObject(retryButton.gameObject);
    }

    /// <summary>Fills in the score breakdown and result title.</summary>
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
        nextLevelButton.gameObject.SetActive(isWin); // && !string.IsNullOrEmpty(nextLevel)
    }

    /// <summary>Unpauses and reloads the current level.</summary>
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

    /// <summary>Unpauses and loads the main menu.</summary>
    public void ReturnToMainMenu()
    {
        timeManager.SetPaused(false);
        if (!sceneManager.LoadScene("MainMenu"))
        {
            Debug.LogError($"{nameof(EndMenuUI)}: return to MainMenu was rejected.", this);
        }
    }
}
