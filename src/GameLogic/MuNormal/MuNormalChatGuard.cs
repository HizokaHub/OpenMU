// <copyright file="MuNormalChatGuard.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

/// <summary>
/// Protects the chat of the "MU normal" game against floods and lets players block each other.
/// </summary>
public static class MuNormalChatGuard
{
    private static readonly ConditionalWeakTable<Player, List<(DateTime Time, string Message)>> History = new();

    private static readonly ConcurrentDictionary<string, HashSet<string>> Blocked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registers a message and checks, if it may be sent.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="message">The message.</param>
    /// <param name="now">The current moment.</param>
    /// <returns><c>false</c>, if the message is part of a flood.</returns>
    public static bool Allow(Player sender, string message, DateTime now)
    {
        if (sender.GameContext.GetMuNormalRules() is not { } rules)
        {
            return true;
        }

        var history = History.GetValue(sender, _ => new());
        lock (history)
        {
            var window = TimeSpan.FromSeconds(30);
            history.RemoveAll(entry => now - entry.Time > window);
            var recent = history.Count(entry => now - entry.Time <= TimeSpan.FromSeconds(10));
            var repeated = history.Count(entry => string.Equals(entry.Message, message, StringComparison.OrdinalIgnoreCase));
            if ((rules.ChatMessagesPerTenSeconds > 0 && recent >= rules.ChatMessagesPerTenSeconds)
                || (rules.ChatRepetitionsPerHalfMinute > 0 && repeated >= rules.ChatRepetitionsPerHalfMinute))
            {
                return false;
            }

            history.Add((now, message));
            return true;
        }
    }

    /// <summary>
    /// Blocks or unblocks the private messages of another player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="otherName">The name of the other character.</param>
    /// <returns><c>true</c>, if the other player is blocked now.</returns>
    public static bool ToggleBlock(Player player, string otherName)
    {
        var blocked = Blocked.GetOrAdd(player.Name, _ => new(StringComparer.OrdinalIgnoreCase));
        lock (blocked)
        {
            if (blocked.Remove(otherName))
            {
                return false;
            }

            blocked.Add(otherName);
            return true;
        }
    }

    /// <summary>
    /// Determines whether the receiver blocked the sender.
    /// </summary>
    /// <param name="receiver">The receiver.</param>
    /// <param name="sender">The sender.</param>
    /// <returns><c>true</c>, if blocked.</returns>
    public static bool HasBlocked(Player receiver, Player sender)
    {
        if (!Blocked.TryGetValue(receiver.Name, out var blocked))
        {
            return false;
        }

        lock (blocked)
        {
            return blocked.Contains(sender.Name);
        }
    }
}
