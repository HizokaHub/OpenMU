// <copyright file="MuNormalPkRankingChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/rankpk</c> of the "MU normal" game: the best killers of the rooms of the bosses where the players fight.
/// </summary>
[Guid("2F6B93D8-1A47-4C5E-8D20-B7E4C91A3F65")]
[PlugIn]
[Display(Name = "Chat command /rankpk", Description = "Shows the ranking of kills of players in the rooms of the bosses.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalPkRankingChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/rankpk";
    private const int Places = 10;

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

        var vault = MuNormalBossVault.Of(player.GameContext);
        var isEmpty = true;
        foreach (var boss in new[] { MuNormalRedDragonRoom.Order, MuNormalErohimRoom.Order, MuNormalKundunRoom.Order })
        {
            var ranking = vault.GetPkRanking(boss, Places);
            if (ranking.Count == 0)
            {
                continue;
            }

            isEmpty = false;
            await player.ShowBlueMessageAsync($"Ranking PK de {MuNormalBossSchedule.Names[boss - 1]} (muertes de jugadores en su sala):").ConfigureAwait(false);
            for (var i = 0; i < ranking.Count; i++)
            {
                await player.ShowBlueMessageAsync($"{i + 1}. {ranking[i].Character}: {ranking[i].Kills}").ConfigureAwait(false);
            }
        }

        if (isEmpty)
        {
            await player.ShowBlueMessageAsync("Ranking PK de los jefes: todav\u00eda no hay muertes.").ConfigureAwait(false);
        }
    }
}
