/*
 * Program:        Echoes of Guilt
 * File:           ISubject.cs
 * Author:         Luis Eduardo Orjuela Rojas
 * Last Modified:  Luis Eduardo Orjuela Rojas
 * Date Modified:  2026-10-18
 * Description:    Generic subject interface for the Observer design pattern.
 * External Code:  None
 *
 * Revision History:
 *   2026-10-18  Luis Eduardo Orjuela Rojas  Add player controllers sanity, health, and time system
 */
/// <summary>Subject that pushes data to registered observers.</summary>
public interface ISubject<t>
{
    /// <summary>Adds an observer.</summary>
    void Register(IObserver<t> observer);
    /// <summary>Removes an observer.</summary>
    void Unregister(IObserver<t> observer);
    /// <summary>Sends data to every registered observer.</summary>
    void Notify(t data);
}