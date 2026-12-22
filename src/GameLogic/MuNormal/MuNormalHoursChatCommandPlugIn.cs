// <copyright file="MuNormalHoursChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/horas</c> of the "MU normal" game.
/// </summary>
[Guid("8B41C7E9-25D3-4F8A-B06E-9C13A7F4D852")]
[PlugIn]
[Display(Name = "Chat command /horas", Description = "Shows how much hunting with full loot is left today.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalHoursChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/horas";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (MuNormalHunting.GetRules(player) is not { } rules)
        {
            return;
        }

        var left = (rules.FullLootHoursPerDay * 60) - MuNormalHunting.GetUsedMinutes(player, rules);
        var message = left > 0
            ? $"Bot\u00edn completo de hoy: quedan {left / 60} h {left % 60} min. Vuelve a las 00:00."
            : "Ya usaste el bot\u00edn completo de hoy: caen menos joyas y objetos hasta las 00:00.";
        await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
    }
}
