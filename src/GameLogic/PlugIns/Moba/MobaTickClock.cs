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

    /// <summary>How early a tick of the timer may come and still count as on time.</summary>
    private static readonly TimeSpan Tolerance = TimeSpan.FromMilliseconds(100);

    private readonly ConditionalWeakTable<object, StrongBox<DateTime>> _lastTicks = new();

    /// <summary>Forgets every owner: the next tick of each is a first one.</summary>
    public void Reset() => this._lastTicks.Clear();

    /// <summary>
    /// For a payment every <paramref name="period"/>: whether the one of an owner is due. It is scheduled from the scheduled time of the last one, so a timer
    /// which comes a few milliseconds early does not delay it a whole tick; after a long pause the schedule starts again.
    /// </summary>
    /// <param name="owner">The owner of the tick: the game context.</param>
    /// <param name="now">The current time.</param>
    /// <param name="period">The time between two payments.</param>
    /// <returns><see langword="true"/> when the payment is due (it is then noted).</returns>
    public bool TryTakePeriod(object owner, DateTime now, TimeSpan period)
    {
        var last = this._lastTicks.GetValue(owner, _ => new StrongBox<DateTime>(DateTime.MinValue));
        lock (last)
        {
            if (last.Value != DateTime.MinValue && now - last.Value < period - Tolerance)
            {
                return false;
            }

            last.Value = last.Value == DateTime.MinValue || now - last.Value > period + period ? now : last.Value + period;
            return true;
        }
    }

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
