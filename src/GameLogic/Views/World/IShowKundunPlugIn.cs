// <copyright file="IShowKundunPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation shows which monster is the boss Kundun; his model and number are the ones
/// of the Illusion of Kundun, so the client doesn't know it by itself.
/// </summary>
public interface IShowKundunPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows that a monster is the boss Kundun.
    /// </summary>
    /// <param name="monsterId">The id of the monster in the world.</param>
    /// <returns>A task.</returns>
    ValueTask ShowKundunAsync(ushort monsterId);
}
