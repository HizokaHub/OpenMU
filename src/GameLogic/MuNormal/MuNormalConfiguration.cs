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
    /// Gets or sets a value indicating whether the guild roles (assistant and officers) work.
    /// </summary>
    [Display(Name = "Guild roles: assistant and officers")]
    public bool GuildRoles { get; set; } = true;

    /// <summary>
    /// Gets or sets how many assistants (sub-leaders) a guild may have.
    /// </summary>
    [Display(Name = "Guild assistants per guild")]
    public int GuildAssistants { get; set; } = 1;

    /// <summary>
    /// Gets or sets how many officers (battle masters) a guild may have.
    /// </summary>
    [Display(Name = "Guild officers per guild")]
    public int GuildOfficers { get; set; } = 3;

    /// <summary>
    /// Gets or sets the level a character without resets needs to create a guild.
    /// </summary>
    [Display(Name = "Guild creation: minimum level (without resets)")]
    public int GuildCreationLevel { get; set; } = 100;

    /// <summary>
    /// Gets or sets the zen which creating a guild costs.
    /// </summary>
    [Display(Name = "Guild creation: zen")]
    public int GuildCreationZen { get; set; } = 5_000_000;

    /// <summary>
    /// Gets or sets the hours of hunting per day which give the full loot; 0 switches the limit off.
    /// </summary>
    [Display(Name = "Hunting: hours of full loot per day")]
    public int FullLootHoursPerDay { get; set; } = 10;

    /// <summary>
    /// Gets or sets the chance which a dropped jewel or item still has after the limit of the day.
    /// </summary>
    [Display(Name = "Hunting: loot chance after the limit (0.15 = 85 % less)")]
    public double LootChanceAfterLimit { get; set; } = 0.15;

    /// <summary>
    /// Gets or sets a value indicating whether the boss rooms open by the clock.
    /// </summary>
    [Display(Name = "Bosses: rooms by the clock (one boss per hour)")]
    public bool BossRooms { get; set; } = true;

    /// <summary>
    /// Gets or sets how many fighters fit into a boss room.
    /// </summary>
    [Display(Name = "Bosses: fighters per room")]
    public int BossRoomSize { get; set; } = 10;

    /// <summary>
    /// Gets or sets after how many minutes a boss leaves.
    /// </summary>
    [Display(Name = "Bosses: minutes until the boss leaves")]
    public int BossMinutes { get; set; } = 20;

    /// <summary>
    /// Gets or sets the life of a boss per fighter, in monsters of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: life per fighter, in hunting monsters")]
    public int BossLifeInMonsters { get; set; } = 100;

    /// <summary>
    /// Gets or sets how much harder a boss hits than a monster of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: damage factor")]
    public double BossDamageFactor { get; set; } = 3;

    /// <summary>
    /// Gets or sets the share of the life which the ring of the Ice Queen takes.
    /// </summary>
    [Display(Name = "Bosses: life share of an ice ring")]
    public double BossRingLifeShare { get; set; } = 0.35;

    /// <summary>
    /// Gets or sets how many kills of the level of the room the experience and zen of a boss are worth.
    /// </summary>
    [Display(Name = "Bosses: reward in hunting kills (about 30 minutes)")]
    public int BossRewardKills { get; set; } = 1000;

    /// <summary>
    /// Gets or sets the monster level of the rooms of the ten ranks.
    /// </summary>
    [Display(Name = "Bosses: monster level of the ten room ranks")]
    public string BossRoomLevels { get; set; } = "52,70,90,105,120,135,150,150,150,150";

    /// <summary>
    /// Gets or sets the column of the Ice Queen in her copy of Devias.
    /// </summary>
    [Display(Name = "Bosses: Ice Queen X")]
    public int IceQueenRoomX { get; set; } = 86;

    /// <summary>
    /// Gets or sets the row of the Ice Queen in her copy of Devias.
    /// </summary>
    [Display(Name = "Bosses: Ice Queen Y")]
    public int IceQueenRoomY { get; set; } = 160;

    /// <summary>
    /// Gets or sets the column of the Balrog in his copy of Lost Tower.
    /// </summary>
    [Display(Name = "Bosses: Balrog X")]
    public int BalrogRoomX { get; set; } = 30;

    /// <summary>
    /// Gets or sets the row of the Balrog in his copy of Lost Tower.
    /// </summary>
    [Display(Name = "Bosses: Balrog Y")]
    public int BalrogRoomY { get; set; } = 212;

    /// <summary>
    /// Gets or sets the column of the Hydra in her copy of Atlans.
    /// </summary>
    [Display(Name = "Bosses: Hydra X")]
    public int HydraRoomX { get; set; } = 20;

    /// <summary>
    /// Gets or sets the row of the Hydra in her copy of Atlans.
    /// </summary>
    [Display(Name = "Bosses: Hydra Y")]
    public int HydraRoomY { get; set; } = 228;

    /// <summary>
    /// Gets or sets the column of Zaikan in his copy of Tarkan.
    /// </summary>
    [Display(Name = "Bosses: Zaikan X")]
    public int ZaikanRoomX { get; set; } = 11;

    /// <summary>
    /// Gets or sets the row of Zaikan in his copy of Tarkan.
    /// </summary>
    [Display(Name = "Bosses: Zaikan Y")]
    public int ZaikanRoomY { get; set; } = 241;

    /// <summary>
    /// Gets or sets the column of Hell Maine in his copy of Aida.
    /// </summary>
    [Display(Name = "Bosses: Hell Maine X")]
    public int HellMaineRoomX { get; set; } = 123;

    /// <summary>
    /// Gets or sets the row of Hell Maine in his copy of Aida.
    /// </summary>
    [Display(Name = "Bosses: Hell Maine Y")]
    public int HellMaineRoomY { get; set; } = 103;

    /// <summary>
    /// Gets or sets the share of the life which a charge of Hell Maine takes.
    /// </summary>
    [Display(Name = "Bosses: life share of a Hell Maine charge")]
    public double BossChargeLifeShare { get; set; } = 0.35;

    /// <summary>
    /// Gets or sets the column of the Red Dragon in his copy of Lorencia.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon X")]
    public int RedDragonRoomX { get; set; } = 112;

    /// <summary>
    /// Gets or sets the row of the Red Dragon in his copy of Lorencia.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon Y")]
    public int RedDragonRoomY { get; set; } = 28;

    /// <summary>
    /// Gets or sets the share of the life which a line of fire of the flying Red Dragon takes.
    /// </summary>
    [Display(Name = "Bosses: life share of a Red Dragon fire line")]
    public double RedDragonFireLifeShare { get; set; } = 0.3;

    /// <summary>
    /// Gets or sets the life of one small dragon of the Red Dragon, in monsters of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon helper life (monsters)")]
    public double RedDragonHelperLifeInMonsters { get; set; } = 2;

    /// <summary>
    /// Gets or sets how many seconds the Red Dragon stays in the air at most.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon flight seconds")]
    public int RedDragonFlightSeconds { get; set; } = 20;

    /// <summary>
    /// Gets or sets how many hours the title and the extra zen of the slayer of the Red Dragon last.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon title hours")]
    public int RedDragonTitleHours { get; set; } = 72;

    /// <summary>
    /// Gets or sets the extra share of zen of the slayer of the Red Dragon.
    /// </summary>
    [Display(Name = "Bosses: Red Dragon extra zen share")]
    public double RedDragonExtraZen { get; set; } = 0.1;

    /// <summary>
    /// Gets or sets the column of Erohim in his copy of the Land of Trials.
    /// </summary>
    [Display(Name = "Bosses: Erohim X")]
    public int ErohimRoomX { get; set; } = 220;

    /// <summary>
    /// Gets or sets the row of Erohim in his copy of the Land of Trials.
    /// </summary>
    [Display(Name = "Bosses: Erohim Y")]
    public int ErohimRoomY { get; set; } = 211;

    /// <summary>
    /// Gets or sets the life of one protector of Erohim, in monsters of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: Erohim protector life (monsters)")]
    public double ErohimProtectorLifeInMonsters { get; set; } = 3;

    /// <summary>
    /// Gets or sets how many hours the guild blessing of Erohim lasts.
    /// </summary>
    [Display(Name = "Bosses: Erohim blessing hours")]
    public int ErohimBlessingHours { get; set; } = 2;

    /// <summary>
    /// Gets or sets the column of Kundun in his copy of Kalima 7.
    /// </summary>
    [Display(Name = "Bosses: Kundun X")]
    public int KundunRoomX { get; set; } = 26;

    /// <summary>
    /// Gets or sets the row of Kundun in his copy of Kalima 7.
    /// </summary>
    [Display(Name = "Bosses: Kundun Y")]
    public int KundunRoomY { get; set; } = 76;

    /// <summary>
    /// Gets or sets the column of the Dark Phoenix in her copy of Icarus.
    /// </summary>
    [Display(Name = "Bosses: Dark Phoenix X")]
    public int DarkPhoenixRoomX { get; set; } = 34;

    /// <summary>
    /// Gets or sets the row of the Dark Phoenix in her copy of Icarus.
    /// </summary>
    [Display(Name = "Bosses: Dark Phoenix Y")]
    public int DarkPhoenixRoomY { get; set; } = 238;

    /// <summary>
    /// Gets or sets the share of the life which a bomb of the Dark Phoenix takes.
    /// </summary>
    [Display(Name = "Bosses: life share of a Dark Phoenix bomb")]
    public double BossBombLifeShare { get; set; } = 0.3;

    /// <summary>
    /// Gets or sets the column where Selupan appears in the copy of his nest.
    /// </summary>
    [Display(Name = "Bosses: Selupan X")]
    public int SelupanRoomX { get; set; } = 145;

    /// <summary>
    /// Gets or sets the row where Selupan appears in the copy of his nest.
    /// </summary>
    [Display(Name = "Bosses: Selupan Y")]
    public int SelupanRoomY { get; set; } = 31;

    /// <summary>
    /// Gets or sets the life of one spider egg of Selupan, in monsters of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: Selupan egg life (monsters)")]
    public double SelupanEggLifeInMonsters { get; set; } = 2;

    /// <summary>
    /// Gets or sets the share of the life which a poison pool of Selupan takes per second.
    /// </summary>
    [Display(Name = "Bosses: life share of Selupan's poison per second")]
    public double BossPoisonLifeShare { get; set; } = 0.1;

    /// <summary>
    /// Gets or sets the life of an own boss of the 3rd class quest, in monsters of the level of the rank.
    /// </summary>
    [Display(Name = "Quest: own boss life (monsters)")]
    public double QuestBossLifeInMonsters { get; set; } = 20;

    /// <summary>
    /// Gets or sets the life of one helper of Zaikan, in monsters of the level of the room.
    /// </summary>
    [Display(Name = "Bosses: Zaikan helper life (monsters)")]
    public double ZaikanHelperLifeInMonsters { get; set; } = 10;

    /// <summary>
    /// Gets or sets the share of the life which a burst of the Hydra takes.
    /// </summary>
    [Display(Name = "Bosses: life share of a Hydra burst")]
    public double BossBurstLifeShare { get; set; } = 0.25;

    /// <summary>
    /// Gets or sets the share of the life which the fire of the Balrog takes per second.
    /// </summary>
    [Display(Name = "Bosses: life share of the Balrog fire per second")]
    public double BossFireLifeShare { get; set; } = 0.08;

    /// <summary>
    /// Gets or sets how many fire patches stay on the ground at most; then the oldest one goes out.
    /// </summary>
    [Display(Name = "Bosses: most fire patches of the Balrog")]
    public int BossFirePatches { get; set; } = 14;

    /// <summary>
    /// Gets the monster level of the room of a rank.
    /// </summary>
    /// <param name="rank">The rank, from 1.</param>
    /// <returns>The monster level.</returns>
    public int GetBossLevel(int rank)
    {
        var levels = (this.BossRoomLevels ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return levels.Length > 0 && int.TryParse(levels[Math.Clamp(rank - 1, 0, levels.Length - 1)], out var level) ? level : 52;
    }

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
    public float ComboDamageFactor { get; set; } = 2.0f;

    /// <summary>
    /// Gets or sets the damage of each skill in percent, as number:percent separated by semicolons; skills which are not listed do 100 %.
    /// </summary>
    [Display(Name = "Damage of the skills (number:percent)")]
    public string SkillDamage { get; set; } = "263:60;4:100;11:100;17:100;19:100;20:100;21:100;22:100;23:100;24:100;47:100;60:100;260:100;1:110;2:110;3:110;7:110;41:110;49:110;66:110;214:110;261:55;269:110;5:120;8:120;13:120;42:120;44:120;51:120;55:120;56:120;61:120;62:120;76:120;215:120;223:120;224:120;235:120;262:60;264:120;9:130;10:130;12:130;43:130;45:130;52:130;57:130;73:130;74:130;78:130;225:130;265:130;14:140;38:140;39:140;46:140;65:140;230:140;232:140;236:140;237:140;238:140;270:140;40:250";

    /// <summary>
    /// Gets or sets the damage of the attack without a skill.
    /// </summary>
    [Display(Name = "Damage factor without skill")]
    public double BasicAttackDamageFactor { get; set; } = 0.9;

    /// <summary>
    /// Gets or sets the factor of a Magic Gladiator with a weapon of the kind of his skill (sword for physical, staff for wizardry).
    /// </summary>
    [Display(Name = "Magic Gladiator weapon factor")]
    public double MagicGladiatorWeaponFactor { get; set; } = 1.1;

    /// <summary>
    /// Gets or sets the factor of all damage between players, so that duels keep their length with the stronger skills.
    /// </summary>
    [Display(Name = "Damage factor between players")]
    public double PlayerDamageFactor { get; set; } = 0.7;

    /// <summary>
    /// Gets or sets the damage factor of a Summoner against players, without her curses.
    /// </summary>
    [Display(Name = "Summoner damage factor in duels")]
    public double SummonerDuelFactor { get; set; } = 0.85;

    /// <summary>
    /// Gets or sets the share of the maximum life in percent which a large healing potion gives back; medium and small ones give two thirds and one third.
    /// </summary>
    [Display(Name = "Large potion (percent of life)")]
    public double PotionHealPercent { get; set; } = 10;

    /// <summary>
    /// Gets or sets the factor of all healing (potions and Heal) while a player fights against another player.
    /// </summary>
    [Display(Name = "Healing while fighting players")]
    public double PlayerFightHealFactor { get; set; } = 0.1;

    /// <summary>
    /// Gets or sets the price of one large complex or large mana potion at a merchant.
    /// </summary>
    [Display(Name = "Price of a potion")]
    public int PotionPrice { get; set; } = 5000;

    /// <summary>
    /// Gets or sets the number of potions of one dropped stack.
    /// </summary>
    [Display(Name = "Potions per drop")]
    public byte PotionsPerDrop { get; set; } = 5;

    /// <summary>
    /// Gets or sets the balance of the duels: rows "progress:length:49 factors", separated by ';'. The progress
    /// is resets * 400 + level. The factors are class against class (attacker by defender) in the order Dark Wizard,
    /// Dark Knight, Elf, Magic Gladiator, Dark Lord, Summoner, Rage Fighter. It is generated by the meter.
    /// </summary>
    [Display(Name = "Duel balance table", Description = "progress:length:49 factors (attacker class by defender class), rows separated by ';'. Empty: no balance.")]
    public string DuelTable { get; set; } = MuNormalDuelTable.Default;

    /// <summary>
    /// Gets or sets the factor of the values which buffs have on party members (see MuNormalBuffs.GetAllyStrength).
    /// </summary>
    [Display(Name = "Buff strength on allies", Description = "Multiplies the 8 to 12 % which each class gives to party members. 0: none.")]
    public double AllyBuffFactor { get; set; } = 1.0;

    /// <summary>
    /// Gets or sets the correction of the duels between players with everything at +15, in the format of
    /// <see cref="DuelTable"/> (the length is not used). With less gear only part of it applies.
    /// </summary>
    [Display(Name = "Duel correction for +15 gear", Description = "Rows as in the duel balance table. Empty: no correction.")]
    public string TopGearDuelTable { get; set; } = MuNormalDuelTable.TopGear;

    /// <summary>
    /// Gets or sets the most damage which all pets together add.
    /// </summary>
    [Display(Name = "Pets: most added damage")]
    public double PetDamageCap { get; set; } = 0.3;

    /// <summary>
    /// Gets or sets the most damage which all pets together take away.
    /// </summary>
    [Display(Name = "Pets: most reduced damage")]
    public double PetReductionCap { get; set; } = 0.3;

    /// <summary>
    /// Gets or sets the damage which the golden Fenrir adds.
    /// </summary>
    [Display(Name = "Golden Fenrir: added damage")]
    public double GoldenFenrirDamage { get; set; } = 0.05;

    /// <summary>
    /// Gets or sets a value indicating whether a new Dark Lord starts with a Dark Raven.
    /// </summary>
    [Display(Name = "Dark Raven for new Dark Lords")]
    public bool GiveDarkRavenToNewDarkLords { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether a new character starts with the welcome kit.
    /// </summary>
    [Display(Name = "Welcome kit for new characters")]
    public bool GiveWelcomeKit { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the Ring of Warrior (levels 40 and 80) gives a piece of the class of the one who opens it.
    /// </summary>
    [Display(Name = "Ring of Warrior gives pieces of the class")]
    public bool RingGivesPiecesOfTheClass { get; set; } = true;

    /// <summary>
    /// Gets or sets the zen which the first character of an account gets with the welcome kit.
    /// </summary>
    [Display(Name = "Welcome kit: zen of the first character of an account")]
    public int WelcomeKitZen { get; set; } = 100_000;

    /// <summary>
    /// Gets or sets the number of large complex potions and of large mana potions in the welcome kit.
    /// </summary>
    [Display(Name = "Welcome kit: potions of each kind")]
    public byte WelcomeKitPotions { get; set; } = 50;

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
    public string MonsterTable { get; set; } = "1:100:2:5;8:700:5:26;30:2100:10:65;52:3500:15:100;70:5900:20:150;90:14000:25:260;120:26600:30:460;150:39000:32:600";

    /// <summary>
    /// Gets or sets the numbers of the strong maps, separated by commas.
    /// </summary>
    [Display(Name = "Strong maps", Description = "Their monsters are made for full characters (Swamp 56, Raklion 57/58, Vulcanus 63, Karutan 80/81).")]
    public string StrongMaps { get; set; } = "56,57,58,63,80,81";

    /// <summary>
    /// Gets or sets the life of the monsters of the strong maps.
    /// </summary>
    [Display(Name = "Strong maps: monster life")]
    public float StrongMonsterLife { get; set; } = 390000;

    /// <summary>
    /// Gets or sets the defense share of the monsters of the strong maps.
    /// </summary>
    [Display(Name = "Strong maps: monster defense")]
    public float StrongMonsterDefense { get; set; } = 0.3f;

    /// <summary>
    /// Gets or sets the damage per hit of the monsters of the strong maps, before defense. A full character
    /// takes 40 % of it, which is 3.600: alone against 8 it survives.
    /// </summary>
    [Display(Name = "Strong maps: monster damage")]
    public float StrongMonsterDamage { get; set; } = 9000;
}
