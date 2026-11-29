// <copyright file="MobaTickClock.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;

/// <summary>
/// The clock of a periodic MOBA upkeep which pays "so much per second". Every game server runs the match tick with its own one second timer, so the time since
/// the last tick has to be kept <b>per game server</b> (2026-11-29): with one shared field, a champion was paid only the time since the tick of ANOTHER server,
/// a fraction of a second which depended on how the timers happened to line up when the server started.
/// </summary>
public sealed class MobaTickClock
{
    private const double FirstSeconds = 1.0;
    private const double MinimumSeconds = 0.05;
    private const double MaximumSeconds = 2.5;

    private readonly ConditionalWeakTable<object, StrongBox<DateTime>> _lastTicks = new();

    /// <summary>Notes a tick of an owner and gives the seconds since its previous one.</summary>
    /// <param name="owner">The owner of the tick: the game context.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The seconds to pay.</returns>
    public double Advance(object owner, DateTime now)
    {
        var last = this._lastTicks.GetValue(owner, _ => new StrongBox<DateTime>(DateTime.MinValue));
        lock (last)
        {
            var seconds = last.Value == DateTime.MinValue ? FirstSeconds : Math.Clamp((now - last.Value).TotalSeconds, MinimumSeconds, MaximumSeconds);
            last.Value = now;
            return seconds;
        }
    }
}
