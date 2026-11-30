using System.Collections;
using UnityEngine;
using TMPro;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class CutsceneController : MonoBehaviour
{
    [Header("UI")]
    public GameObject dialogueBox;
    public TMP_Text bodyText;

    [Header("Shots")]
    public CinemachineCamera openingShot;
    public DialogueLine[] lines;

    public float charsPerSecond = 40f;

    int index = -1;
    bool isTyping;
    Coroutine typingRoutine;

    void Start()
    {
        dialogueBox.SetActive(false);
        SetActiveCamera(openingShot);
        StartCoroutine(BeginAfterDelay(1.5f));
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
        typingRoutine = StartCoroutine(TypeText(line.text));
    }

    IEnumerator TypeText(string full)
    {
        isTyping = true;
        bodyText.text = full;
        bodyText.maxVisibleCharacters = 0;

        for (int i = 0; i <= full.Length; i++)
        {
            bodyText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(1f / charsPerSecond);
        }
        isTyping = false;
    }

    void FinishTyping()
    {
        StopCoroutine(typingRoutine);
        bodyText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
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
        dialogueBox.SetActive(false);
        //load next scene
    }
}