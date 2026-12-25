// <copyright file="MuNormalCombat.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Globalization;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// The combat formulas of the "MU normal" game (design topic 1 and 2): every stat point counts on a curve,
/// the equipment doubles what the stats give, defense is a percentage and monsters follow a table by their level.
/// </summary>
public static class MuNormalCombat
{
    private const int ClassCount = 7;
    private const byte LastWeaponGroup = 5;
    private const byte StaffGroup = 5;

    private static readonly ConcurrentDictionary<string, MonsterTableRow[]> MonsterTables = new();

    private static readonly ConcurrentDictionary<string, Dictionary<short, double>> SkillTables = new();

    private static readonly ConditionalWeakTable<Player, StrongBox<DateTime>> PlayerFights = new();

    private static readonly ConcurrentDictionary<string, DuelRow[]> DuelTables = new();

    private enum ClassFamily
    {
        DarkWizard,
        DarkKnight,
        FairyElf,
        MagicGladiator,
        DarkLord,
        Summoner,
        RageFighter,
    }

    /// <summary>
    /// Gets the share of the maximum effect which a number of stat points gives. The first points give more,
    /// but every point adds something up to the cap.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="points">The stat points.</param>
    /// <returns>A value between 0 and 1.</returns>
    public static double Curve(MuNormalConfiguration rules, double points)
        => rules.StatCap <= 0 ? 0 : Math.Pow(Math.Clamp(points / rules.StatCap, 0, 1), rules.StatCurveExponent);

    /// <summary>
    /// Gets the damage which the stats give, without equipment. Which stats count depends on the class; classes
    /// with two styles use the one the character put more points into.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="classNumber">The number of the character class.</param>
    /// <param name="stats">The stats.</param>
    /// <param name="isSpell">For a Magic Gladiator: if the skill is a spell (energy) or a sword hit (strength).</param>
    /// <returns>The damage.</returns>
    public static double GetStatDamage(MuNormalConfiguration rules, byte classNumber, StatPoints stats, bool? isSpell = null)
    {
        var (main, second) = GetFamily(classNumber) switch
        {
            ClassFamily.DarkKnight => (stats.Strength, stats.Energy),
            ClassFamily.DarkWizard or ClassFamily.Summoner => (stats.Energy, stats.Agility),
            ClassFamily.FairyElf => stats.Agility >= stats.Energy ? (stats.Agility, stats.Strength) : (stats.Energy, stats.Agility),
            ClassFamily.MagicGladiator => (isSpell switch { true => stats.Energy, false => stats.Strength, null => Math.Max(stats.Strength, stats.Energy) }, stats.Agility),
            ClassFamily.DarkLord => stats.Strength >= stats.Leadership ? (stats.Strength, stats.Leadership) : (stats.Leadership, stats.Vitality),
            _ => (stats.Strength, Math.Max(stats.Vitality, stats.Energy)),
        };

        return rules.DamageScale * Curve(rules, main) * (1 + Curve(rules, second));
    }

    /// <summary>
    /// Gets the share of his full damage which a character does with his own hits. A Dark Lord shares it with
    /// his pets: he keeps one part, the Dark Horse adds its part while he rides it, the Dark Raven does the rest.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="classNumber">The number of the character class.</param>
    /// <param name="isRidingDarkHorse">If he rides a Dark Horse.</param>
    /// <returns>The share.</returns>
    public static double GetOwnDamageShare(MuNormalConfiguration rules, byte classNumber, bool isRidingDarkHorse)
        => GetFamily(classNumber) != ClassFamily.DarkLord ? 1 : rules.DarkLordOwnShare + (isRidingDarkHorse ? rules.DarkHorseShare : 0);

