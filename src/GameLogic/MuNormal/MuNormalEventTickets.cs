// <copyright file="MuNormalEventTickets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The tickets of the events which are given as prizes: they are good for the event of any level,
/// so the level of the character only counts when the ticket is used.
/// </summary>
public static class MuNormalEventTickets
{
    // Kept in the pet experience, which tickets don't use otherwise.
    private const int PrizeMark = 1;

    /// <summary>
    /// Determines whether an item is the ticket of an event.
    /// </summary>
    /// <param name="events">The events.</param>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsTicket(IEnumerable<MiniGameDefinition> events, ItemDefinition item)
        => events.Any(e => item.Equals(e.TicketItem));

    /// <summary>
    /// Marks a ticket as a prize.
    /// </summary>
    /// <param name="ticket">The ticket.</param>
    public static void MarkAsPrize(Item ticket) => ticket.PetExperience = PrizeMark;

    /// <summary>
    /// Determines whether a ticket is good for an event: it has the level of the event, or it's a prize.
    /// </summary>
    /// <param name="ticket">The ticket.</param>
    /// <param name="requiredLevel">The ticket level of the event.</param>
    /// <returns><c>true</c>, if it is good.</returns>
    public static bool FitsEvent(Item ticket, int requiredLevel)
        => ticket.PetExperience == PrizeMark || ticket.Level == requiredLevel;
}
