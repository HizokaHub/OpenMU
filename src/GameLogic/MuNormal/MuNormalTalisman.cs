// <copyright file="MuNormalTalisman.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// The talisman of luck of the "MU normal" game, the own prize of Zaikan. It gives 15 more points of success to
/// one combination of the Chaos Machine, up to 95 %, and is used up.
/// </summary>
public static class MuNormalTalisman
{
    /// <summary>
    /// The item group.
    /// </summary>
    public const byte Group = 14;

    /// <summary>
    /// The item number, the "Talisman of Luck" which the client knows.
    /// </summary>
    public const short Number = 53;

    /// <summary>
    /// The added points of success. It's also the durability of the item, which the client shows as the percentage.
    /// </summary>
    public const byte Points = 15;

    /// <summary>
    /// The highest success rate which can be reached with it.
    /// </summary>
    public const byte MaximumRate = 95;

    /// <summary>
    /// Determines whether the item is a talisman.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if so.</returns>
    public static bool IsTalisman(Item item) => item.Definition is { Group: Group, Number: Number } && item.Level == 0;
}
