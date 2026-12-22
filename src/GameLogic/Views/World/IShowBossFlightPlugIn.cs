// <copyright file="IShowBossFlightPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation shows that a boss takes off or lands.
/// </summary>
public interface IShowBossFlightPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows that a boss flies or stands on the ground.
    /// </summary>
    /// <param name="monsterId">The id of the boss in the world.</param>
    /// <param name="isFlying">Whether the boss flies.</param>
    /// <returns>A task.</returns>
    ValueTask ShowBossFlightAsync(ushort monsterId, bool isFlying);
}
