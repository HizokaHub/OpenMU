// <copyright file="IShowMuNormalRulesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation tells the client the rules of the "MU normal" game.
/// </summary>
public interface IShowMuNormalRulesPlugIn : IViewPlugIn
{
    /// <summary>
    /// Tells the client that skills don't ask for energy.
    /// </summary>
    /// <returns>A task.</returns>
    ValueTask ShowMuNormalRulesAsync();
}
