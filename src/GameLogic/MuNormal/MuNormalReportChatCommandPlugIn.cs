// <copyright file="MuNormalReportChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/reportar</c> of the "MU normal" game.
/// </summary>
[Guid("7B3E0C91-52D8-4A6F-9E14-C0A7D85B2F31")]
[PlugIn]
[Display(Name = "Chat command /reportar", Description = "Reports another player to the administrator.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalReportChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/reportar";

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
        if (text.Length == 0)
        {
            await player.ShowBlueMessageAsync("Usa: /reportar nombre motivo").ConfigureAwait(false);
            return;
        }

        MuNormalJournal.Write(player.GameContext, "report", new { from = player.Name, text });
        await player.ShowBlueMessageAsync("Reporte recibido. Gracias.").ConfigureAwait(false);
    }
}
