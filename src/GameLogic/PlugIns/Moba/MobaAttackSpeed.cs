// <copyright file="MobaAttackSpeed.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// THE attack speed of a MOBA champion, one source for bots and players (user decision, 2026-11-28). The champion has one speed factor (smaller is faster): the
/// invested agility on a gradual curve, divided by the speed bonus of pieces, pets, auras, buffs and masteries (<see cref="MobaF10Ledger.HitRateRatio"/>). A bot
/// runs its attack clock on it; the client of a player receives the attack speed number whose animation hits just as often.
/// <para>
/// Until then the server sent the native attack speed with a cap of 70 which did not work (measured in game, 2026-11-28: with 3,000 agility a Knight hit slower
/// than with none, with 15,000 twice as often as the cap meant) while the bots ran on their own curve, so a balance measured with bots did not hold for players.
/// </para>
/// <para>
/// The animation of the client (<c>SetAttackSpeed</c> of the client) plays at <c>0.25 + 0.004 x speed</c> and one blow of a one-handed sword takes 282.5 ms at
/// speed 1 (measured in game with a Blade Master at speeds 53, 70 and 200). Other animations were not measured.
/// </para>
/// </summary>
public static class MobaAttackSpeed
{
    /// <summary>The play speed of the attack animation of the client without attack speed.</summary>
    public const double ClientBaseSpeed = 0.25;

    /// <summary>The play speed a point of attack speed adds in the client.</summary>
    public const double ClientSpeedPerPoint = 0.004;

    /// <summary>The seconds one blow takes in the client at play speed 1 (one-handed sword, measured).</summary>
    public const double ClientBlowSecondsAtUnitSpeed = 0.2825;

    /// <summary>The highest number sent: above it the client changes its formula.</summary>
    public const int MaximumClientSpeed = 508;

    /// <summary>Invested agility which would halve the factor twice over (30,000, the maximum of a stat, halves it).</summary>
    private const double AgilityRange = 60000.0;

    /// <summary>The floor of the agility part of the factor.</summary>
    private const double MinimumAgilityFactor = 0.45;

    /// <summary>The agility part of the speed factor.</summary>
    /// <param name="investedAgility">The agility above the baseline of a champion.</param>
    /// <returns>The factor, 1 without invested agility, 0.5 with 30,000.</returns>
    public static double AgilityFactor(double investedAgility)
        => Math.Clamp(1.0 - (Math.Max(0.0, investedAgility) / AgilityRange), MinimumAgilityFactor, 1.0);

    /// <summary>The speed factor of a champion (smaller is faster).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The factor.</returns>
    public static double FactorOf(Player champion)
    {
        var agility = champion.Attributes is { } a ? a[Stats.TotalAgility] - MobaCloneFactory.BaselineStatValue : 0f;
        var factor = AgilityFactor(agility * MobaF10Probe.Of(champion, "stat:agilidad"));
        return MobaF10Ledger.Enabled ? factor / MobaF10Ledger.HitRateRatio(champion) : factor;
    }

    /// <summary>The blows per second of a speed factor: what the attack clock of a bot gives (two blows per cycle).</summary>
    /// <param name="factor">The speed factor.</param>
    /// <returns>The blows per second.</returns>
    public static double BlowsPerSecond(double factor) => 2.0 / (MobaAttackRhythm.Cycle.TotalSeconds * factor);

    /// <summary>The attack speed number at which the client of a player hits as often as the attack clock with a speed factor.</summary>
    /// <param name="factor">The speed factor.</param>
    /// <returns>The number for the client.</returns>
    public static ushort ClientSpeedFor(double factor)
    {
        var speed = ((BlowsPerSecond(factor) * ClientBlowSecondsAtUnitSpeed) - ClientBaseSpeed) / ClientSpeedPerPoint;
        return (ushort)Math.Clamp(Math.Round(speed), 0, MaximumClientSpeed);
    }

    /// <summary>The attack speed and the magic speed to send to a client about a player: the one speed of a MOBA champion, the speed of the normal game (<see cref="NormalAttackSpeed"/>) otherwise.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The two numbers.</returns>
    public static (ushort Attack, ushort Magic) SentFor(Player player)
    {
        if (player.IsMobaClone)
        {
            var speed = ClientSpeedFor(FactorOf(player));
            return (speed, speed);
        }

        if (player.Attributes is not { } attributes)
        {
            return default;
        }

        var normalSpeed = NormalAttackSpeed.Of(attributes);
        return (normalSpeed, normalSpeed);
    }
}
