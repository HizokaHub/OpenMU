// <copyright file="GuildRoleAssignHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Guild;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Guild;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Handler for the guild role assignment packets ("MU normal": assistant and officers).
/// </summary>
[PlugIn]
[Display(Name = "Guild role assign handler", Description = "Handles the packets of the guild master who gives the role of assistant or officer to a member. Only works with the guild roles of the MU normal rules.")]
[Guid("6D2A8F14-7B3C-4E59-A1D0-3F85C97E2B46")]
internal class GuildRoleAssignHandlerPlugIn : IPacketHandlerPlugIn
{
    private readonly GuildRoleAssignAction _assignAction = new();

    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => GuildRoleAssignRequest.Code;

    /// <inheritdoc/>
    public async ValueTask HandlePacketAsync(Player guildMaster, Memory<byte> packet)
    {
        GuildRoleAssignRequest request = packet;
        var role = request.Role switch
        {
            MUnique.OpenMU.Network.Packets.ServerToClient.GuildMemberRole.NormalMember => GuildPosition.NormalMember,
            MUnique.OpenMU.Network.Packets.ServerToClient.GuildMemberRole.BattleMaster => GuildPosition.BattleMaster,
            MUnique.OpenMU.Network.Packets.ServerToClient.GuildMemberRole.AssistantMaster => GuildPosition.AssistantMaster,
            _ => GuildPosition.Undefined,
        };

        if (role != GuildPosition.Undefined)
        {
            await this._assignAction.AssignRoleAsync(guildMaster, request.PlayerName, role).ConfigureAwait(false);
        }
    }
}
