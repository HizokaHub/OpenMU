// <copyright file="MuNormalVaultChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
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
        var ticketsWait = false;
        var events = player.GameContext.Configuration.MiniGameDefinitions;
        foreach (var prize in vault.GetPrizes(account))
        {
            var definition = player.GameContext.Configuration.Items.FirstOrDefault(i => i.Group == prize.Group && i.Number == prize.Number);
            if (definition is null)
            {
                continue;
            }

            // A free entry is for the event of the level which the character has when it takes it.
            var ticketLevel = 0;
            if (MuNormalEventTickets.IsTicket(events, definition))
            {
                if (player.SelectedCharacter is not { } character
                    || player.Attributes is not { } attributes
                    || MuNormalEventTickets.GetTicketLevel(events, definition, (int)attributes[Stats.Level], character.IsSpecialCharacter(), character.CharacterClass?.IsMasterClass is true) is not { } fitting)
                {
                    ticketsWait = true;
                    continue;
                }

                ticketLevel = fitting;
            }

            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Level = (byte)ticketLevel;
            item.Durability = Math.Max(1, (int)definition.Durability);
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
        var message = $"Ba\u00fal: sacaste {taken}, quedan {left}."
            + (buff > 0 ? $" EXP +50 % por {(buff + 59) / 60} min." : string.Empty)
            + (damageBuff > 0 ? $" Da\u00f1o +10 % por {(damageBuff + 59) / 60} min." : string.Empty)
            + (ticketsWait ? " Las entradas se sacan cuando tu nivel entre en el evento." : string.Empty);
        await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
    }
}
