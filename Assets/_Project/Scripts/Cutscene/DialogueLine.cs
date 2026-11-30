using Unity.Cinemachine;
using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    public string speakerName; //will use in future cutscenes (maybe)
    [TextArea(2, 5)] public string text;
    public CinemachineCamera shotCamera;
}