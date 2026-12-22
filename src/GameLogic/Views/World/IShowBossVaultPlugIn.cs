// <copyright file="IShowBossVaultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Interface of a view whose implementation shows the window of the vault of the boss prizes.
/// </summary>
public interface IShowBossVaultPlugIn : IViewPlugIn
{
    /// <summary>
    /// Opens the window, or refreshes it, with the prizes which wait for the account.
    /// </summary>
    /// <param name="prizes">The prizes, in the order of the vault.</param>
    /// <returns>A task.</returns>
    ValueTask ShowBossVaultAsync(IReadOnlyList<MuNormalBossVault.Prize> prizes);
}
