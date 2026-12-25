// <copyright file="MuNormalClientRulesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tells the client, when a character enters the world, which rules of the "MU normal" game it has to follow.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: rules of the client", Description = "Tells the client that skills don't ask for energy.")]
[Guid("8B2F4C61-7D3E-4A90-B5C8-1E6F9A042D37")]
public class MuNormalClientRulesPlugIn : IPlayerStateChangedPlugIn
{
    /// <inheritdoc />
    public async ValueTask PlayerStateChangedAsync(Player player, State previousState, State currentState)
    {
        if (currentState == PlayerState.EnteredWorld && player.GameContext.GetMuNormalRules() is { UseStatCurve: true })
        {
            await player.InvokeViewPlugInAsync<IShowMuNormalRulesPlugIn>(p => p.ShowMuNormalRulesAsync()).ConfigureAwait(false);
        }
    }
}
