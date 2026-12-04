/*
 * Program:        Echoes of Guilt
 * File:           PauseMenu.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Yu-Hsuan Chen
 * Date Modified:  2026-12-04
 * Description:    Pause menu toggled by the Pause input: resume, settings, restart and main menu.
 * External Code:  VContainer by hadashiA (MIT License) - https://github.com/hadashiA/VContainer
 *
 * Revision History:
 *   2026-11-12  Ernest Kukurudziak  added Pause Menu
 *   2026-12-04  Yu-Hsuan Chen       Settings panel reuses the Options popup: inject it; Esc closing it doesn't resume
 */
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
// External code: VContainer (hadashiA, MIT) - injects TimeManager, the scene manager and the settings panel.
using VContainer;
using VContainer.Unity;

/// <summary>Pause menu: pauses the game, hides the HUD, and offers Resume, Settings, Restart and Main Menu.</summary>
public sealed class PauseMenu : MonoBehaviour, IUnscaledFrameTick
{
    // GUI: the pause panel holds the main buttons; the settings panel opens on top of it.
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Input")]
    [SerializeField] private InputActionReference pauseAction;

    // GUI: first button selected when each panel opens, for keyboard/gamepad navigation.
    [Header("Navigation")]
    [SerializeField] private GameObject firstSelected;     
    [SerializeField] private GameObject settingsFirstSelected;

    private const string HudTag = "HUD";//turn the hud off when pausemenu is openned

    private TimeManager timeManager;
    private IGameSceneManager sceneManager;
    private GameObject[] hudObjects;
    // GUI: CanvasGroup used to disable the pause buttons while settings are open.
    private CanvasGroup pauseGroup;
    private bool isOpen;
    private bool isSettingsOpen;
    private int settingsClosedFrame = -1;

    // VContainer calls this after creation.
    /// <summary>Receives the services the menu needs.</summary>
    [Inject]
    public void Construct(TimeManager timeManager, IGameSceneManager sceneManager, IObjectResolver resolver)
    {
        this.timeManager = timeManager;
        this.sceneManager = sceneManager;

        if (settingsPanel != null)
            resolver.InjectGameObject(settingsPanel);
    }

    /// <summary>Hides both panels and adds a CanvasGroup to the pause panel if needed.</summary>
    private void Awake()
    {
        SetActive(pausePanel, false);
        SetActive(settingsPanel, false);

        if (pausePanel != null && !pausePanel.TryGetComponent(out pauseGroup))
            pauseGroup = pausePanel.AddComponent<CanvasGroup>();
    }

    /// <summary>Enables the pause input.</summary>
    private void OnEnable()
    {
        if (pauseAction != null)
            pauseAction.action.Enable();
    }

    /// <summary>Disables the pause input.</summary>
    private void OnDisable()
    {
        if (pauseAction != null)
            pauseAction.action.Disable();
    }

    /// <summary>Finds the HUD objects (tagged "HUD") and registers for unscaled ticks.</summary>
    private void Start()
    {
        hudObjects = GameObject.FindGameObjectsWithTag(HudTag);

        timeManager.RegisterUnscaled(this);
    }

    /// <summary>Unregisters from the time manager.</summary>
    private void OnDestroy()
    {
        if (timeManager != null)
            timeManager.UnregisterUnscaled(this);
    }

    /// <summary>Checks the pause input every frame, even while paused.</summary>
    public void UnscaledTick(float deltaTime)
    {
        if (pauseAction == null)
            return;

        if (pauseAction.action.WasPressedThisFrame() && Time.frameCount != settingsClosedFrame)
            Toggle();
    }

    /// <summary>Pause button: opens the menu, closes settings if open, or resumes.</summary>
    private void Toggle()
    {
        if (!isOpen)
            Pause();
        else if (isSettingsOpen)
            CloseSettings();
        else
            Resume();
    }





    /// <summary>Pauses the game, shows the panel, hides the HUD and selects the first button.</summary>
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
    /// <summary>Closes the menu, shows the HUD again and resumes the game.</summary>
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






    /// <summary>Opens settings on top of the pause panel and locks the pause buttons.</summary>
    public void OpenSettings()
    {
        if (!isOpen || isSettingsOpen)
            return;

        isSettingsOpen = true;
        SetPauseButtonsInteractable(false);
        SetActive(settingsPanel, true);
        Select(settingsFirstSelected);
    }
    /// <summary>Closes settings and goes back to the pause buttons.</summary>
    public void CloseSettings()
    {
        if (!isOpen || !isSettingsOpen)
            return;

        isSettingsOpen = false;
        settingsClosedFrame = Time.frameCount;
        SetActive(settingsPanel, false);
        SetPauseButtonsInteractable(true);
        Select(firstSelected);
    }



    /// <summary>Enables or disables the pause panel's buttons.</summary>
    private void SetPauseButtonsInteractable(bool value)
    {
        if (pauseGroup != null)
            pauseGroup.interactable = value;
    }



    /// <summary>Restarts the current level.</summary>
    public void RestartBoss()
    {
        if (!isOpen || isSettingsOpen)
            return;

        sceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    /// <summary>Returns to the main menu.</summary>
    public void ReturnToMainMenu()
    {
        if (!isOpen || isSettingsOpen)
            return;

        sceneManager.LoadScene(mainMenuSceneName);
    }



    /// <summary>Selects a UI object for keyboard/gamepad navigation.</summary>
    private static void Select(GameObject target)
    {
        if (target != null)
            EventSystem.current?.SetSelectedGameObject(target);
    }

    /// <summary>Shows or hides all HUD objects so the pause menu is not covered.</summary>
    private void SetHudVisible(bool visible)
    {
        if (hudObjects == null)
            return;

        foreach (var hud in hudObjects)
            SetActive(hud, visible);
    }

    /// <summary>Activates or deactivates an object if it exists.</summary>
    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
            target.SetActive(value);
    }
}