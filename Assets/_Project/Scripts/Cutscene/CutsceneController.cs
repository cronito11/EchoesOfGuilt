/*
 * Program:        Echoes of Guilt
 * File:           CutsceneController.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-11
 * Description:    Changes text in textbox during cutsecenes and switches virtual cameras after player input (space)
 * External Code:  None
 *
 * Revision History:
 *   2026-11-30  Ernets Kukurudziak          Add text typing and camera switch logic
 *   2026-12-05  Ernest Kukurudziak          Add bliping sound after amount of characters are typed in text
 *   2026-12-11  Ernest Kukurudziak          Add "next" prompt shown once a line is fully typed
 */

using System.Collections;
using UnityEngine;
using TMPro;
using Unity.Cinemachine;
using UnityEngine.InputSystem;
using VContainer;

public class CutsceneController : MonoBehaviour
{
    [Header("UI")]
    public GameObject dialogueBox;
    public TMP_Text bodyText;
    public TMP_Text nextPrompt;

    [Header("Shots")]
    public CinemachineCamera openingShot;
    public DialogueLine[] lines;

    [Header("Next Scene")]
    public string nextSceneName;

    [Header("Typing Sound")]
    public AudioSource typeAudio;
    public AudioClip defaultTypeClip;
    public int charsPerBlip = 5;
    [Range(0f, 0.2f)] public float pitchVar = 0.05f;


    public float charsPerSecond = 40f;

    private IGameSceneManager sceneManager;
    private RunProgress runProgress;

    int index = -1;
    bool isTyping;
    Coroutine typingRoutine;
    Coroutine blinkRoutine;

    void Start()
    {
        dialogueBox.SetActive(false);
        SetNextPromptVisible(false);
        SetActiveCamera(openingShot);
        StartCoroutine(BeginAfterDelay(1.5f));
    }

    [Inject]
    public void Construct(IGameSceneManager sceneManager, RunProgress runProgress)
    {
        this.sceneManager = sceneManager;
        this.runProgress = runProgress;
    }

    IEnumerator BeginAfterDelay(float t)
    {
        yield return new WaitForSeconds(t);
        NextLine();
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame || index < 0) return;

        if (isTyping)
            FinishTyping(); //first press shows full line
        else
            NextLine(); //second press goes to next phrase
    }

    void NextLine()
    {
        index++;
        if (index >= lines.Length) { EndCutscene(); return; }

        var line = lines[index];
        SetActiveCamera(line.shotCamera);
        dialogueBox.SetActive(true);

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeText(line.text, line.typeClip));
    }

    IEnumerator TypeText(string full, AudioClip clip)
    {
        isTyping = true;
        SetNextPromptVisible(false);
        bodyText.text = full;
        bodyText.maxVisibleCharacters = 0;

        AudioClip useClip = clip != null ? clip : defaultTypeClip;//if no new sound assigned, use default

        for (int i = 0; i <= full.Length; i++)
        {
            bodyText.maxVisibleCharacters = i;

            if(i > 0 && i % charsPerBlip == 0)//play sound every [charsPerblip] amount
            {
                typeAudio.pitch = 1f + Random.Range(-pitchVar, pitchVar);
                typeAudio.PlayOneShot(useClip); 
            }
            yield return new WaitForSeconds(1f / charsPerSecond);
        }
        isTyping = false;
        SetNextPromptVisible(true);
    }

    void FinishTyping()
    {
        StopCoroutine(typingRoutine);
        bodyText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        SetNextPromptVisible(true);
    }

    void SetNextPromptVisible(bool visible)
    {
        if (!nextPrompt) return;

        if (blinkRoutine != null) { StopCoroutine(blinkRoutine); blinkRoutine = null; }
        nextPrompt.gameObject.SetActive(visible);
        if (visible) blinkRoutine = StartCoroutine(BlinkPrompt());
    }

    IEnumerator BlinkPrompt()
    {
        float t = 0f;
        while (true)
        {
            float wave = (Mathf.Cos(t * 1.5f * 2f * Mathf.PI) + 1f) * 0.5f;
            nextPrompt.alpha = Mathf.Lerp(0.2f, 1f, wave);
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    void SetActiveCamera(CinemachineCamera cam)
    {
        //raise only the chosen camer a
        foreach (var l in lines)
            if (l.shotCamera) l.shotCamera.Priority = 0;
        openingShot.Priority = 0;
        cam.Priority = 10;
    }

    void EndCutscene()
    {
        Debug.Log("Cutscene ended");
        dialogueBox.SetActive(false);
        SetNextPromptVisible(false);
        runProgress?.MarkBeaten(nextSceneName);
        if (!string.IsNullOrEmpty(nextSceneName) && sceneManager != null)
        {
            Debug.Log(nextSceneName);
            sceneManager.LoadScene(nextSceneName);
        }

    }
}