/*
 * Program:        Echoes of Guilt
 * File:           DialogueLine.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Data structure for dialogue line
 * External Code:  None
 *
 * Revision History:
 *   2026-11-30  Ernest Kukurudziak  Created struc with lines, who says them and a corresponding camera to this fragment of cutscene
 *   2026-11-30  Ernest Kukurudziak  added raw cutscene 1
 *   2026-12-05  Ernest Kukurudziak  Add an AudioClip to character to have a different blip sfx (there is a default one)
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */

using Unity.Cinemachine;
using UnityEngine;

/// <summary>One line of cutscene dialogue with its camera shot and optional typing sound.</summary>
[System.Serializable]
public class DialogueLine
{
    public string speakerName; //will use in future cutscenes (maybe)
    [TextArea(2, 5)] public string text;
    public CinemachineCamera shotCamera;

    [Header("Different typing blip (optional)")]
    public AudioClip typeClip;
}