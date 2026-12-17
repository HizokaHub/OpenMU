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
    public float MaximumExperienceMultiplier { get; set; } = 3000;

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

    /// <summary>
    /// Gets or sets a value indicating whether the new combat formulas and the monster table are used.
    /// </summary>
    [Display(Name = "Use the new combat formulas", Description = "Damage, defense, hit and monster values of the MU normal design. Switch on only together with a server restart.")]
    public bool UseStatCurve { get; set; }

    /// <summary>
    /// Gets or sets the number of points of a stat which gives its full effect.
    /// </summary>
    [Display(Name = "Stat cap")]
    public float StatCap { get; set; } = 65500;

    /// <summary>
    /// Gets or sets the exponent of the stat curve. Below 1, the first points give more.
    /// </summary>
    [Display(Name = "Stat curve exponent")]
    public float StatCurveExponent { get; set; } = 0.6f;

    /// <summary>
    /// Gets or sets the damage which a full main stat gives, without second stat and equipment.
    /// </summary>
    [Display(Name = "Damage of a full main stat")]
    public float DamageScale { get; set; } = 12500;

    /// <summary>
    /// Gets or sets the scale of the life which the curve adds for few vitality points.
    /// </summary>
    [Display(Name = "Life of the curve", Description = "Additional life = this value * (curve - linear share). It adds nothing with a full vitality.")]
    public float CurveLifeScale { get; set; } = 200000;

    /// <summary>
    /// Gets or sets the item power (drop level + 4 per item level, + 10 if excellent) which counts as the best equipment.
    /// </summary>
    [Display(Name = "Power of the best item")]
    public float BestItemPower { get; set; } = 200;

    /// <summary>
    /// Gets or sets the share of the damage which full agility takes away.
    /// </summary>
    [Display(Name = "Maximum defense of agility")]
    public float StatDefenseMaximum { get; set; } = 0.3f;

    /// <summary>
    /// Gets or sets the share of the damage which the best armor takes away.
    /// </summary>
    [Display(Name = "Maximum defense of armor")]
    public float ArmorDefenseMaximum { get; set; } = 0.3f;

    /// <summary>
    /// Gets or sets the most which defense, wings, pets and item options can take away together. Buffs come on top.
    /// </summary>
    [Display(Name = "Maximum damage reduction")]
    public float MaximumDamageReduction { get; set; } = 0.6f;

    /// <summary>
    /// Gets or sets the chance to dodge with full agility.
    /// </summary>
    [Display(Name = "Maximum dodge chance")]
    public float DodgeMaximum { get; set; } = 0.3f;

    /// <summary>
    /// Gets or sets the chance of a player to hit without any agility.
    /// </summary>
    [Display(Name = "Minimum hit chance")]
    public float MinimumHitChance { get; set; } = 0.85f;

    /// <summary>
    /// Gets or sets the chance of a monster to hit.
    /// </summary>
    [Display(Name = "Monster hit chance")]
    public float MonsterHitChance { get; set; } = 0.8f;

    /// <summary>
    /// Gets or sets the share of the defense which the full strength of a wizard or summoner ignores.
    /// </summary>
    [Display(Name = "Maximum defense ignore of strength")]
    public float StrengthDefenseIgnoreMaximum { get; set; } = 0.25f;

    /// <summary>
    /// Gets or sets the factor of the last hit of a combo.
    /// </summary>
    [Display(Name = "Combo damage factor")]
    public float ComboDamageFactor { get; set; } = 1.75f;

    /// <summary>
    /// Gets or sets the damage factor of the third spell of an elemental chain of a Grand Master.
    /// </summary>
    [Display(Name = "Elemental chain damage factor")]
    public double ChainDamageFactor { get; set; } = 1.75;

    /// <summary>
    /// Gets or sets the additional damage per mark which the finisher of a High Elf consumes.
    /// </summary>
    [Display(Name = "Damage per mark of the hunter")]
    public double MarkDamageFactor { get; set; } = 0.3;

    /// <summary>
    /// Gets or sets the numbers of the skills of the High Elf which consume the marks, separated by commas.
    /// </summary>
    [Display(Name = "Skills which consume the marks (52 = Penetration)")]
    public string ElfFinisherSkills { get; set; } = "52";

    /// <summary>
    /// Gets or sets the damage factor of the powered attack of a mixed Duel Master.
    /// </summary>
    [Display(Name = "Arcane edge damage factor")]
    public double ArcaneEdgeFactor { get; set; } = 1.5;

    /// <summary>
    /// Gets or sets the damage factor of a Summoner against targets with her curse.
    /// </summary>
    [Display(Name = "Damage factor against cursed targets")]
    public double CurseDamageFactor { get; set; } = 1.25;

    /// <summary>
    /// Gets or sets the damage factor of the classes without a mechanic of their own (Dark Lord, Rage Fighter, pure Duel Master).
    /// </summary>
    [Display(Name = "Damage factor of classes without mechanic")]
    public double ClassWithoutMechanicFactor { get; set; } = 1.12;

    /// <summary>
    /// Gets or sets a value indicating whether a new Dark Lord starts with a Dark Raven.
    /// </summary>
    [Display(Name = "Dark Raven for new Dark Lords")]
    public bool GiveDarkRavenToNewDarkLords { get; set; } = true;

    /// <summary>
    /// Gets or sets the share of his damage which a Dark Lord does with his own hits.
    /// </summary>
    [Display(Name = "Dark Lord: own share")]
    public float DarkLordOwnShare { get; set; } = 0.75f;

    /// <summary>
    /// Gets or sets the share which the Dark Horse adds while the Dark Lord rides it.
    /// </summary>
    [Display(Name = "Dark Lord: share of the Dark Horse")]
    public float DarkHorseShare { get; set; } = 0.1f;

    /// <summary>
    /// Gets or sets the share of the damage of the Dark Lord which his Dark Raven does on its own.
    /// </summary>
    [Display(Name = "Dark Lord: share of the Dark Raven")]
    public float DarkRavenShare { get; set; } = 0.15f;

    /// <summary>
    /// Gets or sets the hits per second of a character which the share of the raven is calculated with.
    /// </summary>
    [Display(Name = "Reference hits per second")]
    public float ReferenceHitsPerSecond { get; set; } = 1.2f;

    /// <summary>
    /// Gets or sets the values of the hunting monsters by their level, as "level:life:defense %:damage per hit" rows.
    /// </summary>
    [Display(Name = "Monster table", Description = "level:life:defense %:damage per hit, separated by ';'. Values between two levels are interpolated.")]
    public string MonsterTable { get; set; } = "1:100:2:5;8:700:5:26;30:1900:10:65;52:2900:15:100;70:4500:20:150;90:10000:25:260;120:19000:30:460;150:28000:32:600";

    /// <summary>
    /// Gets or sets the numbers of the strong maps, separated by commas.
    /// </summary>
    [Display(Name = "Strong maps", Description = "Their monsters are made for full characters (Swamp 56, Raklion 57/58, Vulcanus 63, Karutan 80/81).")]
    public string StrongMaps { get; set; } = "56,57,58,63,80,81";

    /// <summary>
    /// Gets or sets the life of the monsters of the strong maps.
    /// </summary>
    [Display(Name = "Strong maps: monster life")]
    public float StrongMonsterLife { get; set; } = 280000;

    /// <summary>
    /// Gets or sets the defense share of the monsters of the strong maps.
    /// </summary>
    [Display(Name = "Strong maps: monster defense")]
    public float StrongMonsterDefense { get; set; } = 0.3f;

    /// <summary>
    /// Gets or sets the damage per hit of the monsters of the strong maps, before defense. A full character
    /// takes 40 % of it, which is 12.000.
    /// </summary>
    [Display(Name = "Strong maps: monster damage")]
    public float StrongMonsterDamage { get; set; } = 30000;
}
