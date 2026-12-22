// <copyright file="MuNormalHunting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The daily limit of hunting of the "MU normal" game: the first hours of a day give the full loot, after them
/// jewels and items drop much less. Experience and zen don't change; events and bosses don't count.
/// </summary>
public static class MuNormalHunting
{
    private const string FileName = "hunt-today.json";

    private static readonly TimeSpan SaveInterval = TimeSpan.FromMinutes(1);

    private static readonly ConditionalWeakTable<IGameContext, HuntState> States = new();

    private static readonly ConcurrentDictionary<string, Lazy<HuntState>> SharedStates = new(StringComparer.OrdinalIgnoreCase);

    private static readonly TimeZoneInfo Zone = GetZone();

    /// <summary>
    /// Gets the local time of Chile, at whose midnight the day starts again.
    /// </summary>
    public static DateTime LocalNow => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    /// <summary>
    /// Gets the rules, if the daily limit applies to this player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The rules, or <c>null</c>.</returns>
    public static MuNormalConfiguration? GetRules(Player player)
        => !player.IsMobaClone
           && player.Account is not null
           && player.GameContext.GetMuNormalRules() is { FullLootHoursPerDay: > 0 } rules
            ? rules
            : null;

    /// <summary>
    /// Determines whether killing this monster is hunting: a normal monster which respawns by itself,
    /// not one of an event or an invasion, and not a boss.
    /// </summary>
    /// <param name="player">The killer.</param>
    /// <param name="monster">The definition of the monster.</param>
    /// <param name="spawnArea">The spawn area of the monster.</param>
    /// <returns><c>true</c>, if it counts.</returns>
    public static bool IsHunting(Player player, MonsterDefinition monster, MonsterSpawnArea spawnArea)
        => player.CurrentMiniGame is null
           && spawnArea.SpawnTrigger is SpawnTrigger.Automatic or SpawnTrigger.Wandering
           && !MuNormalBosses.IsBoss(monster);

    /// <summary>
    /// Records a killed monster of the player and warns him, when the full loot of the day is about to end.
    /// </summary>
    /// <param name="player">The killer.</param>
    /// <param name="rules">The rules.</param>
    public static async ValueTask RecordKillAsync(Player player, MuNormalConfiguration rules)
    {
        var state = GetState(player.GameContext, rules);
        var (before, after) = state.Tracker.Record(GetAccount(player), GetIpAddress(player), LocalNow);
        if (after == before)
        {
            return;
        }

        Save(state, rules);
        var limit = rules.FullLootHoursPerDay * 60;
        if (before < limit && after >= limit)
        {
            await player.ShowBlueMessageAsync($"Usaste tus {rules.FullLootHoursPerDay} horas de bot\u00edn completo de hoy. Desde ahora caen menos joyas y objetos (EXP y zen igual).").ConfigureAwait(false);
        }
        else if (before < limit - 60 && after >= limit - 60)
        {
            await player.ShowBlueMessageAsync("Te queda 1 hora de bot\u00edn completo por hoy.").ConfigureAwait(false);
        }
        else
        {
            // no warning
        }
    }

    /// <summary>
    /// Gets the minutes of full loot which the player has used today.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The used minutes.</returns>
    public static int GetUsedMinutes(Player player, MuNormalConfiguration rules)
        => GetState(player.GameContext, rules).Tracker.GetUsedMinutes(GetAccount(player), GetIpAddress(player), LocalNow);

    /// <summary>
    /// Determines whether a dropped item of the hunting of this player is lost, because the full loot of the day is used up.
    /// </summary>
    /// <param name="player">The killer.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="roll">A random number from 0 to 1.</param>
    /// <returns><c>true</c>, if the item doesn't drop.</returns>
    public static bool IsDropLost(Player player, MuNormalConfiguration rules, double roll)
        => roll >= rules.LootChanceAfterLimit && GetUsedMinutes(player, rules) >= rules.FullLootHoursPerDay * 60;

    private static string GetAccount(Player player) => player.Account?.LoginName ?? player.Name;

    private static string GetIpAddress(Player player) => (player as IHasIpAddress)?.IpAddress ?? string.Empty;

    private static TimeZoneInfo GetZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.CreateCustomTimeZone("Chile", TimeSpan.FromHours(-3), "Chile", "Chile");
        }
    }

    // Game servers which keep the day in the same folder share it: otherwise changing the server would start the
    // hours again, and each save would overwrite the others.
    private static HuntState GetState(IGameContext gameContext, MuNormalConfiguration rules)
        => States.GetValue(gameContext, _ => string.IsNullOrWhiteSpace(rules.JournalDirectory)
            ? Load(rules)
            : SharedStates.GetOrAdd(Path.GetFullPath(rules.JournalDirectory), path => new(() => Load(rules))).Value);

    private static HuntState Load(MuNormalConfiguration rules)
    {
        var state = new HuntState();
        if (string.IsNullOrWhiteSpace(rules.JournalDirectory))
        {
            return state;
        }

        try
        {
            var path = Path.Combine(rules.JournalDirectory, FileName);
            if (File.Exists(path) && JsonSerializer.Deserialize<SavedDay>(File.ReadAllText(path)) is { } saved)
            {
                state.Tracker.Restore(saved.Day, saved.Blocks);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // The day starts empty then.
        }

        return state;
    }

    private static void Save(HuntState state, MuNormalConfiguration rules)
    {
        if (string.IsNullOrWhiteSpace(rules.JournalDirectory))
        {
            return;
        }

        lock (state)
        {
            if (DateTime.UtcNow - state.LastSave < SaveInterval)
            {
                return;
            }

            state.LastSave = DateTime.UtcNow;
            try
            {
                var (day, blocks) = state.Tracker.GetSnapshot();
                Directory.CreateDirectory(rules.JournalDirectory);
                File.WriteAllText(Path.Combine(rules.JournalDirectory, FileName), JsonSerializer.Serialize(new SavedDay(day, blocks.ToList())));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The counter must never disturb the game.
            }
        }
    }

    private sealed record SavedDay(DateOnly Day, List<MuNormalHuntTracker.HuntBlock> Blocks);

    private sealed class HuntState
    {
        public MuNormalHuntTracker Tracker { get; } = new();

        public DateTime LastSave { get; set; }
    }
}
