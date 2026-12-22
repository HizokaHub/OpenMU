// <copyright file="MuNormalSuggestionChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/sugerencia</c> of the "MU normal" game.
/// </summary>
[Guid("1F9A4D27-B835-4C0E-A762-5D18E3F9046B")]
[PlugIn]
[Display(Name = "Chat command /sugerencia", Description = "Sends a suggestion to the administrator.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalSuggestionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/sugerencia";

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
            await player.ShowBlueMessageAsync("Usa: /sugerencia tu idea").ConfigureAwait(false);
            return;
        }

        MuNormalJournal.Write(player.GameContext, "suggestion", new { from = player.Name, text });
        await player.ShowBlueMessageAsync("Sugerencia recibida. Gracias.").ConfigureAwait(false);
    }
}
