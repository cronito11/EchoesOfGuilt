/*
 * Program:        Echoes of Guilt
 * File:           IObserver.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Generic observer interface for the Observer design pattern.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Observer that receives data pushed by an ISubject.</summary>
public interface IObserver<t>
{
    /// <summary>Called by the subject when it notifies observers.</summary>
    void Tick(t data);
}
