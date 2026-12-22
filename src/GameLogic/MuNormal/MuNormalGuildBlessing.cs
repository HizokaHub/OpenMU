// <copyright file="MuNormalGuildBlessing.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// The blessing of Erohim: more experience and more drops for the guild which did the most damage.
/// </summary>
public static class MuNormalGuildBlessing
{
    /// <summary>
    /// The factor on the experience and on the chance of the drops.
    /// </summary>
    public const double Factor = 1.15;

    /// <summary>
    /// Gets who wins the blessing. The damage is added up per guild; who has no guild counts with the party,
    /// and who has neither counts alone.
    /// </summary>
    /// <param name="fighters">The fighters with their guild, party and damage; not empty.</param>
    /// <returns>One fighter of the winning side, which says whether it's a guild, a party or a single fighter.</returns>
    public static (string Name, uint? GuildId, object? Party, double Damage) GetWinner(IReadOnlyList<(string Name, uint? GuildId, object? Party, double Damage)> fighters)
        => fighters
            .GroupBy(f => f.GuildId is { } guild ? (object)guild : f.Party ?? f.Name)
            .MaxBy(side => side.Sum(f => f.Damage))!
            .First();
}
