// <copyright file="MobaAttackRhythm.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// One blow of the attack clock of a bot.
/// </summary>
/// <param name="IsAction">Whether it is the action of the cycle (a skill of the rotation, or a basic attack without one ready); otherwise the basic attack between two actions.</param>
/// <param name="AtUtc">The time the blow was scheduled for. The cooldowns run on it, not on the moment the timer woke the bot.</param>
/// <param name="Late">How long after its scheduled time the blow was taken.</param>
public readonly record struct MobaAttackBeat(bool IsAction, DateTime AtUtc, TimeSpan Late);

/// <summary>
/// The attack clock of a bot (2026-11-28). A cycle lasts <see cref="Cycle"/> times the attack speed factor of the champion and holds two blows, evenly spread:
/// the action and a basic attack. The next blow is scheduled from the scheduled time of the last one, not from the moment the bot woke up, so the blows per
/// second follow the attack speed (1 % faster = 1 % more blows). Until then the bot only acted on its 280 ms brain ticks: more speed could give FEWER blows, and a
/// few milliseconds of the timer decided whether a basic attack happened at all (the same duel gave 17 % to 55 % of wins).
/// </summary>
public sealed class MobaAttackRhythm
{
    /// <summary>The cycle at speed factor 1. With it the average blows per second of all classes and levels stay what they were with the old rhythm.</summary>
    public static readonly TimeSpan Cycle = TimeSpan.FromMilliseconds(1330);

    /// <summary>
    /// How much of a delay is carried over (made up with an earlier next blow). It covers the jitter of the timer; a longer pause (walking, crowd control,
    /// nobody in reach) is lost, so a bot never comes back with a burst of owed blows.
    /// </summary>
    public static readonly TimeSpan MaxCarry = TimeSpan.FromMilliseconds(100);

    private DateTime _nextUtc;
    private bool _nextIsBasic;

    /// <summary>Whether a blow is due.</summary>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> if <see cref="TryTake"/> would give a blow.</returns>
    public bool IsDue(DateTime now) => now >= this._nextUtc;

    /// <summary>Takes the due blow and schedules the next one half a cycle after it.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="speedFactor">The attack speed factor of the champion (smaller is faster).</param>
    /// <returns>The blow, or <see langword="null"/> if none is due yet.</returns>
    public MobaAttackBeat? TryTake(DateTime now, double speedFactor)
    {
        if (now < this._nextUtc)
        {
            return null;
        }

        var started = this._nextUtc != default;
        var late = started ? now - this._nextUtc : TimeSpan.Zero;
        var at = !started ? now : late > MaxCarry ? now - MaxCarry : this._nextUtc;
        var isAction = !this._nextIsBasic;
        this._nextUtc = at + TimeSpan.FromTicks((long)(Cycle.Ticks * speedFactor / 2));
        this._nextIsBasic = isAction;
        return new MobaAttackBeat(isAction, at, late);
    }

    /// <summary>Takes the due blow as an action, whichever came next: for a blow outside the fight (the last hit on a creep on the way).</summary>
    /// <param name="now">The current time.</param>
    /// <param name="speedFactor">The attack speed factor of the champion.</param>
    /// <returns>The blow, or <see langword="null"/> if none is due yet.</returns>
    public MobaAttackBeat? TryTakeAction(DateTime now, double speedFactor)
    {
        if (now < this._nextUtc)
        {
            return null;
        }

        this._nextIsBasic = false;
        return this.TryTake(now, speedFactor);
    }

    /// <summary>Holds the next blow back (after a jump); an action comes first when it is over.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="wait">The wait.</param>
    public void Delay(DateTime now, TimeSpan wait)
    {
        this._nextUtc = now + wait;
        this._nextIsBasic = false;
    }
}
