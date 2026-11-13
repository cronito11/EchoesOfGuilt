using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VContainer;

public sealed class PauseMenu : MonoBehaviour, IUnscaledFrameTick
{
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Input")]
    [SerializeField] private InputActionReference pauseAction;

    [Header("Navigation")]
    [SerializeField] private GameObject firstSelected;     
    [SerializeField] private GameObject settingsFirstSelected;

    private const string HudTag = "HUD";//turn the hud off when pausemenu is openned

    private TimeManager timeManager;
    private IGameSceneManager sceneManager;
    private GameObject[] hudObjects;
    private CanvasGroup pauseGroup;
    private bool isOpen;
    private bool isSettingsOpen;

    [Inject]
    public void Construct(TimeManager timeManager, IGameSceneManager sceneManager)
    {
        this.timeManager = timeManager;
        this.sceneManager = sceneManager;
    }

    private void Awake()
    {
        SetActive(pausePanel, false);
        SetActive(settingsPanel, false);

        if (pausePanel != null && !pausePanel.TryGetComponent(out pauseGroup))
            pauseGroup = pausePanel.AddComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (pauseAction != null)
            pauseAction.action.Enable();
    }

    private void OnDisable()
    {
        if (pauseAction != null)
            pauseAction.action.Disable();
    }

    private void Start()
    {
        hudObjects = GameObject.FindGameObjectsWithTag(HudTag);

        timeManager.RegisterUnscaled(this);
    }

    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    public void UnscaledTick(float deltaTime)
    {
        if (pauseAction == null)
            return;

        if (pauseAction.action.WasPressedThisFrame())
            Toggle();
    }

    private void Toggle()
    {
        if (!isOpen)
            Pause();
        else if (isSettingsOpen)
            CloseSettings();
        else
            Resume();
    }





    private void Pause()
    {
        if (isOpen || sceneManager.IsTransitioning)
            return;

        isOpen = true;
        timeManager.SetPaused(true);
        SetActive(pausePanel, true);
        SetHudVisible(false);

        Select(firstSelected);
    }
    public void Resume()
    {
        if (!isOpen)
            return;

        isOpen = false;
        isSettingsOpen = false;
        SetPauseButtonsInteractable(true);
        SetActive(settingsPanel, false);
        SetActive(pausePanel, false);
        SetHudVisible(true);
        EventSystem.current?.SetSelectedGameObject(null);
        timeManager.SetPaused(false);
    }






    public void OpenSettings()
    {
        if (!isOpen || isSettingsOpen)
            return;

        isSettingsOpen = true;
        SetPauseButtonsInteractable(false);
        SetActive(settingsPanel, true);
        Select(settingsFirstSelected);
    }
    public void CloseSettings()
    {
        if (!isOpen || !isSettingsOpen)
            return;

        isSettingsOpen = false;
        SetActive(settingsPanel, false);
        SetPauseButtonsInteractable(true);
        Select(firstSelected);
    }



    private void SetPauseButtonsInteractable(bool value)
    {
        if (pauseGroup != null)
            pauseGroup.interactable = value;
    }



    public void RestartBoss()
    {
        if (!isOpen || isSettingsOpen)
            return;

        sceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void ReturnToMainMenu()
    {
        if (!isOpen || isSettingsOpen)
            return;

        sceneManager.LoadScene(mainMenuSceneName);
    }



    private static void Select(GameObject target)
    {
        if (target != null)
            EventSystem.current?.SetSelectedGameObject(target);
    }

    private void SetHudVisible(bool visible)
    {
        if (hudObjects == null)
            return;

        foreach (var hud in hudObjects)
            SetActive(hud, visible);
    }

    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}