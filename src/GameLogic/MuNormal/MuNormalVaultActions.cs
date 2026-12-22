// <copyright file="MuNormalVaultActions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// The window of the vault of the boss prizes: showing it and taking prizes into the inventory.
/// </summary>
public static class MuNormalVaultActions
{
    /// <summary>
    /// The index which takes every prize which fits.
    /// </summary>
    public const byte All = 0xFF;

    /// <summary>
    /// Opens the window of the vault and tells the running buffs of the character.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public static async ValueTask ShowAsync(Player player)
    {
        if (!IsAllowed(player))
        {
            return;
        }

        var vault = MuNormalBossVault.Of(player.GameContext);
        await SendAsync(player, vault).ConfigureAwait(false);

        var buff = vault.GetExperienceBuffSeconds(player.Name);
        var damageBuff = vault.GetDamageBuffSeconds(player.Name);
        var defenseBuff = vault.GetDefenseBuffSeconds(player.Name);
        var blessing = vault.GetGuildBlessingSeconds(player.Name);
        var kundun = (int)Math.Ceiling(vault.GetServerBlessing(DateTime.UtcNow).TotalMinutes);
        var message = (kundun > 0 ? $" Bendici\u00f3n de Kundun: EXP y drop +20 % por {kundun} min." : string.Empty)
            + (blessing > 0 ? $" EXP y drop +15 % por {(blessing + 59) / 60} min." : string.Empty)
            + (buff > 0 ? $" EXP +50 % por {(buff + 59) / 60} min." : string.Empty)
            + (damageBuff > 0 ? $" Da\u00f1o +10 % por {(damageBuff + 59) / 60} min." : string.Empty)
            + (defenseBuff > 0 ? $" Da\u00f1o recibido -10 % por {(defenseBuff + 59) / 60} min." : string.Empty);
        if (message.Length > 0)
        {
            await player.ShowBlueMessageAsync(message.TrimStart()).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Takes one prize, or all of them, into the inventory and refreshes the window.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="index">The position of the prize in the shown list, or <see cref="All"/>.</param>
    /// <returns>A task.</returns>
    public static async ValueTask TakeAsync(Player player, byte index)
    {
        if (!IsAllowed(player) || player.Inventory is not { } inventory)
        {
            return;
        }

        // A cancelled trade puts the inventory back as it was before, so a prize taken during it would be lost.
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            await player.ShowBlueMessageAsync("Cierra el intercambio o la tienda para sacar premios.").ConfigureAwait(false);
            return;
        }

        var account = GetAccount(player);
        var vault = MuNormalBossVault.Of(player.GameContext);
        var events = player.GameContext.Configuration.MiniGameDefinitions;
        var taken = 0;
        foreach (var prize in Select(vault.GetPrizes(account), index))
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
                await player.ShowBlueMessageAsync("No hay espacio en el inventario.").ConfigureAwait(false);
                break;
            }

            vault.Remove(account, prize);
            await player.InvokeViewPlugInAsync<IItemAppearPlugIn>(p => p.ItemAppearAsync(item)).ConfigureAwait(false);
            taken++;
        }

        if (taken > 0)
        {
            await player.ShowBlueMessageAsync($"Ba\u00fal: sacaste {taken}, quedan {vault.GetPrizes(account).Count}.").ConfigureAwait(false);
        }

        await SendAsync(player, vault).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the prizes which a click means; an index which is not in the list means none.
    /// </summary>
    /// <param name="prizes">The prizes of the account.</param>
    /// <param name="index">The position, or <see cref="All"/>.</param>
    /// <returns>The prizes to take.</returns>
    public static IReadOnlyList<MuNormalBossVault.Prize> Select(IReadOnlyList<MuNormalBossVault.Prize> prizes, byte index)
        => index == All ? prizes : index < prizes.Count ? [prizes[index]] : [];

    private static bool IsAllowed(Player player) => !player.IsMobaClone && player.GameContext.GetMuNormalRules() is not null;

    private static string GetAccount(Player player) => player.Account?.LoginName ?? player.Name;

    private static ValueTask SendAsync(Player player, MuNormalBossVault vault)
    {
        var prizes = vault.GetPrizes(GetAccount(player));
        return player.InvokeViewPlugInAsync<IShowBossVaultPlugIn>(p => p.ShowBossVaultAsync(prizes));
    }
}
