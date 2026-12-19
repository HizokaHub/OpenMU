// <copyright file="LogoutAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions;

using MUnique.OpenMU.GameLogic.Views.Login;

/// <summary>
/// Action to log the player out of the game.
/// </summary>
public class LogoutAction
{
    /// <summary>
    /// Logs out the specified player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="logoutType">Type of the logout.</param>
    public async ValueTask LogoutAsync(Player player, LogoutType logoutType)
    {
        if (logoutType == LogoutType.BackToCharacterSelection)
        {
            // The queue and the private rooms only notice a disconnection: without this, the player stayed in them while choosing
            // another character, and a match found in the meantime could not be started.
            await PlugIns.Moba.MobaQueueService.LeaveAsync(player).ConfigureAwait(false);
            await PlugIns.Moba.MobaRooms.LeaveAsync(player).ConfigureAwait(false);
        }

        await player.RemoveFromGameAsync().ConfigureAwait(false);

        if (logoutType == LogoutType.CloseGame)
        {
            await player.InvokeViewPlugInAsync<ILogoutPlugIn>(p => p.LogoutAsync(logoutType)).ConfigureAwait(false);
            await player.DisconnectAsync().ConfigureAwait(false);
        }
        else
        {
            if (logoutType == LogoutType.BackToCharacterSelection)
            {
                await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
            }

            await player.InvokeViewPlugInAsync<ILogoutPlugIn>(p => p.LogoutAsync(logoutType)).ConfigureAwait(false);
        }
    }
}