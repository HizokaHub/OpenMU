// <copyright file="MuNormalEventTickets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// The tickets of the events which are given as prizes. There are no tickets without a level yet, so the prize gets
/// the level of the event which fits the character when it takes it out of the vault.
/// </summary>
public static class MuNormalEventTickets
{
    /// <summary>
    /// Determines whether an item is the ticket of an event.
    /// </summary>
    /// <param name="events">The events.</param>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsTicket(IEnumerable<MiniGameDefinition> events, ItemDefinition item)
        => events.Any(e => item.Equals(e.TicketItem));

    /// <summary>
    /// Gets the level which a ticket needs for a character. A master character gets the ticket of the master event.
    /// </summary>
    /// <param name="events">The events.</param>
    /// <param name="item">The ticket.</param>
    /// <param name="level">The level of the character.</param>
    /// <param name="isSpecialCharacter">Whether the character has the level ranges of the special classes.</param>
    /// <param name="isMaster">Whether the character has a master class.</param>
    /// <returns>The level of the ticket, or <c>null</c> if the character fits into no event.</returns>
    public static int? GetTicketLevel(IEnumerable<MiniGameDefinition> events, ItemDefinition item, int level, bool isSpecialCharacter, bool isMaster)
        => events
            .Where(e => item.Equals(e.TicketItem)
                && (!e.RequiresMasterClass || isMaster)
                && level >= (isSpecialCharacter ? e.MinimumSpecialCharacterLevel : e.MinimumCharacterLevel)
                && level <= (isSpecialCharacter ? e.MaximumSpecialCharacterLevel : e.MaximumCharacterLevel))
            .OrderByDescending(e => e.RequiresMasterClass)
            .Select(e => (int?)e.TicketItemLevel)
            .FirstOrDefault();
}
