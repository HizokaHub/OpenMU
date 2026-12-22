// <copyright file="MuNormalRules.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The calculations of the rules of the "MU normal" game.
/// </summary>
public static class MuNormalRules
{
    /// <summary>
    /// Gets the rules which apply to the game, if the "MU normal" game is switched on.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The rules, or <c>null</c> when the game behaves like the original.</returns>
    public static MuNormalConfiguration? GetMuNormalRules(this IGameContext gameContext)
        => gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>()?.Configuration;

    /// <summary>
    /// Gets the room rank of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The rank.</returns>
    public static int GetRoomRank(this Player player)
        => player.Attributes is { } attributes
            ? RoomRanks.GetRank((int)attributes[Stats.Resets], (int)attributes[Stats.Level])
            : 1;

    /// <summary>
    /// Determines whether the player may gain master experience.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the master experience is unlocked.</returns>
    public static bool IsMasterExperienceUnlocked(this Player player)
    {
        return player.IsMobaClone
               || player.GameContext.GetMuNormalRules() is not { } rules
               || (player.Attributes is { } attributes && attributes[Stats.Resets] >= rules.MinimumResetsForMaster);
    }

    /// <summary>
    /// Determines whether the given moment is on a weekend of the configured time zone.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="utcNow">The moment, in UTC.</param>
    /// <returns><c>true</c>, on saturdays and sundays.</returns>
    public static bool IsWeekend(this MuNormalConfiguration rules, DateTime utcNow)
    {
        var timeZone = TimeZoneInfo.TryFindSystemTimeZoneById(rules.TimeZoneId, out var found) ? found : TimeZoneInfo.Utc;
        var day = TimeZoneInfo.ConvertTimeFromUtc(utcNow, timeZone).DayOfWeek;
        return day is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    /// <summary>
    /// Applies the weekend bonus and the cap to the bonuses of a player.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="serverRate">The experience rate of the server.</param>
    /// <param name="playerRate">The sum of the experience rates of the player, including events.</param>
    /// <param name="utcNow">The current moment, in UTC.</param>
    /// <returns>The total multiplier.</returns>
    public static float GetExperienceMultiplier(this MuNormalConfiguration rules, float serverRate, float playerRate, DateTime utcNow)
    {
        var multiplier = serverRate * playerRate;
        if (rules.WeekendExperienceMultiplier > 0 && rules.IsWeekend(utcNow))
        {
            multiplier *= rules.WeekendExperienceMultiplier;
        }

        return rules.MaximumExperienceMultiplier > 0
            ? Math.Min(multiplier, rules.MaximumExperienceMultiplier)
            : multiplier;
    }

    /// <summary>
    /// Gets the experience factor of the player killer state of a player.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="player">The player.</param>
    /// <returns>The factor.</returns>
    public static float GetPlayerKillerFactor(this MuNormalConfiguration rules, Player player)
        => player.SelectedCharacter?.State >= HeroState.PlayerKiller1stStage ? rules.PlayerKillerExperienceFactor : 1;

    /// <summary>
    /// Gets the level of a normal item which is dropped by a monster.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="random">A random number from 0 (inclusive) to 1 (exclusive).</param>
    /// <returns>The level, or <c>null</c> when the original rule applies.</returns>
    public static byte? GetDroppedItemLevel(this MuNormalConfiguration rules, double random)
    {
        var chances = rules.DroppedItemLevelChances
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(text => double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) ? Math.Max(value, 0) : 0)
            .ToList();
        var total = chances.Sum();
        if (total <= 0)
        {
            return null;
        }

        var remaining = random * total;
        for (byte level = 0; level < chances.Count; level++)
        {
            remaining -= chances[level];
            if (remaining < 0)
            {
                return level;
            }
        }

        return (byte)(chances.Count - 1);
    }

    /// <summary>
    /// Gets the time after which a killed monster respawns.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="spawnArea">The spawn area of the monster.</param>
    /// <param name="defaultDelay">The delay of the monster outside of hunting zones.</param>
    /// <returns>The delay.</returns>
    public static TimeSpan GetRespawnDelay(this MuNormalConfiguration rules, DataModel.Configuration.MonsterSpawnArea spawnArea, TimeSpan defaultDelay)
    {
        const int maximumZoneSize = 7;
        var isZone = rules.ZoneMinimumQuantity > 0
                     && spawnArea.SpawnTrigger == DataModel.Configuration.SpawnTrigger.Automatic
                     && spawnArea.Quantity >= rules.ZoneMinimumQuantity
                     && spawnArea.X2 - spawnArea.X1 < maximumZoneSize
                     && spawnArea.Y2 - spawnArea.Y1 < maximumZoneSize;
        return isZone && rules.ZoneRespawnDelay < defaultDelay ? rules.ZoneRespawnDelay : defaultDelay;
    }

    /// <summary>
    /// Gets the zen of a money drop of a monster.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="monsterLevel">The level of the monster.</param>
    /// <returns>The amount, or <c>null</c> when money follows the experience.</returns>
    public static int? GetMoneyDrop(this MuNormalConfiguration rules, float monsterLevel)
        => rules.MoneyPerMonsterLevel > 0
            ? (int)(monsterLevel * rules.MoneyPerMonsterLevel)
            : null;

    /// <summary>
    /// Gets the factor which limits the experience of the members of a party.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="memberCount">The number of members who receive experience.</param>
    /// <returns>1 for a single player, <see cref="MuNormalConfiguration.FullPartyExperienceFactor"/> for five.</returns>
    public static float GetPartyExperienceFactor(this MuNormalConfiguration rules, int memberCount)
    {
        const int fullParty = 5;
        var share = Math.Clamp(memberCount - 1, 0, fullParty - 1) / (float)(fullParty - 1);
        return 1 + ((rules.FullPartyExperienceFactor - 1) * share);
    }

    /// <summary>
    /// Gets the factor of a party member who is far below the strongest member.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="memberRank">The room rank of the member.</param>
    /// <param name="highestRank">The highest room rank of the party.</param>
    /// <returns>0.5 for members far below the strongest, otherwise 1.</returns>
    public static float GetPartyRankFactor(this MuNormalConfiguration rules, int memberRank, int highestRank)
        => rules.PartyRankGapForHalfExperience > 0 && highestRank - memberRank >= rules.PartyRankGapForHalfExperience
            ? 0.5f
            : 1;
}