    /// <summary>
    /// Gets the damage of one hit of the Dark Raven. It is a share of the damage of its master, per second, so it
    /// stays worth it with every level of master and raven: a faster raven hits more often and weaker.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="masterDamage">The full damage of one hit of the master.</param>
    /// <param name="ravenDelay">The time between two attacks of the raven.</param>
    /// <returns>The damage.</returns>
    public static double GetRavenDamage(MuNormalConfiguration rules, double masterDamage, TimeSpan ravenDelay)
        => masterDamage * rules.DarkRavenShare * rules.ReferenceHitsPerSecond * ravenDelay.TotalSeconds;

    /// <summary>
    /// Gets the quality of one piece of equipment, relative to the best one.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="dropLevel">The drop level of the item.</param>
    /// <param name="itemLevel">The item level (+0 to +15).</param>
    /// <param name="isExcellent">If the item is excellent.</param>
    /// <returns>A value between 0 and 1.</returns>
    public static double GetItemQuality(MuNormalConfiguration rules, int dropLevel, int itemLevel, bool isExcellent)
        => rules.BestItemPower <= 0 ? 0 : Math.Clamp((dropLevel + (4.0 * itemLevel) + (isExcellent ? 10 : 0)) / rules.BestItemPower, 0, 1);

    /// <summary>
    /// Gets the quality of the weapon of a player, the better one of both hands.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="player">The player.</param>
    /// <returns>A value between 0 and 1.</returns>
    public static double GetWeaponQuality(MuNormalConfiguration rules, Player player, bool? forSpell = null)
    {
        var best = 0.0;
        foreach (var item in player.Inventory?.EquippedItems ?? [])
        {
            if (IsHandWeapon(item)
                && item.Definition is { } definition
                && (forSpell is null || IsWeaponFor(definition, forSpell.Value)))
            {
                best = Math.Max(best, GetItemQuality(rules, definition.DropLevel, item.Level, item.IsExcellent()));
            }
        }

        return best;
    }

    /// <summary>
    /// Gets the factor which balances the damage between two players. The pair of classes is taken at the progress of
    /// the attacker; the length of the duel at the middle of both, so that the stronger one stays stronger.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="attackerClass">The class number of the attacker.</param>
    /// <param name="defenderClass">The class number of the defender.</param>
    /// <param name="attackerProgress">The progress of the attacker: resets * 400 + level.</param>
    /// <param name="defenderProgress">The progress of the defender.</param>
    /// <param name="gearShare">How far the gear of both is between the usual one (0) and everything at +15 (1).</param>
    /// <returns>The factor; 1 without a table.</returns>
    public static double GetDuelFactor(MuNormalConfiguration rules, byte attackerClass, byte defenderClass, double attackerProgress, double defenderProgress, double gearShare = 0)
    {
        var table = DuelTables.GetOrAdd(rules.DuelTable ?? string.Empty, ParseDuelTable);
        if (table.Length == 0)
        {
            return 1;
        }

        var pair = ((int)GetFamily(attackerClass) * ClassCount) + (int)GetFamily(defenderClass);
        var factor = Interpolate(table, (attackerProgress + defenderProgress) / 2, row => row.Length)
                     * Interpolate(table, attackerProgress, row => row.Pairs[pair]);
        var topGear = gearShare > 0 ? DuelTables.GetOrAdd(rules.TopGearDuelTable ?? string.Empty, ParseDuelTable) : [];
        return topGear.Length == 0
            ? factor
            : factor * Math.Pow(Interpolate(topGear, (attackerProgress + defenderProgress) / 2, row => row.Pairs[pair]), Math.Min(gearShare, 1));
    }

    /// <summary>
    /// Gets how far the armor and the weapons of a player are between the usual level (+4 or less, 0) and +15 (1).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The share.</returns>
    public static double GetGearShare(Player player)
    {
        var total = 0;
        var count = 0;
        foreach (var item in player.Inventory?.EquippedItems ?? [])
        {
            // Armor and weapons; ammunition doesn't count.
            if (item.Definition is { } definition && definition.Group <= 11 && !(definition.Group == 4 && definition.Number is 7 or 15))
            {
                total += item.Level;
                count++;
            }
        }

        return count == 0 ? 0 : Math.Clamp((((double)total / count) - 4) / 11, 0, 1);
    }

