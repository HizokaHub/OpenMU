// <copyright file="IShowDragonSlayersPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation shows who has the title of the dragon slayer.
/// </summary>
public interface IShowDragonSlayersPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the red aura and the title over the given players.
    /// </summary>
    /// <param name="playerIds">The ids in the world of the players with the title.</param>
    /// <returns>A task.</returns>
    ValueTask ShowDragonSlayersAsync(IReadOnlyList<ushort> playerIds);
}
