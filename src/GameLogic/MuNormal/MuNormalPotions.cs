// <copyright file="MuNormalPotions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The only two potions of the "MU normal" game: the large complex potion (life and shield) and the large mana potion.
/// </summary>
public static class MuNormalPotions
{
    /// <summary>
    /// The group of the potions.
    /// </summary>
    public const byte Group = 14;

    /// <summary>
    /// The number of the large mana potion.
    /// </summary>
    public const short LargeMana = 6;

    /// <summary>
    /// The number of the large complex potion.
    /// </summary>
    public const short LargeComplex = 40;

    /// <summary>
    /// Determines whether the item definition is one of the two potions.
    /// </summary>
    /// <param name="definition">The definition.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsPotion(ItemDefinition? definition)
        => definition is { Group: Group, Number: LargeMana or LargeComplex };

    /// <summary>
    /// Gets the price of a stack of potions at a merchant.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="item">The item.</param>
    /// <returns>The price; <c>null</c>, if the item is not one of the two potions.</returns>
    public static long? GetPrice(MuNormalConfiguration? rules, Item item)
        => rules is not null && IsPotion(item.Definition)
            ? (long)rules.PotionPrice * Math.Max(1, (int)item.Durability)
            : null;
}
