// <copyright file="MuNormalConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Configuration of the rules of the "MU normal" game, see <c>docs/mu-normal-plan-programacion.md</c>.
/// </summary>
public class MuNormalConfiguration
{
    /// <summary>
    /// Gets or sets the zen of a money drop per level of the killed monster. Money does not follow
    /// the experience anymore, so that the experience rate of the server doesn't inflate it.
    /// With 0, money is derived from the gained experience, as in the original game.
    /// </summary>
    [Display(Name = "Zen per monster level")]
    public float MoneyPerMonsterLevel { get; set; } = 60;

    /// <summary>
    /// Gets or sets the relative chances of the levels +0, +1, +2 and so on of a normal item
    /// which is dropped by a monster, separated by commas. Empty keeps the original rule.
    /// </summary>
    [Display(Name = "Level chances of dropped items")]
    public string DroppedItemLevelChances { get; set; } = "40,25,18,12,5";

    /// <summary>
    /// Gets or sets the chance of an excellent item to have luck. With 0, excellent items have the
    /// same chance as normal ones.
    /// </summary>
    [Display(Name = "Luck chance of excellent items")]
    public float ExcellentLuckChance { get; set; } = 0.5f;

    /// <summary>
    /// Gets or sets the maximum total experience multiplier (server rate, account bonuses, events
    /// and weekends together). The bonus of a map (e.g. the cages of the arena) is not included.
    /// With 0, there is no limit.
    /// </summary>
    [Display(Name = "Maximum experience multiplier")]
    public float MaximumExperienceMultiplier { get; set; } = 1500;

    /// <summary>
    /// Gets or sets the experience multiplier of saturdays and sundays.
    /// </summary>
    [Display(Name = "Weekend experience multiplier")]
    public float WeekendExperienceMultiplier { get; set; } = 1.5f;

    /// <summary>
    /// Gets or sets the time zone which decides when the weekend is.
    /// </summary>
    [Display(Name = "Time zone")]
    public string TimeZoneId { get; set; } = "America/Santiago";

    /// <summary>
    /// Gets or sets the number of monsters from which on a spawn area of up to 7 x 7 fields
    /// is a hunting zone. With 0, there are no zones.
    /// </summary>
    [Display(Name = "Minimum monsters of a hunting zone")]
    public int ZoneMinimumQuantity { get; set; } = 5;

    /// <summary>
    /// Gets or sets the time after which a killed monster of a hunting zone respawns.
    /// </summary>
    [Display(Name = "Respawn delay of hunting zones")]
    public TimeSpan ZoneRespawnDelay { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Gets or sets the maximum number of members of a guild. With 0, there is no limit.
    /// </summary>
    [Display(Name = "Maximum guild members")]
    public int MaximumGuildMembers { get; set; } = 25;

    /// <summary>
    /// Gets or sets the part of the usual price which merchants pay for items.
    /// </summary>
    [Display(Name = "Merchant pay factor")]
    public float MerchantPayFactor { get; set; } = 0.1f;

    /// <summary>
    /// Gets or sets the percentage of zen which a normal player loses to the killer.
    /// </summary>
    [Display(Name = "Zen % of a killed normal player")]
    public int ZenPercentOfNormalVictim { get; set; } = 3;

    /// <summary>
    /// Gets or sets the percentage of zen which a player killer loses to a normal killer.
    /// </summary>
    [Display(Name = "Zen % of a killed player killer")]
    public int ZenPercentOfPlayerKillerVictim { get; set; } = 6;

    /// <summary>
    /// Gets or sets the percentage of zen which a player killer loses to another player killer.
    /// </summary>
    [Display(Name = "Zen % between player killers")]
    public int ZenPercentOfPlayerKillerByPlayerKiller { get; set; } = 10;

    /// <summary>
    /// Gets or sets the time in which the same killer can't take zen of the same victim again.
    /// </summary>
    [Display(Name = "Cooldown for the same victim")]
    public TimeSpan SameVictimCooldown { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Gets or sets the progress (resets and level) in percent of the own one which another player needs to be attacked first. With 0, everyone can be attacked.
    /// </summary>
    [Display(Name = "Minimum progress to be attacked (%)")]
    public int MinimumProgressPercentToAttack { get; set; } = 70;

    /// <summary>
    /// Gets or sets the experience factor of an active player killer.
    /// </summary>
    [Display(Name = "Experience factor of a player killer")]
    public float PlayerKillerExperienceFactor { get; set; } = 1.02f;

    /// <summary>
    /// Gets or sets the number of chat messages which a player may send within 10 seconds. With 0, there is no limit.
    /// </summary>
    [Display(Name = "Chat messages per 10 seconds")]
    public int ChatMessagesPerTenSeconds { get; set; } = 5;

    /// <summary>
    /// Gets or sets how often the same message may be sent within 30 seconds. With 0, there is no limit.
    /// </summary>
    [Display(Name = "Same message per 30 seconds")]
    public int ChatRepetitionsPerHalfMinute { get; set; } = 2;

    /// <summary>
    /// Gets or sets the folder of the local record of the game. Empty, to switch it off.
    /// </summary>
    [Display(Name = "Record folder")]
    public string JournalDirectory { get; set; } = "logs/mu-normal";

    /// <summary>
    /// Gets or sets the number of resets which unlocks the master experience.
    /// </summary>
    [Display(Name = "Resets required for master experience")]
    public int MinimumResetsForMaster { get; set; } = 130;

    /// <summary>
    /// Gets or sets the experience bonus of a party for each additional member.
    /// </summary>
    [Display(Name = "Party experience bonus per additional member")]
    public float PartyExperienceBonusPerMember { get; set; } = 1.05f;

    /// <summary>
    /// Gets or sets a factor which is applied to the experience of party members when the party
    /// has five members. Smaller parties are interpolated. It limits how much faster a party levels
    /// than a single player.
    /// </summary>
    [Display(Name = "Experience factor of a full party")]
    public float FullPartyExperienceFactor { get; set; } = 0.7f;

    /// <summary>
    /// Gets or sets the number of room ranks below the strongest party member from which on a
    /// member only receives half of the experience. With 0, nobody is penalized.
    /// </summary>
    [Display(Name = "Party rank gap for half experience")]
    public int PartyRankGapForHalfExperience { get; set; } = 3;
}
