// <copyright file="MuNormalPvpShares.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// How the prize of a boss where the players fight each other (the Red Dragon) is shared: 60 % by damage,
/// 20 % to the party with the most damage, 10 % to who gave the last hit and 10 % for taking part.
/// </summary>
public static class MuNormalPvpShares
{
    private const double ByDamage = 0.6;
    private const double ToTopParty = 0.2;
    private const double ToLastHit = 0.1;
    private const double ForTakingPart = 0.1;

    /// <summary>
    /// Gets the share of each fighter.
    /// </summary>
    /// <param name="damage">The damage of each fighter.</param>
    /// <param name="parties">The party of each fighter in the same order; <c>null</c> for who has none.</param>
    /// <param name="lastHit">The index of who gave the last hit; -1 if he doesn't take part.</param>
    /// <returns>The share of each fighter; they add up to 1. A part with no one to get it is shared among all the others.</returns>
    public static IReadOnlyList<double> Calculate(IReadOnlyList<double> damage, IReadOnlyList<object?> parties, int lastHit)
    {
        var count = damage.Count;
        var shares = new double[count];
        if (count == 0)
        {
            return shares;
        }

        var total = damage.Sum();
        var topParty = GetTopParty(damage, parties);
        var partyMembers = topParty is null ? 0 : parties.Count(p => ReferenceEquals(p, topParty));
        var weight = ByDamage + ForTakingPart;
        weight += partyMembers > 0 ? ToTopParty : 0;
        weight += lastHit >= 0 && lastHit < count ? ToLastHit : 0;

        for (var i = 0; i < count; i++)
        {
            shares[i] = ForTakingPart / count;
            shares[i] += total > 0 ? ByDamage * damage[i] / total : ByDamage / count;
            shares[i] += partyMembers > 0 && ReferenceEquals(parties[i], topParty) ? ToTopParty / partyMembers : 0;
            shares[i] += i == lastHit ? ToLastHit : 0;
            shares[i] /= weight;
        }

        return shares;
    }

    private static object? GetTopParty(IReadOnlyList<double> damage, IReadOnlyList<object?> parties)
    {
        object? top = null;
        var best = 0.0;
        foreach (var party in parties.Where(p => p is not null).Distinct())
        {
            var sum = damage.Where((_, i) => ReferenceEquals(parties[i], party)).Sum();
            if (sum > best)
            {
                best = sum;
                top = party;
            }
        }

        return top;
    }
}