    /// <summary>
    /// Remembers that two players are fighting each other.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="defender">The attacked player.</param>
    /// <param name="now">The current time.</param>
    public static void NotePlayerFight(Player attacker, Player defender, DateTime? now = null)
    {
        var time = now ?? DateTime.UtcNow;
        PlayerFights.GetOrCreateValue(attacker).Value = time;
        PlayerFights.GetOrCreateValue(defender).Value = time;
    }

    /// <summary>
    /// Determines whether the player hit or was hit by another player within the last ten seconds.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="now">The current time.</param>
    /// <returns><c>true</c> while fighting a player.</returns>
    public static bool IsFightingPlayer(Player player, DateTime? now = null)
        => PlayerFights.TryGetValue(player, out var last) && (now ?? DateTime.UtcNow) - last.Value < TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets the share of the maximum which a potion of life or shield gives back.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="size">The size of the potion: 1 for the large one.</param>
    /// <param name="isFightingPlayer">If the drinker fights against a player.</param>
    /// <returns>The share.</returns>
    public static double GetPotionShare(MuNormalConfiguration rules, double size, bool isFightingPlayer)
        => rules.PotionHealPercent / 100 * size * (isFightingPlayer ? rules.PlayerFightHealFactor : 1);

    /// <summary>
    /// Gets the factor of the damage of a skill: the skills of a class are in steps of 10 %.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="skill">The skill, or <c>null</c> for the attack without a skill.</param>
    /// <returns>The factor.</returns>
    public static double GetSkillFactor(MuNormalConfiguration rules, SkillEntry? skill)
    {
        if (skill?.Skill is not { } used)
        {
            return rules.BasicAttackDamageFactor;
        }

        var table = SkillTables.GetOrAdd(rules.SkillDamage ?? string.Empty, ParseSkillTable);
        if (table.TryGetValue((short)used.Number, out var factor))
        {
            return factor;
        }

        // A master skill counts like the skill which it strengthens.
        if (used.MasterDefinition is not null)
        {
            foreach (var baseSkill in used.GetBaseSkills(true))
            {
                if (table.TryGetValue((short)baseSkill.Number, out var baseFactor))
                {
                    return baseFactor;
                }
            }
        }

        return 1;
    }

    /// <summary>
    /// Determines whether the player has a weapon which powers spells: a staff, or a magic sword.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="forSpell">If a weapon for spells is wanted, otherwise a weapon of strength.</param>
    /// <returns><c>true</c>, if the player wears such a weapon.</returns>
    public static bool HasWeaponFor(Player player, bool forSpell)
        => (player.Inventory?.EquippedItems ?? []).Any(item => IsHandWeapon(item) && IsWeaponFor(item.Definition!, forSpell));

    /// <summary>
    /// Gets the quality of the armor of a player, over all pieces which the class can wear.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="player">The player.</param>
    /// <returns>A value between 0 and 1.</returns>
    public static double GetArmorQuality(MuNormalConfiguration rules, Player player)
    {
        var total = 0.0;
        foreach (var item in player.Inventory?.EquippedItems ?? [])
        {
            if (item.ItemSlot >= InventoryConstants.HelmSlot && item.ItemSlot <= InventoryConstants.BootsSlot && item.Definition is { } definition)
            {
                total += GetItemQuality(rules, definition.DropLevel, item.Level, item.IsExcellent());
            }
        }

        // Magic Gladiators wear no helm and Rage Fighters no gloves.
        var family = GetFamily((byte)(player.SelectedCharacter?.CharacterClass?.Number ?? 0));
        var pieces = family is ClassFamily.MagicGladiator or ClassFamily.RageFighter ? 4 : 5;
        return Math.Clamp(total / pieces, 0, 1);
    }

