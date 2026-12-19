// <copyright file="MuNormalBossChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/jefe</c>: registers for the boss room of the hour, until the client has its banner.
/// </summary>
[Guid("A64F1C08-92DB-4E37-8B5A-D0137E49C6B2")]
[PlugIn]
[Display(Name = "Chat command /jefe", Description = "Registers for the boss room, or enters the running one.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalBossChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/jefe";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public ValueTask HandleCommandAsync(Player player, string command) => MuNormalBossPlugIn.JoinAsync(player);
}
