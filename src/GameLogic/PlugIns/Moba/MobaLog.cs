// <copyright file="MobaLog.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>How much of the detailed MOBA trace is written.</summary>
public enum MobaLogMode
{
    /// <summary>Detailed in small matches, summary in large ones.</summary>
    Auto,

    /// <summary>Everything, whatever the size of the match.</summary>
    Full,

    /// <summary>Without the detailed lines.</summary>
    Summary,
}

/// <summary>
/// Decides whether the lines that make up most of the log are written: bot decisions (<c>[MOBA-AI]</c>), every hit
/// (<c>[MOBA-DMG]</c>, <c>[MOBA-DMG+]</c>), heals (<c>[MOBA-HEAL]</c>) and bursts (<c>[MOBA-BURST]</c>). The log is written
/// from the game threads, and in a 50v50 they queued on the log file (2026-12-06). Score, income, kills, warnings and
/// errors are always written. Duels (measurements and practices) are always detailed.
/// </summary>
public static class MobaLog
{
    /// <summary>In <see cref="MobaLogMode.Auto"/>, a match with more champions than this is written as a summary (6v6 is still detailed).</summary>
    public const int LargeMatchChampions = 12;

    private static readonly ConditionalWeakTable<GameMap, StrongBox<bool>> Announced = new();

    /// <summary>Gets or sets the mode (<c>/mobalog</c>). It goes back to automatic when the server restarts.</summary>
    public static MobaLogMode Mode { get; set; } = MobaLogMode.Auto;

    /// <summary>Gets the logger for a detailed line: the one of the champion, or one that writes nothing.</summary>
    /// <param name="champion">The champion the line is about.</param>
    /// <param name="other">The other champion involved, if any.</param>
    /// <returns>The logger.</returns>
    public static ILogger Detail(Player champion, Player? other = null)
        => IsDetailed(champion, other) ? champion.Logger : NullLogger.Instance;

    /// <summary>Whether the detailed lines about this champion are written.</summary>
    /// <param name="champion">The champion the line is about.</param>
    /// <param name="other">The other champion involved, if any.</param>
    /// <returns><c>true</c> to write them.</returns>
    public static bool IsDetailed(Player champion, Player? other = null)
    {
        if (champion is MobaBotPlayer { DuelMode: true } || other is MobaBotPlayer { DuelMode: true })
        {
            return true;
        }

        if (champion.CurrentMap is not { } map)
        {
            return Mode != MobaLogMode.Summary;
        }

        var mode = Mode;
        var champions = mode == MobaLogMode.Auto ? MobaMapSnapshot.MatchChampions(map) : 0;
        var detailed = IsDetailed(mode, champions, false);
        if (mode == MobaLogMode.Auto)
        {
            // One line when the map changes between detailed and summary, so whoever reads the log knows why lines are missing.
            var summary = Announced.GetValue(map, _ => new StrongBox<bool>(false));
            if (summary.Value == detailed)
            {
                summary.Value = !detailed;
                champion.Logger.LogInformation("[MOBA-LOG] {Champions} champions in the match: {Mode} log (/mobalog to force it).", champions, detailed ? "detailed" : "summary");
            }
        }

        return detailed;
    }

    /// <summary>The rule on its own.</summary>
    /// <param name="mode">The mode.</param>
    /// <param name="matchChampions">The champions playing the match.</param>
    /// <param name="duel">Whether a duelist is involved.</param>
    /// <returns><c>true</c> to write the detailed lines.</returns>
    internal static bool IsDetailed(MobaLogMode mode, int matchChampions, bool duel)
        => duel || mode switch
        {
            MobaLogMode.Full => true,
            MobaLogMode.Summary => false,
            _ => matchChampions <= LargeMatchChampions,
        };
}
