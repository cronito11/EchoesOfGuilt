/*
 * Program:        Echoes of Guilt
 * File:           DialogueLine.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-11-30
 * Description:    Data structure for dialogue line
 * External Code:  None
 *
 * Revision History:
 *   2026-11-30  Ernets Kukurudziak          Created struc with lines, who says them and a corresponding camera to this fragment of cutscene  
 *   2026-12-05  Ernest Kukurudziak          Add an AudioClip to character to have a different blip sfx (there is a default one)
 */

using Unity.Cinemachine;
using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    public string speakerName; //will use in future cutscenes (maybe)
    [TextArea(2, 5)] public string text;
    public CinemachineCamera shotCamera;

    [Header("Different typing blip (optional)")]
    public AudioClip typeClip;
}