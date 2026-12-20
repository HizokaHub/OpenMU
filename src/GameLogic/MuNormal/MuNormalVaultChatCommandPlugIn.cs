// <copyright file="MuNormalVaultChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/baul</c>: takes the waiting boss prizes into the inventory, until the client has its window.
/// </summary>
[Guid("C9D35A17-6E84-4B20-95F1-2A7C40E8B39D")]
[PlugIn]
[Display(Name = "Chat command /baul", Description = "Takes the waiting boss prizes into the inventory.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalVaultChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/baul";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (player.IsMobaClone || player.GameContext.GetMuNormalRules() is null || player.Inventory is not { } inventory)
        {
            return;
        }

        // A cancelled trade puts the inventory back as it was before, so a prize taken during it would be lost.
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            await player.ShowBlueMessageAsync("Cierra el intercambio o la tienda y escribe /baul.").ConfigureAwait(false);
            return;
        }

        var account = player.Account?.LoginName ?? player.Name;
        var vault = MuNormalBossVault.Of(player.GameContext);
        var taken = 0;
        var events = player.GameContext.Configuration.MiniGameDefinitions;
        foreach (var prize in vault.GetPrizes(account))
        {
            var definition = player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == prize.Group && i.Number == prize.Number);
            if (definition is null)
            {
                continue;
            }

            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Durability = Math.Max(1, (int)definition.Durability);
            item.Level = prize.Level;
            if (MuNormalEventTickets.IsTicket(events, definition))
            {
                item.Level = 1;
                MuNormalEventTickets.MarkAsPrize(item);
            }

            if (prize.LastsHours > 0)
            {
                MuNormalTimedItems.SetEnd(item, DateTime.UtcNow.AddHours(prize.LastsHours));
            }

            if (inventory.CheckInvSpace(item) is not { } slot || !await inventory.AddItemAsync(slot, item).ConfigureAwait(false))
            {
                await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                break;
            }

            vault.Remove(account, prize);
            await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
            taken++;
        }

        var left = vault.GetPrizes(account).Count;
        var buff = vault.GetExperienceBuffSeconds(player.Name);
        var damageBuff = vault.GetDamageBuffSeconds(player.Name);
        var defenseBuff = vault.GetDefenseBuffSeconds(player.Name);
        var message = $"Ba\u00fal: sacaste {taken}, quedan {left}."
            + (buff > 0 ? $" EXP +50 % por {(buff + 59) / 60} min." : string.Empty)
            + (damageBuff > 0 ? $" Da\u00f1o +10 % por {(damageBuff + 59) / 60} min." : string.Empty)
            + (defenseBuff > 0 ? $" Da\u00f1o recibido -10 % por {(defenseBuff + 59) / 60} min." : string.Empty);
        await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
    }
}
