// <copyright file="MuNormalBossNowChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/jefeahora</c>: the game master calls the Ice Queen at once, to test her room.
/// </summary>
[Guid("5B02E7A9-41C6-4D8F-A3E0-7F95B12D08C4")]
[PlugIn]
[Display(Name = "Chat command /jefeahora", Description = "Game master: opens the boss room in 30 seconds.")]
[ChatCommandHelp(CommandKey, CharacterStatus.GameMaster)]
public class MuNormalBossNowChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/jefeahora";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.SelectedCharacter?.CharacterStatus >= CharacterStatus.GameMaster && player.GameContext.GetMuNormalRules() is not null)
        {
            await MuNormalBossPlugIn.OpenNowAsync(player.GameContext).ConfigureAwait(false);
        }
    }
}
