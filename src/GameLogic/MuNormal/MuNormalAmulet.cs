// <copyright file="MuNormalAmulet.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;

/// <summary>
/// The protective amulet of the "MU normal" game, the own prize of Selupan. It's the talisman item with its own
/// level. In an upgrade of +10 to +15 it keeps the item as it is when the upgrade fails, and it is used up.
/// </summary>
public static class MuNormalAmulet
{
    /// <summary>
    /// The item level which marks the amulet; the talisman of luck has 0.
    /// </summary>
    public const byte Level = 1;

    /// <summary>
    /// Determines whether the item is the protective amulet.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if so.</returns>
    public static bool IsAmulet(Item item)
        => item.Definition is { Group: MuNormalTalisman.Group, Number: MuNormalTalisman.Number } && item.Level == Level;

    /// <summary>
    /// Determines whether the requirement is the item which an upgrade from +9 or higher raises.
    /// </summary>
    /// <param name="requirement">The requirement.</param>
    /// <returns><c>true</c>, if the amulet can protect it.</returns>
    public static bool CanProtect(ItemCraftingRequiredItem requirement)
        => requirement.MinimumItemLevel >= 9
           && requirement.SuccessResult == MixResult.StaysAsIs
           && requirement.FailResult != MixResult.StaysAsIs;
}