    /// <summary>
    /// Gets the share of the damage which the defense of a player takes away.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="agility">The agility.</param>
    /// <param name="armorQuality">The quality of the armor.</param>
    /// <returns>A value between 0 and 1.</returns>
    public static double GetPlayerDefense(MuNormalConfiguration rules, double agility, double armorQuality)
        => (rules.StatDefenseMaximum * Curve(rules, agility)) + (rules.ArmorDefenseMaximum * armorQuality);

    /// <summary>
    /// Gets the chance of a player to hit, before the target dodges.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="agility">The agility of the attacker.</param>
    /// <returns>The chance.</returns>
    public static double GetPlayerHitChance(MuNormalConfiguration rules, double agility)
        => rules.MinimumHitChance + ((1 - rules.MinimumHitChance) * Curve(rules, agility));

    /// <summary>
    /// Gets the chance of a player to dodge a hit.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="agility">The agility of the defender.</param>
    /// <returns>The chance.</returns>
    public static double GetDodgeChance(MuNormalConfiguration rules, double agility)
        => rules.DodgeMaximum * Curve(rules, agility);

    /// <summary>
    /// Gets the values of a monster of the given level, interpolated from <see cref="MuNormalConfiguration.MonsterTable"/>.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="monsterLevel">The level of the monster.</param>
    /// <returns>Life, defense share and damage per hit.</returns>
    public static (double Life, double Defense, double Damage) GetMonsterValues(MuNormalConfiguration rules, double monsterLevel)
    {
        var table = MonsterTables.GetOrAdd(rules.MonsterTable ?? string.Empty, ParseMonsterTable);
        if (table.Length == 0)
        {
            return default;
        }

        var upper = Array.FindIndex(table, row => row.Level >= monsterLevel);
        if (upper == 0)
        {
            return (table[0].Life, table[0].Defense, table[0].Damage);
        }

        if (upper < 0)
        {
            return (table[^1].Life, table[^1].Defense, table[^1].Damage);
        }

        var low = table[upper - 1];
        var high = table[upper];
        var part = (monsterLevel - low.Level) / (high.Level - low.Level);
        return (
            low.Life + ((high.Life - low.Life) * part),
            low.Defense + ((high.Defense - low.Defense) * part),
            low.Damage + ((high.Damage - low.Damage) * part));
    }

    /// <summary>
    /// Gets the values of a monster. Monsters of the strong maps (Karutan, Swamp, Raklion, Vulcanus) are made
    /// for full characters, whatever their level; all others follow the table.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="monster">The monster.</param>
    /// <returns>Life, defense share and damage per hit.</returns>
    public static (double Life, double Defense, double Damage) GetMonsterValues(MuNormalConfiguration rules, Monster monster)
        => monster.MuNormalBossDamage <= 0 && IsStrongMap(rules, monster.CurrentMap.MapId)
            ? (rules.StrongMonsterLife, rules.StrongMonsterDefense, rules.StrongMonsterDamage)
            : GetMonsterValues(rules, monster.Attributes[Stats.Level]);

