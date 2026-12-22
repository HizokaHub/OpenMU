// <copyright file="IShowBossBuffPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation shows the icons of the boss buffs.
/// </summary>
public interface IShowBossBuffPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the defense buff of the Hydra and the blessing of Erohim with their remaining time.
    /// </summary>
    /// <param name="defenseSeconds">The remaining seconds; 0 removes the icon.</param>
    /// <param name="blessingSeconds">The remaining seconds; 0 removes the icon.</param>
    /// <returns>A task.</returns>
    ValueTask ShowBossBuffAsync(int defenseSeconds, int blessingSeconds);
}
