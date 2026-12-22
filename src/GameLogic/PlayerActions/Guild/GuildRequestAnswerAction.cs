// <copyright file="GuildRequestAnswerAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Guild;

using MUnique.OpenMU.GameLogic.Views.Guild;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Action for a guild master player to answer the guild membership request.
/// </summary>
public class GuildRequestAnswerAction
{
    /// <summary>
    /// Answers the request.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="accept">If set to <c>true</c>, the membership has been accepted. Otherwise, not.</param>
    public async ValueTask AnswerRequestAsync(Player player, bool accept)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        var guildServer = (player.GameContext as IGameServerContext)?.GuildServer;
        if (guildServer is null)
        {
            return;
        }

        // Whatever happens below, this request is answered now. Keeping it left the guild master "busy" for everybody until it
        // logged in again (e.g. when the requester had disconnected in the meantime).
        var lastGuildRequester = player.LastGuildRequester;
        player.LastGuildRequester = null;
        if (lastGuildRequester?.SelectedCharacter is null)
        {
            return;
        }

        if (lastGuildRequester.GuildStatus is not null)
        {
            await lastGuildRequester.InvokeViewPlugInAsync<IGuildJoinResponsePlugIn>(p => p.ShowGuildJoinResponseAsync(GuildRequestAnswerResult.AlreadyHaveGuild)).ConfigureAwait(false);
            return;
        }

        if (player.GuildStatus is not { } answererStatus
            || !MuNormal.MuNormalGuildRoles.CanAcceptMembers(answererStatus.Position, MuNormal.MuNormalGuildRoles.GetRules(player) is not null))
        {
            player.Logger.LogWarning("Suspicious request for player with name: {0} (player is not a guild master), could be hack attempt.", player.Name);
            await lastGuildRequester.InvokeViewPlugInAsync<IGuildJoinResponsePlugIn>(p => p.ShowGuildJoinResponseAsync(GuildRequestAnswerResult.NotTheGuildMaster)).ConfigureAwait(false);
            return;
        }

        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld
            || lastGuildRequester.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            await lastGuildRequester.InvokeViewPlugInAsync<IGuildJoinResponsePlugIn>(p => p.ShowGuildJoinResponseAsync(GuildRequestAnswerResult.GuildMasterOrRequesterIsBusy)).ConfigureAwait(false);
            return;
        }

        if (accept
            && player.GameContext.GetMuNormalRules() is { MaximumGuildMembers: > 0 } rules
            && (await guildServer.GetGuildListAsync(player.GuildStatus.GuildId).ConfigureAwait(false)).Count >= rules.MaximumGuildMembers)
        {
            await lastGuildRequester.InvokeViewPlugInAsync<IGuildJoinResponsePlugIn>(p => p.ShowGuildJoinResponseAsync(GuildRequestAnswerResult.GuildFull)).ConfigureAwait(false);
            player.LastGuildRequester = null;
            return;
        }

        if (accept)
        {
            await guildServer.CreateGuildMemberAsync(player.GuildStatus.GuildId, lastGuildRequester.SelectedCharacter.Id, lastGuildRequester.SelectedCharacter.Name, GuildPosition.NormalMember, ((IGameServerContext)player.GameContext).Id).ConfigureAwait(false);
        }

        await lastGuildRequester.InvokeViewPlugInAsync<IGuildJoinResponsePlugIn>(p => p.ShowGuildJoinResponseAsync(accept ? GuildRequestAnswerResult.Accepted : GuildRequestAnswerResult.Refused)).ConfigureAwait(false);
    }
}