    /// <summary>
    /// Determines whether a map is one of the strong maps for full characters.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="mapNumber">The map number.</param>
    /// <returns><c>true</c> for a strong map.</returns>
    public static bool IsStrongMap(MuNormalConfiguration rules, ushort mapNumber)
        => (rules.StrongMaps ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(number => ushort.TryParse(number, CultureInfo.InvariantCulture, out var strong) && strong == mapNumber);

    /// <summary>
    /// Gets the rules, if the new formulas apply to this pair of attacker and target.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="defender">The target.</param>
    /// <returns>The rules, or <c>null</c> if the original formulas apply.</returns>
    public static MuNormalConfiguration? GetCombatRules(IAttacker attacker, IAttackable defender)
    {
        // A Dark Raven fights for its master.
        var player = attacker as Player ?? (attacker as AttackerSurrogate)?.Owner ?? defender as Player;
        if (player is null
            || player.IsMobaClone
            || player.GameContext.GetMuNormalRules() is not { UseStatCurve: true } rules)
        {
            return null;
        }

        return IsCovered(attacker) && IsCovered(defender) ? rules : null;
    }

    /// <summary>
    /// Gives a monster the life of the table. It is done when the monster is in a fight for the first time.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="monster">The monster.</param>
    public static void EnsureMonsterLife(MuNormalConfiguration rules, Monster monster)
    {
        lock (monster)
        {
            if (monster.HasMuNormalLife)
            {
                return;
            }

            monster.HasMuNormalLife = true;
            var life = (float)Math.Round(GetMonsterValues(rules, monster).Life);
            var original = monster.Attributes[Stats.MaximumHealth];
            if (life <= 0 || original <= 0)
            {
                return;
            }

            var healthShare = monster.Health / original;
            monster.Attributes.AddElement(new SimpleElement(life - original, AggregateType.AddRaw), Stats.MaximumHealth);
            monster.Attributes[Stats.CurrentHealth] = (float)Math.Round(life * Math.Min(1, healthShare));
        }
    }

    /// <summary>
    /// Gets the life which the curve adds on top of the linear life of the class. Without it, a character with
    /// few points would die in seconds to the monsters of the table. With a full vitality it adds nothing.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="vitality">The vitality.</param>
    /// <returns>The additional life.</returns>
    public static double GetCurveLife(MuNormalConfiguration rules, double vitality)
        => rules.StatCap <= 0 ? 0 : rules.CurveLifeScale * Math.Max(0, Curve(rules, vitality) - Math.Min(1, vitality / rules.StatCap));

    /// <summary>
    /// Adds the life of the curve to a player, if the new formulas are switched on.
    /// </summary>
    /// <param name="player">The player.</param>
    public static void AttachCurveLife(Player player)
    {
        if (player.Attributes is { } attributes
            && player.GameContext.GetMuNormalRules() is { UseStatCurve: true } rules)
        {
            attributes.AddElement(new CurveLifeElement(rules, player, attributes.GetOrCreateAttribute(Stats.TotalVitality)), Stats.MaximumHealth);
        }
    }

    private static bool IsHandWeapon(Item item)
        => (item.ItemSlot == InventoryConstants.LeftHandSlot || item.ItemSlot == InventoryConstants.RightHandSlot)
           && item.Definition is { } definition && definition.Group <= LastWeaponGroup && !definition.IsAmmunition;

    private static bool IsWeaponFor(ItemDefinition definition, bool forSpell)
        => forSpell
            ? definition.BasePowerUpAttributes.Any(a => Equals(a.TargetAttribute, Stats.StaffRise))
            : definition.Group != StaffGroup;

    private static Dictionary<short, double> ParseSkillTable(string text)
    {
        var table = new Dictionary<short, double>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var values = part.Split(':');
            if (values.Length == 2
                && short.TryParse(values[0], CultureInfo.InvariantCulture, out var number)
                && double.TryParse(values[1], CultureInfo.InvariantCulture, out var percent))
            {
                table[number] = percent / 100;
            }
        }

        return table;
    }

    private static bool IsCovered(object fighter)
    {
        if (fighter is Player player)
        {
            return !player.IsMobaClone;
        }

        if (fighter is AttackerSurrogate surrogate)
        {
            return !surrogate.Owner.IsMobaClone;
        }

        // The bosses of the boss rooms use the formulas too.
        if (fighter is Monster { MuNormalBossDamage: > 0 })
        {
            return true;
        }

        // Only the normal hunting monsters follow the table. Bosses (long respawn), event monsters,
        // summons of players and everything of the MOBA keep their own values.
        return fighter is Monster { SummonedBy: null } monster
            && monster.Definition.ObjectKind == NpcObjectKind.Monster
            && monster.SpawnArea.SpawnTrigger == SpawnTrigger.Automatic
            && monster.Definition.RespawnDelay < TimeSpan.FromMinutes(1)
            && !MuNormalBosses.IsBoss(monster.Definition)
            && monster.CurrentMap.MapId != MobaCloneFactory.ArenaMapNumber;
    }

