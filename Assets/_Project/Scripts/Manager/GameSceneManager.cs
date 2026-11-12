using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameSceneManager : MonoBehaviour, IGameSceneManager
{
    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.4f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.4f;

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

        fadeGroup.alpha = 1f;
        fadeGroup.interactable = false;

        SetTransitioning(true);
    }

    private IEnumerator Start()
    {
        if (!isConfigured)
            yield break;

        yield return FadeTo(0f, fadeInDuration);

        SetTransitioning(false);
    }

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

    private void SetLoadingVisible(bool visible)
    {
        isLoadingVisible = visible;
        loadingRoot.SetActive(visible);
    }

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

    private void SetTransitioning(bool transitioning)
    {
        IsTransitioning = transitioning;
        fadeGroup.blocksRaycasts = transitioning;
    }
}