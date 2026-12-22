// <copyright file="MuNormalTimedItems.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Prize items which only last for a while, like the pet of the Ice Queen. The moment of their end is kept in
/// <see cref="Item.PetExperience"/> as unix time, which the pets of these prizes don't use otherwise.
/// </summary>
public static class MuNormalTimedItems
{
    private const int LowestTimestamp = 1_500_000_000;

    /// <summary>
    /// Determines whether an item only lasts for a while.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it does.</returns>
    public static bool IsTimed(Item item)
        => item.PetExperience > LowestTimestamp && item.Definition is { Group: 13 };

    /// <summary>
    /// Sets the end of an item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="utcEnd">The end.</param>
    public static void SetEnd(Item item, DateTime utcEnd)
        => item.PetExperience = (int)new DateTimeOffset(utcEnd, TimeSpan.Zero).ToUnixTimeSeconds();

    /// <summary>
    /// Determines whether the time of an item is over.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="utcNow">The current time.</param>
    /// <returns><c>true</c>, if it is over.</returns>
    public static bool IsExpired(Item item, DateTime utcNow)
        => IsTimed(item) && new DateTimeOffset(utcNow, TimeSpan.Zero).ToUnixTimeSeconds() >= item.PetExperience;

    /// <summary>
    /// Takes the expired items of a player away.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public static async ValueTask RemoveExpiredAsync(Player player)
    {
        if (player.Inventory is not { } inventory)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var item in inventory.Items.Where(i => IsExpired(i, now)).ToList())
        {
            await player.DestroyInventoryItemAsync(item).ConfigureAwait(false);
            await player.ShowBlueMessageAsync("Se acab\u00f3 el tiempo de una mascota de premio.").ConfigureAwait(false);
        }
    }
}
