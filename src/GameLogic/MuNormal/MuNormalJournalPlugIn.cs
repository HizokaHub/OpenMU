// <copyright file="MuNormalJournalPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Records deaths of players and the number of killed monsters for the review of the "MU normal" game.
/// The kills are counted per character and map and written every few minutes.
/// Without <see cref="MuNormalFeaturePlugIn"/>, it does nothing.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: record", Description = "Records deaths and killed monsters for the review with real players.")]
[Guid("D02A6E58-93C7-4F1B-AD35-58B1C6E4920A")]
public class MuNormalJournalPlugIn : IAttackableGotKilledPlugIn, IPeriodicTaskPlugIn
{
    private static readonly TimeSpan FlushInterval = TimeSpan.FromMinutes(10);

    private static readonly ConditionalWeakTable<IGameContext, KillCounter> Counters = new();

    /// <inheritdoc />
    public ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        var killerPlayer = killer as Player ?? (killer as Monster)?.SummonedBy;
        if (killed is Monster && killerPlayer is { IsMobaClone: false, CurrentMap: { } map } && killerPlayer.GameContext.GetMuNormalRules() is not null)
        {
            var key = new KillKey(killerPlayer.Name, map.Definition.Number, (int)(killerPlayer.Attributes?[Stats.Resets] ?? 0));
            Counters.GetValue(killerPlayer.GameContext, _ => new()).Kills.AddOrUpdate(key, 1, (_, count) => count + 1);
        }
        else if (killed is Player { IsMobaClone: false } victim && victim.GameContext.GetMuNormalRules() is not null)
        {
            MuNormalJournal.Write(victim.GameContext, "death", new
            {
                character = victim.Name,
                map = victim.CurrentMap?.Definition.Number,
                level = (int)(victim.Attributes?[Stats.Level] ?? 0),
                resets = (int)(victim.Attributes?[Stats.Resets] ?? 0),
                killedByPlayer = killerPlayer?.Name,
                killedByMonster = killerPlayer is null ? (killer as Monster)?.Definition.Number : null,
            });
        }
        else
        {
            // nothing to record
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        if (!Counters.TryGetValue(gameContext, out var counter) || DateTime.UtcNow - counter.LastFlush < FlushInterval)
        {
            return ValueTask.CompletedTask;
        }

        counter.LastFlush = DateTime.UtcNow;
        foreach (var key in counter.Kills.Keys)
        {
            if (counter.Kills.TryRemove(key, out var count))
            {
                MuNormalJournal.Write(gameContext, "kills", new { character = key.Character, map = key.Map, resets = key.Resets, count, minutes = FlushInterval.TotalMinutes });
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        // There is nothing to start.
    }

    private readonly record struct KillKey(string Character, short Map, int Resets);

    private sealed class KillCounter
    {
        public ConcurrentDictionary<KillKey, int> Kills { get; } = new();

        public DateTime LastFlush { get; set; } = DateTime.UtcNow;
    }
}