    private static ClassFamily GetFamily(byte classNumber) => (classNumber / 4) switch
    {
        1 => ClassFamily.DarkKnight,
        2 => ClassFamily.FairyElf,
        3 => ClassFamily.MagicGladiator,
        4 => ClassFamily.DarkLord,
        5 => ClassFamily.Summoner,
        6 => ClassFamily.RageFighter,
        _ => ClassFamily.DarkWizard,
    };

    private static double Interpolate(DuelRow[] table, double progress, Func<DuelRow, double> value)
    {
        var upper = Array.FindIndex(table, row => row.Progress >= progress);
        if (upper == 0)
        {
            return value(table[0]);
        }

        if (upper < 0)
        {
            return value(table[^1]);
        }

        var low = table[upper - 1];
        var high = table[upper];
        var part = (progress - low.Progress) / (high.Progress - low.Progress);
        return value(low) + ((value(high) - value(low)) * part);
    }

    private static DuelRow[] ParseDuelTable(string text)
    {
        var rows = new List<DuelRow>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var values = part.Split(':');
            if (values.Length != 3
                || !double.TryParse(values[0], CultureInfo.InvariantCulture, out var progress)
                || !double.TryParse(values[1], CultureInfo.InvariantCulture, out var length))
            {
                continue;
            }

            var pairs = values[2].Split(',')
                .Select(v => double.TryParse(v, CultureInfo.InvariantCulture, out var factor) ? factor : 1)
                .ToArray();
            if (pairs.Length == ClassCount * ClassCount)
            {
                rows.Add(new DuelRow(progress, length, pairs));
            }
        }

        return rows.OrderBy(row => row.Progress).ToArray();
    }

    private static MonsterTableRow[] ParseMonsterTable(string text)
    {
        var rows = new List<MonsterTableRow>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var values = part.Split(':');
            if (values.Length == 4
                && double.TryParse(values[0], CultureInfo.InvariantCulture, out var level)
                && double.TryParse(values[1], CultureInfo.InvariantCulture, out var life)
                && double.TryParse(values[2], CultureInfo.InvariantCulture, out var defense)
                && double.TryParse(values[3], CultureInfo.InvariantCulture, out var damage))
            {
                rows.Add(new MonsterTableRow(level, life, defense / 100, damage));
            }
        }

        return rows.OrderBy(row => row.Level).ToArray();
    }

    private sealed record DuelRow(double Progress, double Length, double[] Pairs);

    private sealed record MonsterTableRow(double Level, double Life, double Defense, double Damage);

    private sealed class CurveLifeElement : IElement
    {
        private readonly MuNormalConfiguration _rules;
        private readonly Player _player;
        private readonly IElement _vitality;

        public CurveLifeElement(MuNormalConfiguration rules, Player player, IElement vitality)
        {
            this._rules = rules;
            this._player = player;
            this._vitality = vitality;
            vitality.ValueChanged += (_, _) => this.ValueChanged?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? ValueChanged;

        public float Value => this._player.IsMobaClone ? 0 : (float)GetCurveLife(this._rules, this._vitality.Value);

        public AggregateType AggregateType => AggregateType.AddRaw;
    }
}

/// <summary>
/// The stat points of a character.
/// </summary>
/// <param name="Strength">The strength.</param>
/// <param name="Agility">The agility.</param>
/// <param name="Vitality">The vitality.</param>
/// <param name="Energy">The energy.</param>
/// <param name="Leadership">The leadership.</param>
public readonly record struct StatPoints(double Strength, double Agility, double Vitality, double Energy, double Leadership);
