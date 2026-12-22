// <copyright file="MuNormalBlockChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/bloquear</c> of the "MU normal" game.
/// </summary>
[Guid("84C2F5A0-19DE-47B3-8B6C-2E70A1D4953F")]
[PlugIn]
[Display(Name = "Chat command /bloquear", Description = "Blocks or unblocks the private messages of a player.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalBlockChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/bloquear";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.GameContext.GetMuNormalRules() is null)
        {
            return;
        }

        var text = command.Length > CommandKey.Length ? command[CommandKey.Length..].Trim() : string.Empty;
        if (text.Length == 0 || text.Contains(' '))
        {
            await player.ShowBlueMessageAsync("Usa: /bloquear nombre").ConfigureAwait(false);
            return;
        }

        var isBlocked = MuNormalChatGuard.ToggleBlock(player, text);
        await player.ShowBlueMessageAsync(isBlocked ? $"Ya no recibirás mensajes de {text}." : $"Vuelves a recibir mensajes de {text}.").ConfigureAwait(false);
    }
}
