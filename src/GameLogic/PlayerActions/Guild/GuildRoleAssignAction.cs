// <copyright file="GuildRoleAssignAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Guild;

using MUnique.OpenMU.Interfaces;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Action in which the guild master gives a role (assistant or officer) to a member, or takes it away. Only for the "MU normal" game.
/// </summary>
public class GuildRoleAssignAction
{
    /// <summary>
    /// Gives the role to the member.
    /// </summary>
    /// <param name="player">The guild master.</param>
    /// <param name="memberName">The name of the member, who has to be online.</param>
    /// <param name="newRole">The new role.</param>
    public async ValueTask AssignRoleAsync(Player player, string memberName, GuildPosition newRole)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld
            || player.GuildStatus is not { } status
            || (player.GameContext as IGameServerContext)?.GuildServer is not { } guildServer
            || MuNormalGuildRoles.GetRules(player) is not { } rules)
        {
            return;
        }

        if (status.Position != GuildPosition.GuildMaster)
        {
            player.Logger.LogWarning("Suspicious role assignment of {0}, who is not a guild master.", player.Name);
            return;
        }

        var target = player.GameContext.GetPlayerByCharacterName(memberName);
        if (target?.GuildStatus is not { } targetStatus
            || targetStatus.GuildId != status.GuildId
            || target.SelectedCharacter is null)
        {
            await player.ShowBlueMessageAsync("El miembro debe estar conectado y en tu gremio.").ConfigureAwait(false);
            return;
        }

        var members = await guildServer.GetGuildListAsync(status.GuildId).ConfigureAwait(false);
        if (!MuNormalGuildRoles.CanAssign(newRole, targetStatus.Position, members.Select(m => m.PlayerPosition), rules))
        {
            var message = newRole switch
            {
                GuildPosition.AssistantMaster => $"El gremio ya tiene {rules.GuildAssistants} subl\u00edder.",
                GuildPosition.BattleMaster => $"El gremio ya tiene {rules.GuildOfficers} oficiales.",
                _ => "Ese cargo no se puede dar.",
            };

            await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
            return;
        }

        await guildServer.ChangeGuildMemberPositionAsync(status.GuildId, target.SelectedCharacter.Id, newRole).ConfigureAwait(false);
    }
}
