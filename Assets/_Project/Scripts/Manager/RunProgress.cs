/*
 * Program:        Echoes of Guilt
 * File:           RunProgress.cs
 * Author:         Ernest Kukurudziak
 * Last Modified:  Ernest Kukurudziak
 * Date Modified:  2026-12-06
 * Description:    Remembers the last level the player beat during the current run.
 * External Code:  None
 *
 * Revision History:
 *   2026-12-06  Ernest Kukurudziak  Added cutscenes 2 and 3, between level scene
 */
using UnityEngine;

/// <summary>Remembers the last level the player beat during this run.</summary>
public sealed class RunProgress
{
    public string LastBeatenLevel { get; private set; }
    /// <summary>Records a level as beaten.</summary>
    public void MarkBeaten(string level) => LastBeatenLevel = level;
    /// <summary>Forgets the last beaten level.</summary>
    public void Clear() => LastBeatenLevel = null;
}
