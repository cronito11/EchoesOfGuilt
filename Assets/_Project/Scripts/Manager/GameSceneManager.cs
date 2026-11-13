/*
 * Program:        Echoes of Guilt
 * File:           GameSceneManager.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-11-11
 * Description:    Loads scenes asynchronously behind a fade and a loading screen with a progress bar.
 * External Code:  None
 *
 * Revision History:
 *   2026-11-11  Luis Eduardo Orjuela Rojas  Add main menu transition
 */
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Loads scenes with a fade-out, a loading screen with a progress bar, and a fade-in.</summary>
public sealed class GameSceneManager : MonoBehaviour, IGameSceneManager
{
    // GUI: a full-screen black CanvasGroup fades in/out to hide scene changes.
    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.4f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.4f;

    // GUI: loading panel with "Loading... NN%" text and a filled progress bar.
    [Header("Loading")]
    [SerializeField] private GameObject loadingRoot;
    [SerializeField] private TMP_Text loadingText;
    [SerializeField] private Image progressFill;

    [SerializeField, Min(0f)]
    private float minimumLoadingDuration = 0.6f;

    [SerializeField]
    private float spinnerSpeed = 180f;

    public bool IsTransitioning { get; private set; }

    private bool isConfigured;
    private bool isLoadingVisible;

    /// <summary>Checks setup and starts fully black, so the scene fades in.</summary>
    private void Awake()
    {
        isConfigured = fadeGroup != null && loadingRoot != null;

        if (!isConfigured)
        {
            Debug.LogError(
                "GameSceneManager: assign Fade Group and Loading Root.",
                this
            );
            return;
        }

        SetLoadingVisible(false);

        // GUI: start opaque so the first frame of the scene is hidden.
        fadeGroup.alpha = 1f;
        fadeGroup.interactable = false;

        SetTransitioning(true);
    }

    /// <summary>Fades the screen in when the scene starts.</summary>
    private IEnumerator Start()
    {
        if (!isConfigured)
            yield break;

        yield return FadeTo(0f, fadeInDuration);

        SetTransitioning(false);
    }

    /// <summary>Starts loading a scene if no transition is running.</summary>
    public bool LoadScene(string sceneName)
    {
        if (!isConfigured || IsTransitioning)
            return false;

        if (string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Cannot load scene '{sceneName}'. " +
                "Check its name and build scene list.",
                this
            );
            return false;
        }

        SetTransitioning(true);
        StartCoroutine(TransitionToScene(sceneName));

        return true;
    }

    /// <summary>Fade out, show loading, load the scene in the background, activate it, then fade in.</summary>
    private IEnumerator TransitionToScene(string sceneName)
    {
        // Finish the fade before starting the load.
        yield return FadeTo(1f, fadeOutDuration);

        UpdateLoadingProgress(0f);
        SetLoadingVisible(true);

        // Give the loading UI a frame before requesting the scene.
        yield return null;

        float loadingStartedAt = Time.unscaledTime;
        AsyncOperation operation = null;

        try
        {
            operation = SceneManager.LoadSceneAsync(
                sceneName,
                LoadSceneMode.Single
            );

            if (operation != null)
                operation.allowSceneActivation = false;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }

        if (operation == null)
        {
            SetLoadingVisible(false);

            yield return FadeTo(0f, fadeInDuration);

            SetTransitioning(false);
            yield break;
        }

        // With activation disabled, Unity loads up to 0.9.
        while (operation.progress < 0.9f ||
               Time.unscaledTime - loadingStartedAt <
               minimumLoadingDuration)
        {
            UpdateLoadingProgress(operation.progress / 0.9f);
            yield return null;
        }

        UpdateLoadingProgress(1f);

        if (loadingText != null)
            loadingText.text = "Preparing scene...";

        // Render the ready state before activating the scene.
        yield return null;

        operation.allowSceneActivation = true;

        while (!operation.isDone)
            yield return null;

        // Give the new scene a frame to initialize.
        yield return null;

        SetLoadingVisible(false);

        yield return FadeTo(0f, fadeInDuration);

        SetTransitioning(false);
    }

    /// <summary>Updates the progress bar and percentage text.</summary>
    private void UpdateLoadingProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (progressFill != null)
            progressFill.fillAmount = progress;

        if (loadingText != null)
        {
            int percentage = Mathf.FloorToInt(progress * 100f);
            loadingText.text = $"Loading… {percentage}%";
        }
    }

    /// <summary>Shows or hides the loading panel.</summary>
    private void SetLoadingVisible(bool visible)
    {
        isLoadingVisible = visible;
        loadingRoot.SetActive(visible);
    }

    /// <summary>Fades the overlay to a target alpha using unscaled time (works while paused).</summary>
    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float initialAlpha = fadeGroup.alpha;

        if (duration <= 0f)
        {
            fadeGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            // GUI: SmoothStep gives an ease-in/ease-out fade instead of a linear one.
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            fadeGroup.alpha = Mathf.Lerp(
                initialAlpha,
                targetAlpha,
                easedProgress
            );

            yield return null;
        }

        fadeGroup.alpha = targetAlpha;
    }

    /// <summary>Sets the transition flag and blocks clicks on the UI during the transition.</summary>
    private void SetTransitioning(bool transitioning)
    {
        IsTransitioning = transitioning;
        fadeGroup.blocksRaycasts = transitioning;
    }
}