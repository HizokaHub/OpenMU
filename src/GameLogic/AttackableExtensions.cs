// <copyright file="AttackableExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Attributes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Extensions for <see cref="IAttackable"/>s. Contains the damage calculation.
/// </summary>
public static class AttackableExtensions
{
    private const short ExplosionMagicEffectNumber = 75;   // 0x4B
    private const short StunnedMagicEffectNumber = 61;     // 0x3D

    private static readonly IDictionary<AttributeDefinition, AttributeDefinition> ReductionModifiers =
        new Dictionary<AttributeDefinition, AttributeDefinition>
        {
            { Stats.CurrentMana, Stats.ManaUsageReduction },
            { Stats.CurrentAbility, Stats.AbilityUsageReduction },
        };

    extension(IAttackable attackable)
    {
        /// <summary>
        /// Gets a value indicating whether this instance is a summoned monster.
        /// </summary>
        public bool IsSummonedMonster => attackable is Monster { SummonedBy: not null };
    }

    /// <summary>
    /// Determines whether an attack is blocked because the target or the player attacker is in a safezone.
    /// </summary>
    /// <param name="target">The attack target.</param>
    /// <param name="attacker">The attacker.</param>
    /// <returns><c>true</c>, if the attack is blocked; otherwise, <c>false</c>.</returns>
    public static bool IsAttackBlockedBySafezone(this IAttackable target, IAttacker attacker)
    {
        if (target.IsAtSafezone())
        {
            return true;
        }

        var attackerPlayer = attacker as Player ?? (attacker as IPlayerSurrogate)?.Owner;
        return attackerPlayer?.IsAtSafezone() is true;
    }

    /// <summary>
    /// Calculates the damage using a skill.
    /// </summary>
    /// <param name="attacker">The object that is attacking.</param>
    /// <param name="defender">The object that is defending.</param>
    /// <param name="skill">The skill that is used.</param>
    /// <param name="isCombo">If set to <c>true</c>, the damage gets increased by a combo bonus.</param>
    /// <param name="damageFactor">The damage factor.</param>
    /// <returns>
    /// The hit information.
    /// </returns>
    public static async ValueTask<HitInfo> CalculateDamageAsync(this IAttacker attacker, IAttackable defender, SkillEntry? skill, bool isCombo, double damageFactor = 1.0)
    {
        // MU normal: with its new formulas switched on, players and hunting monsters fight by their own rules.
        if (MuNormal.MuNormalCombat.GetCombatRules(attacker, defender) is { } muNormalRules)
        {
            return CalculateMuNormalDamage(muNormalRules, attacker, defender, skill, isCombo, damageFactor);
        }

        if (!attacker.IsAttackSuccessfulTo(defender))
        {
            return new HitInfo(0, 0, DamageAttributes.Undefined);
        }

        // MOBA: the inner turrets and the nexus are invulnerable until the structures in front of them have fallen.
        if (defender is NPC.Monster shieldedStructure && PlugIns.Moba.MobaStructures.IsStructure(shieldedStructure)
            && PlugIns.Moba.MobaStructureSpawner.IsShielded(shieldedStructure))
        {
            return new HitInfo(0, 0, DamageAttributes.Undefined);
        }

        Player? attackerPlayer = attacker is AttackerSurrogate surrogate ? surrogate.Owner : (attacker is Player player ? player : null);
        bool isPvp = attackerPlayer is not null && defender is Player;
        bool isClassicPvp = isPvp && defender.Attributes[Stats.MaximumShield] == 0;
        bool isClassicPvpDuel = isClassicPvp && attackerPlayer!.DuelRoom?.Opponent == defender;
        var duelDmgDec = isClassicPvpDuel ? 0.6 : 1;

        // MOBA mode: a champion's damage comes from the MOBA skill table (LoL-style base +
        // per-rank), NOT the S6 weapon/stat formula - so class stats don't warp the numbers.
        // Per-class stat scaling is layered back on later, deliberately.
        var isMobaChampionAttacker = attacker is Player { IsMobaClone: true };

        DamageAttributes attributes = DamageAttributes.Undefined;

        // MOBA: the vanilla Luck-driven crit roll is replaced by the blended AGI + item roll
        // further below (see MobaCombatStats.FinalCritChanceOf), so it doesn't double-dip here.
        bool isCriticalHit = !isMobaChampionAttacker && Rand.NextRandomBool(attacker.Attributes[Stats.CriticalDamageChance]);

        // MOBA: hard cap on the "excellent hit" (x1.2) roll so items can't stack it uncapped.
        // F10 (2026-11-29): like the critical hit, every champion rolls the SAME chance and its own chance is an expected value inside the damage factor
        // (MobaF10.ExcellentRatio); the flat bonuses of the excellent hit are off, because the factor can't see them.
        var f10Champion = isMobaChampionAttacker && PlugIns.Moba.MobaF10.Enabled;
        var excellentChance = f10Champion
            ? PlugIns.Moba.MobaF10.ExcellentReference
            : isMobaChampionAttacker
                ? Math.Min(attacker.Attributes[Stats.ExcellentDamageChance], PlugIns.Moba.MobaCombatStats.MaxExcellentHitChance)
                : attacker.Attributes[Stats.ExcellentDamageChance];
        bool isExcellentHit = Rand.NextRandomBool(excellentChance);
        // F10: the Ignore Defense buff and the ignore-defense chance of the pieces live in the offense pool (the flat defense of a champion is a % there).
        bool isIgnoringDefense = !(isMobaChampionAttacker && PlugIns.Moba.MobaF10.Enabled) && Rand.NextRandomBool(attacker.Attributes[Stats.DefenseIgnoreChance]);

        var defense = 0;
        if (isIgnoringDefense)
        {
            attributes |= DamageAttributes.IgnoreDefense;
        }
        else
        {
            if (defender is Player { IsMobaClone: true } mobaFlatDefender)
            {
                // MOBA (2026-11-17, P1): against a champion the flat defense is the one of its level (400 at level 30), whoever attacks. The native
                // defense grew into the thousands with the Agility spent after the level scaling and with the armour, and as a flat subtraction it
                // erased the small hits of the classes that spread their damage (MG, GM, SUM). The real reduction is the % mitigation (MobaDefense).
                // F10 (2026-11-23): the flat defense becomes a percent: the mitigation of the pools already carries it, and a flat subtraction only erased
                // the small hits of the classes that spread their damage (a channel of its own that F10 did not see).
                defense = PlugIns.Moba.MobaF10.Enabled && PlugIns.Moba.MobaF10Ledger.Enabled ? 0 : (int)MobaProgressionDefense(mobaFlatDefender);
            }
            else
            {
                var defenseAttribute = defender.GetDefenseAttribute(attacker);
                defense = (int)((defender.Attributes[defenseAttribute] + defender.Attributes[Stats.GreaterDefenseBonus]) * defender.Attributes[Stats.DefenseDecrement]);
            }

            if (defense < 0)
            {
                defense = 0;
            }
        }

        attacker.GetBaseDmg(skill, out int baseMinDamage, out int baseMaxDamage, out DamageType damageType);

        if (attacker is Player { IsMobaClone: true } mobaChampion)
        {
            if (skill?.Skill is { } mobaSkill)
            {
                var mobaRank = mobaSkill.Number == PlugIns.Moba.MobaPets.EarthshakeSkill ? PlugIns.Moba.MobaPets.EarthshakeRankAt(mobaChampion.MobaLevel) : skill.Level;
                PlugIns.Moba.MobaSkillDamage.GetSkillBaseDamage(mobaChampion, (short)mobaSkill.Number, mobaRank, out baseMinDamage, out baseMaxDamage);
            }
            else
            {
                PlugIns.Moba.MobaSkillDamage.GetBasicAttackDamage(mobaChampion, out baseMinDamage, out baseMaxDamage);
            }
        }

        int dmg;
        if (damageType == DamageType.Physical)
        {
            if (isExcellentHit)
            {
                dmg = (int)((baseMaxDamage * 1.2) + (f10Champion ? 0 : attacker.Attributes[Stats.ExcellentDamageBonus]));
                dmg += f10Champion ? 0 : (int)(attacker.Attributes[Stats.CriticalDamageBonus] + attacker.Attributes[Stats.BerserkerMaxPhysDmgBonus]);
                attributes |= DamageAttributes.Excellent;
            }
            else if (isCriticalHit)
            {
                dmg = baseMaxDamage + (int)(attacker.Attributes[Stats.CriticalDamageBonus] + attacker.Attributes[Stats.BerserkerMaxPhysDmgBonus]);
                attributes |= DamageAttributes.Critical;
            }
            else
            {
                baseMinDamage += f10Champion ? 0 : (int)attacker.Attributes[Stats.BerserkerMinPhysDmgBonus];
                baseMaxDamage += f10Champion ? 0 : (int)attacker.Attributes[Stats.BerserkerMaxPhysDmgBonus];

                if (baseMaxDamage <= baseMinDamage)
                {
                    dmg = baseMinDamage;
                }
                else
                {
                    dmg = Rand.NextInt(baseMinDamage, baseMaxDamage);
                }
            }

            // MOBA (2026-11-17, P2): no double-wield bonus for champions; their damage comes from the skill table.
            if (!isMobaChampionAttacker && attacker.Attributes[Stats.HasDoubleWield] > 0)
            {
                // Double wield => 110% dmg (55% + 55%).
                dmg += dmg;
            }

            dmg = (int)((dmg * duelDmgDec) - defense);
            dmg += (isMobaChampionAttacker && PlugIns.Moba.MobaF10.Enabled) ? 0 : GetMasterSkillTreePhysicalPassiveDamageBonus(attacker, true);

            if (attacker.Attributes[Stats.IsTwoHandedWeaponEquipped] > 0)
            {
                dmg += (int)(dmg * attacker.Attributes[Stats.TwoHandedWeaponDamageIncrease]);
            }

            if (attacker is AttackerSurrogate)
            {
                dmg += (int)attacker.Attributes[Stats.RavenBonusDamage];

                if ((attributes & (DamageAttributes.Excellent | DamageAttributes.Critical)) == DamageAttributes.Undefined)
                {
                    dmg = (int)(dmg / 1.5);
                }
            }
        }
        else
        {
            // Wizardry, Curse, and Fenrir.
            if (isExcellentHit)
            {
                dmg = (int)((baseMaxDamage * duelDmgDec) - defense);
                dmg = (int)((dmg * 1.2) + (f10Champion ? 0 : attacker.Attributes[Stats.ExcellentDamageBonus]));
                attributes |= DamageAttributes.Excellent;
            }
            else if (isCriticalHit)
            {
                dmg = (int)((baseMaxDamage * duelDmgDec) - defense);
                dmg += (int)attacker.Attributes[Stats.CriticalDamageBonus];
                attributes |= DamageAttributes.Critical;
            }
            else
            {
                if (baseMaxDamage <= baseMinDamage)
                {
                    dmg = baseMinDamage;
                }
                else
                {
                    dmg = Rand.NextInt(baseMinDamage, baseMaxDamage);
                }

                dmg = (int)((dmg * duelDmgDec) - defense);
            }
        }

        // F10: the damage of the build is ONE factor (MobaF10.DamageFactor); the side channels below would count the same investment twice.
        var f10Single = isMobaChampionAttacker && PlugIns.Moba.MobaF10.Enabled;
        if (!f10Single && !isMobaChampionAttacker)
        {
            dmg += (int)attacker.Attributes[Stats.GreaterDamageBonus];
        }

        /*Scroll of Wrath/Wizardry and Remedy of Love go here (but for now they don't exist)*/

        if (damageType == DamageType.Wizardry || damageType == DamageType.Curse)
        {
            dmg += f10Single ? 0 : (int)(dmg * attacker.Attributes[Stats.BerserkerProficiencyMultiplier]);
        }
        else if (damageType == DamageType.Physical)
        {
            dmg -= (int)(dmg * attacker.Attributes[Stats.WeaknessPhysDmgDecrement]);
            dmg += f10Single ? 0 : GetMasterSkillTreePhysicalPassiveDamageBonus(attacker, false);
        }
        else
        {
            // nothing to do
        }

        /*Scroll of Battle (crit dmg)/Strengthener (exc dmg) go here (but for now they don't exist)*/

        if (!isPvp && defender.Overrates(attacker))
        {
            dmg = (int)(dmg * 0.3);
        }

        dmg -= (int)(dmg * defender.Attributes[Stats.ArmorDamageDecrease]);

        var attackerLevel = attacker is Player ? attacker.Attributes[Stats.TotalLevel] :
            attacker is AttackerSurrogate ? attackerPlayer!.Attributes![Stats.Level] : attacker.Attributes[Stats.Level];
        var minLevelDmg = isMobaChampionAttacker ? 1 : Math.Max(1, (int)attackerLevel / 10);
        if (dmg < minLevelDmg)
        {
            dmg = minLevelDmg;
        }

        dmg = f10Single ? dmg : (int)(dmg * attacker.Attributes[Stats.AttackDamageIncrease]);
        if (dmg > 1)
        {
            // MOBA (F10): between champions the wings count only as a piece of the defense pools, not also with their native absorption.
            dmg = (int)(dmg * (isMobaChampionAttacker && defender is Player { IsMobaClone: true } wingedDefender
                ? PlugIns.Moba.MobaF10.DamageTakenFromChampions(wingedDefender)
                : defender.Attributes[Stats.DamageReceiveDecrement]));
        }

        if (skill != null)
        {
            var multiplier = attacker.Attributes[Stats.SkillMultiplier];

            if (!isMobaChampionAttacker && skill.EnsureSkillAttributes(attacker.Attributes) is { } skillAttributes)
            {
                dmg += (int)skillAttributes[Stats.SkillFinalDamageBonus];

                var skillMultiplier = skillAttributes[Stats.SkillFinalMultiplier];
                if (skillMultiplier > 0)
                {
                    multiplier = skillMultiplier;

                    // DragonSlasher.
                    if (skill.Skill!.Number == 265 && !isPvp)
                    {
                        multiplier *= 3;
                    }
                }
            }

            // MOBA: the table value is the final base - skip the S6 per-skill multiplier.
            dmg = isMobaChampionAttacker ? (int)(dmg * damageFactor) : (int)(dmg * multiplier * damageFactor);
        }
        else
        {
            // MOBA: the Dinorant of a champion gives only its 6 % (MobaPets), not the x1,3 of MU on basic attacks.
            if (!isMobaChampionAttacker && attacker.Attributes[Stats.IsDinorantEquipped] > 0)
            {
                dmg = (int)(dmg * 1.3);
            }

            // Hits without a skill carry a factor too: the Dark Raven (MobaPets.RavenDamageFactor) and the summoned creatures. 1,0 for everyone else.
            dmg = (int)(dmg * damageFactor);
        }

        float manaToll = 0;
        var soulBarrierManaToll = defender.Attributes[Stats.SoulBarrierManaTollPerHit];
        if (soulBarrierManaToll > 0 && defender.Attributes[Stats.CurrentMana] > soulBarrierManaToll
            && defender is not Player { IsMobaClone: true })
        {
            manaToll = soulBarrierManaToll;
            float soulBarrierReduction = defender.Attributes[Stats.SoulBarrierReceiveDecrement];
            soulBarrierReduction = Math.Clamp(soulBarrierReduction, 0f, 0.9f);
            dmg -= (int)(dmg * soulBarrierReduction);
        }

        dmg += f10Single ? 0 : (int)attacker.Attributes[Stats.FinalDamageBonus];

        if (isPvp && attacker is not AttackerSurrogate)
        {
            dmg += (int)attacker.Attributes[Stats.FinalDamageIncreasePvp];
            dmg += GetMasterSkillTreeMasteryPvpDamageBonus(attacker);

            if (attackerPlayer!.CurrentMiniGame?.Definition.Type == MiniGameType.ChaosCastle)
            {
                // In Chaos Castle PvP damage is halved (except for raven)
                dmg /= 2;
            }
        }

        if (dmg > 0)
        {
            // To-do: Ice arrow magic effect duration is reduced by 1s for every successful hit (dmg >0)
            //        Sleep magic effect is canceled for successful hit (dmg > 0)
            if (isCombo)
            {
                dmg += isMobaChampionAttacker && attacker is Player mobaComboChamp
                    ? PlugIns.Moba.MobaSkillDamage.GetComboBonus(mobaComboChamp)
                    : (int)attacker.Attributes[Stats.ComboBonus];
                attributes |= DamageAttributes.Combo;
            }

            bool isDoubleDamage = Rand.NextRandomBool(attacker.Attributes[Stats.DoubleDamageChance]);
            if (isDoubleDamage)
            {
                dmg *= 2;
                attributes |= DamageAttributes.Double;
            }

            if (isClassicPvp && attackerPlayer!.CurrentMiniGame?.Definition.Type == MiniGameType.ChaosCastle)
            {
                // Further halve damage in Chaos Castle for classic PvP
                dmg /= 2;
            }

            // MOBA: mitigation from the defender's VIT + item blend, minus the casting
            // skill's armour penetration; then a crit roll blending the attacker's invested
            // AGI with its equipped Luck (see MobaCombatStats.FinalCritChanceOf).
            if (isMobaChampionAttacker && attacker is Player mobaAtk && defender is Player { IsMobaClone: true } mobaDefender)
            {
                var mobaCrit = (attributes & DamageAttributes.Critical) == 0
                    && Rand.NextRandomBool(PlugIns.Moba.MobaF10.Enabled ? PlugIns.Moba.MobaF10.CritReference : PlugIns.Moba.MobaCombatStats.FinalCritChanceOf(mobaAtk));
                if (mobaCrit)
                {
                    attributes |= DamageAttributes.Critical;
                }

                // The crit multiplies before the per-hit cap and the burst brake (it used to run after the cap).
                dmg = PlugIns.Moba.MobaDefense.Apply(dmg, mobaDefender, (short)(skill?.Skill?.Number ?? 0), mobaCrit ? PlugIns.Moba.MobaBuffPower.CritMultiplierOf(mobaAtk) : 1.0, mobaAtk);
            }
        }

        // MOBA: lane creeps against lane creeps hit several times harder (2026-10-17): the waves piled up in the middle of the map (51 red creeps in one lane)
        // because the minions hardly hurt each other. Jungle monsters and structures are not lane creeps (they have no team / are structures).
        if (attacker is NPC.Monster creepAttacker && defender is NPC.Monster creepDefender
            && PlugIns.Moba.MobaTeams.GetTeam(creepAttacker) != PlugIns.Moba.MobaTeam.None && PlugIns.Moba.MobaTeams.GetTeam(creepDefender) != PlugIns.Moba.MobaTeam.None
            && !PlugIns.Moba.MobaStructures.IsStructure(creepAttacker) && !PlugIns.Moba.MobaStructures.IsStructure(creepDefender))
        {
            dmg = (int)Math.Min(int.MaxValue, dmg * (long)PlugIns.Moba.MobaWaveSpawner.CreepVsCreepDamageFactor);
        }

        // MOBA: a lane creep hits a turret or the nexus for a fixed share of its life (2026-10-18, the creeps hardly scratched the turrets): a
        // whole wave that nobody stops takes a turret down in about four minutes. The nexus is shielded until a lane has fallen anyway.
        if (attacker is NPC.Monster siegeCreep && defender is NPC.Monster siegeTarget
            && PlugIns.Moba.MobaTeams.GetTeam(siegeCreep) != PlugIns.Moba.MobaTeam.None && !PlugIns.Moba.MobaStructures.IsStructure(siegeCreep)
            && PlugIns.Moba.MobaStructures.IsStructure(siegeTarget))
        {
            var siegeFraction = PlugIns.Moba.MobaStructures.GetStructureType(siegeTarget) == PlugIns.Moba.MobaStructureType.Nexus
                ? PlugIns.Moba.MobaWaveSpawner.CreepVsNexusHealthFraction
                : PlugIns.Moba.MobaWaveSpawner.CreepVsTurretHealthFraction;
            dmg = Math.Max(dmg, (int)(siegeTarget.Attributes[Stats.MaximumHealth] * siegeFraction));
        }

        if (isMobaChampionAttacker && attacker is Player mobaSieger && defender is NPC.Monster structure && PlugIns.Moba.MobaStructures.IsStructure(structure))
        {
            var before = dmg;
            dmg = PlugIns.Moba.MobaStructures.NormalizeChampionDamage(mobaSieger, dmg);
            PlugIns.Moba.MobaStructures.NoteChampionHit(structure, mobaSieger, before, dmg);
        }

        // MOBA: the golden monsters of the invasion hit for a share of the life of the champion (and kill minions in one blow).
        if (attacker is NPC.Monster goldenAttacker && PlugIns.Moba.MobaGolden.TryGetHitDamage(goldenAttacker, defender, damageFactor, out var goldenDamage))
        {
            dmg = goldenDamage;
        }

        return defender.GetHitInfo((uint)dmg, attributes, attacker, (uint)manaToll);
    }

    /// <summary>
    /// Gets the hit information, calculates which part of the damage damages the shield and which the health.
    /// </summary>
    /// <param name="defender">The defender.</param>
    /// <param name="damage">The damage.</param>
    /// <param name="attributes">The attributes.</param>
    /// <param name="attacker">The attacker.</param>
    /// <param name="manaToll">The mana reduction amount that is traded for damage (e.g. from Soul Barrier).</param>
    /// <returns>The calculated hit info.</returns>
    public static HitInfo GetHitInfo(this IAttackable defender, uint damage, DamageAttributes attributes, IAttacker attacker, uint manaToll = 0)
    {
        var mobaAttacker = attacker as Player is { IsMobaClone: true } champion ? champion : null;
        var shieldBypass = Rand.NextRandomBool(attacker.Attributes[Stats.ShieldBypassChance] + (mobaAttacker is null ? 0 : PlugIns.Moba.MobaItemTraits.SdBypassOf(mobaAttacker)));
        if (shieldBypass || defender.Attributes[Stats.CurrentShield] < 1)
        {
            return new HitInfo(damage, 0, attributes, manaToll);
        }

        var shieldRatio = 0.90;
        shieldRatio -= attacker.Attributes[Stats.ShieldDecreaseRateIncrease];
        shieldRatio += defender.Attributes[Stats.ShieldRateIncrease];
        if (mobaAttacker is not null)
        {
            shieldRatio -= PlugIns.Moba.MobaItemTraits.SdPierceOf(mobaAttacker);
        }

        if (defender is Player { IsMobaClone: true } mobaDefender)
        {
            shieldRatio += PlugIns.Moba.MobaItemTraits.SdGuardOf(mobaDefender);
        }

        shieldRatio = Math.Max(0, shieldRatio);
        shieldRatio = Math.Min(1, shieldRatio);
        return new HitInfo((uint)(damage * (1 - shieldRatio)), (uint)(damage * shieldRatio), attributes, manaToll);
    }

    /// <summary>
    /// Applies the magic effect of the player's skill to the target.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="attacker">The attacker.</param>
    /// <param name="skillEntry">The skill entry.</param>
    /// <param name="hitInfo">The hit information.</param>
    public static async ValueTask ApplyMagicEffectAsync(this IAttackable target, IAttacker attacker, SkillEntry skillEntry, HitInfo? hitInfo = null)
    {
        // Curses don't stick to an ally either; buffs do.
        // (The curses of the summoner are defined as buffs, so they're told apart by their effect.)
        var isHarmful = skillEntry.Skill?.SkillType is not (SkillType.Buff or SkillType.Regeneration)
            || skillEntry.Skill.MagicEffectDef?.Number is MuNormal.MuNormalBuffs.Sleep or MuNormal.MuNormalBuffs.Weakness
                or MuNormal.MuNormalBuffs.WeaknessSummoner or MuNormal.MuNormalBuffs.Innovation;
        if (isHarmful && attacker is Player caster && MuNormal.MuNormalPvp.IsSparedAlly(caster, target))
        {
            return;
        }

        if (skillEntry.PowerUps is null && attacker is Player player)
        {
            player.CreateMagicEffectPowerUp(skillEntry);
        }

        float chance = target is Player ? skillEntry.PowerUpChancePvp!.Value : skillEntry.PowerUpChance!.Value;
        chance = MuNormal.MuNormalBuffs.GetChance(attacker, skillEntry.Skill!.MagicEffectDef!.Number, chance);
        if (!Rand.NextRandomBool(chance))
        {
            return;
        }

        var duration = target is Player ? skillEntry.PowerUpDurationPvp! : skillEntry.PowerUpDuration!;
        var powerUps = target is Player ? skillEntry.PowerUpsPvp! : skillEntry.PowerUps!;
        if (!MuNormal.MuNormalBuffs.Prepare(attacker, target, skillEntry.Skill!.MagicEffectDef!.Number, ref duration, ref powerUps))
        {
            return;
        }

        await target.ApplyMagicEffectAsync(attacker, skillEntry.Skill!.MagicEffectDef!, duration, hitInfo, powerUps).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies the regeneration of the player's skill to the target.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="player">The player.</param>
    /// <param name="skillEntry">The skill entry.</param>
    public static async ValueTask ApplyRegenerationAsync(this IAttackable target, Player player, SkillEntry skillEntry)
    {
        if (player.Attributes is null)
        {
            return;
        }

        skillEntry.ThrowNotInitializedProperty(skillEntry.Skill is null, nameof(skillEntry.Skill));

        var skill = skillEntry.Skill;
        foreach (var powerUpDefinition in skill.MagicEffectDef?.PowerUpDefinitions ?? Enumerable.Empty<PowerUpDefinition>())
        {
            var regeneration = Stats.IntervalRegenerationAttributes.FirstOrDefault(r => r.CurrentAttribute == powerUpDefinition.TargetAttribute);
            if (regeneration != null)
            {
                var regenerationValue = player.Attributes.CreateElement(powerUpDefinition);
                var value = regenerationValue.Value + (skillEntry.Level == 0 ? 0 : regenerationValue.Value * skillEntry.CalculateValue() / 100);
                if (regeneration.CurrentAttribute == Stats.CurrentHealth && skill.Number == MuNormal.MuNormalBuffs.HealSkill && MuNormal.MuNormalBuffs.GetRules(player) is { } rules)
                {
                    // MU normal with the new formulas: a share of the maximum life of the target, once in two seconds.
                    value = MuNormal.MuNormalBuffs.TryTakeHeal(target)
                        ? (float)(target.Attributes[Stats.MaximumHealth] * MuNormal.MuNormalBuffs.GetHealShare(rules, player.Attributes[Stats.TotalEnergy])
                            * (target is Player healed && MuNormal.MuNormalCombat.IsFightingPlayer(healed) ? rules.PlayerFightHealFactor : 1))
                        : 0;
                }
                else if (regeneration.CurrentAttribute == Stats.CurrentHealth && player.IsMobaClone && skill.Number == PlugIns.Moba.MobaBuffPower.HealSkill)
                {
                    // MOBA: Heal gives back a share of the MAXIMUM life of the target (15 % at rank 1, 30 % at rank 5), not energy / 5.
                    value = (float)PlugIns.Moba.MobaItemTraits.ScaleHealing(target, target.Attributes[Stats.MaximumHealth] * PlugIns.Moba.MobaBuffPower.HealShare(skillEntry.Level) * PlugIns.Moba.MobaArchetype.HealPowerFactorOf(player));
                }
                else if (regeneration.CurrentAttribute == Stats.CurrentHealth)
                {
                    value = (float)PlugIns.Moba.MobaItemTraits.ScaleHealing(target, value * PlugIns.Moba.MobaArchetype.HealPowerFactorOf(player));
                }
                else if (regeneration.CurrentAttribute == Stats.CurrentShield && player.IsMobaClone && skill.Number == PlugIns.Moba.MobaBuffPower.RecoverySkill)
                {
                    // MOBA: Recovery gives back a share of the MAXIMUM shield of the target (50 % at rank 1, 80 % at rank 5), not level + energy / 4.
                    value = (float)(target.Attributes[Stats.MaximumShield] * PlugIns.Moba.MobaBuffPower.RecoveryShareForRank(skillEntry.Level));
                }

                target.Attributes[regeneration.CurrentAttribute] = Math.Min(
                    target.Attributes[regeneration.CurrentAttribute] + value,
                    target.Attributes[regeneration.MaximumAttribute]);
            }
            else
            {
                player.Logger.LogWarning(
                    $"Regeneration skill {skill.Name} is configured to regenerate a non-regeneration-able target attribute {powerUpDefinition.TargetAttribute}.");
            }
        }
    }

    /// <summary>
    /// Applies the elemental effects of a player's skill to the target.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="attacker">The attacker.</param>
    /// <param name="skillEntry">The skill entry.</param>
    /// <param name="hitInfo">The hit information.</param>
    /// <returns>The success of the appliance.</returns>
    public static async ValueTask<bool> TryApplyElementalEffectsAsync(this IAttackable target, IAttacker attacker, SkillEntry skillEntry, HitInfo? hitInfo = null)
    {
        if (!target.IsAlive || (attacker is Player caster && MuNormal.MuNormalPvp.IsSparedAlly(caster, target)))
        {
            return false;
        }

        skillEntry.ThrowNotInitializedProperty(skillEntry.Skill is null, nameof(skillEntry.Skill));
        var modifier = skillEntry.Skill.ElementalModifierTarget;
        var skipModifier = skillEntry.Skill.SkipElementalModifier;

        if (modifier is not null && !skipModifier)
        {
            var resistance = target.Attributes[modifier];
            if (resistance >= 255 || !Rand.NextRandomBool(1 / (resistance + 1)))
            {
                return false;
            }
        }

        var applied = false;

        if (skillEntry.Skill.MagicEffectDef is { } effectDefinition
            && !target.MagicEffectList.ActiveEffects.ContainsKey(effectDefinition.Number))
        {
            // power-up is the wrong term here... it's more like a power-down ;-)
            await target.ApplyMagicEffectAsync(attacker, skillEntry, hitInfo).ConfigureAwait(false);
            applied = true;
        }

        if (modifier == Stats.LightningResistance && !skipModifier)
        {
            await target.MoveRandomlyAsync().ConfigureAwait(false);
            applied = true;
        }

        return applied;
    }

    /// <summary>
    /// Applies the elemental effects of a monster's skill to the target.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="attacker">The attacker.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="powerUps">The power ups.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="hitInfo">The hit information.</param>
    /// <returns>The success of the appliance.</returns>
    public static async ValueTask<bool> TryApplyElementalEffectsAsync(this IAttackable target, IAttacker attacker, Skill skill, IReadOnlyCollection<(AttributeDefinition Target, IElement Boost)> powerUps, IElement? duration, HitInfo? hitInfo)
    {
        if (!target.IsAlive)
        {
            return false;
        }

        var modifier = skill.ElementalModifierTarget;
        if (modifier is null)
        {
            return false;
        }

        var resistance = target.Attributes[modifier];
        if (resistance >= 255 || !Rand.NextRandomBool(1 / (resistance + 1)))
        {
            return false;
        }

        var applied = false;

        if (skill.MagicEffectDef is { } effectDefinition
            && !target.MagicEffectList.ActiveEffects.ContainsKey(effectDefinition.Number)
            && duration is not null
            && powerUps.Count > 0)
        {
            // power-up is the wrong term here... it's more like a power-down ;-)
            await target.ApplyMagicEffectAsync(attacker, effectDefinition, duration, hitInfo, [.. powerUps]).ConfigureAwait(false);
            applied = true;
        }

        if (modifier == Stats.LightningResistance)
        {
            await target.MoveRandomlyAsync().ConfigureAwait(false);
            applied = true;
        }

        return applied;
    }

    /// <summary>
    /// Applies the ammunition consumption.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="hitInfo">The hit information.</param>
    public static void ApplyAmmunitionConsumption(this IAttacker attacker, HitInfo hitInfo)
    {
        if (!hitInfo.Attributes.HasFlag(DamageAttributes.Reflected) && attacker.Attributes[Stats.AmmunitionConsumptionRate] > 0.0)
        {
            // Every hit needs ammo, missed or not
            if (attacker.Attributes[Stats.AmmunitionAmount] < attacker.Attributes[Stats.AmmunitionConsumptionRate])
            {
                return;
            }

            attacker.Attributes[Stats.AmmunitionAmount] -= attacker.Attributes[Stats.AmmunitionConsumptionRate];
        }
    }

    /// <summary>
    /// Checks if the target can be attacked by the player, based on the target restrictions of the skill.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="player">The player.</param>
    /// <param name="skill">The skill.</param>
    /// <returns><c>True</c>, if the target can be attacked; Otherwise, <c>false</c>.</returns>
    public static bool CheckSkillTargetRestrictions(this IAttackable target, Player player, Skill skill)
    {
        var result = true;
        if (skill.TargetRestriction == SkillTargetRestriction.Self && target != player)
        {
            player.Logger.LogWarning($"Player '{player.Name}' tried to perform Skill '{skill.Name}' on target '{target}', but the skill is restricted to himself.");
            result = false;
        }
        else if (skill.TargetRestriction == SkillTargetRestriction.Party && target != player && target is IPartyMember partyMember && (player.Party is null || !player.Party.PartyList.Contains(partyMember)))
        {
            player.Logger.LogWarning($"Player '{player.Name}' tried to perform Skill '{skill.Name}' on target '{target}', but the skill is restricted to his party.");
            result = false;
        }
        else if (skill.TargetRestriction == SkillTargetRestriction.Player && target is not Player && target is Monster { SummonedBy: null })
        {
            player.Logger.LogWarning($"Player '{player.Name}' tried to perform Skill '{skill.Name}' on target '{target}', but the skill is restricted to players.");
            result = false;
        }
        else
        {
            // everything fine
        }

        return result;
    }

    /// <summary>Moves the target randomly.</summary>
    /// <param name="target">The target.</param>
    public static async ValueTask MoveRandomlyAsync(this IAttackable target)
    {
        if (target is IMovable movable && target.CurrentMap is { } map)
        {
            var terrain = map.Terrain;
            var newX = target.Position.X + Rand.NextInt(-1, 2);
            var newY = target.Position.Y + Rand.NextInt(-1, 2);
            var isNewXAllowed = newX is >= byte.MinValue and <= byte.MaxValue;
            var isNewYAllowed = newY is >= byte.MinValue and <= byte.MaxValue;
            if (isNewXAllowed && isNewYAllowed && terrain.AIgrid[newX, newY] == 1)
            {
                await movable.MoveAsync(new Point((byte)newX, (byte)newY)).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Gets the required value of the <see cref="AttributeRequirement"/>.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="attributeRequirement">The attribute requirement, e.g. of a skill.</param>
    /// <param name="skillEntry">The skill entry, if there is one.</param>
    /// <returns>The required value.</returns>
    public static int GetRequiredValue(this IAttacker attacker, AttributeRequirement attributeRequirement, SkillEntry? skillEntry = null)
    {
        var modifier = 1.0f;
        if (ReductionModifiers.TryGetValue(
                attributeRequirement.Attribute ?? throw Error.NotInitializedProperty(attributeRequirement, nameof(attributeRequirement.Attribute)),
                out var reductionAttribute))
        {
            modifier -= attacker.Attributes[reductionAttribute];
        }

        var extraCost = 0;
        if (attributeRequirement.Attribute == Stats.CurrentMana)
        {
            if (skillEntry?.Level > 0)
            {
                extraCost += (int)(attributeRequirement.MinimumValue * MasterSkillExtensions.CalculateManaRateValue(skillEntry.Level));
            }

            if (skillEntry?.EnsureSkillAttributes(attacker.Attributes) is { } skillAttributes)
            {
                extraCost += (int)skillAttributes[Stats.SkillExtraManaCost];
            }
        }

        return (int)((attributeRequirement.MinimumValue + extraCost) * modifier);
    }

    /// <summary>
    /// Calculates the base experience for a killed target object.
    /// </summary>
    /// <param name="killedObject">The killed target object.</param>
    /// <param name="killerLevel">The level of the killer.</param>
    /// <returns>The calculated base experience.</returns>
    public static double CalculateBaseExperience(this IAttackable killedObject, float killerLevel)
    {
        if (killedObject.IsSummonedMonster)
        {
            // Summoned monsters should not yield experience.
            return 0;
        }

        var targetLevel = killedObject.Attributes[Stats.Level];
        var tempExperience = (targetLevel + 25) * targetLevel / 3.0;

        if (killerLevel > targetLevel + 10)
        {
            tempExperience *= (targetLevel + 10) / killerLevel;
        }

        if (killedObject.Attributes[Stats.Level] >= 65)
        {
            tempExperience += (targetLevel - 64) * (targetLevel / 4);
        }

        return Math.Max(tempExperience, 0) * 1.25;
    }

    /// <summary>
    /// Applies the mace mastery stun effect to the specified attackable.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="attackable">The attackable.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public static async ValueTask ApplyMaceMasteryStunEffectAsync(this Player attacker, IAttackable attackable)
    {
        var stunEffectDefinition = attacker.GameContext.Configuration.MagicEffects.First(m => m.Number == StunnedMagicEffectNumber);
        var powerUp = attackable.Attributes.CreateElement(stunEffectDefinition.PowerUpDefinitions.First(pu => pu.TargetAttribute == Stats.IsStunned));
        var magicEffect = new MagicEffect(TimeSpan.FromSeconds(2), stunEffectDefinition, [new MagicEffect.ElementWithTarget(powerUp, Stats.IsStunned)]);
        await attackable.MagicEffectList.AddEffectAsync(magicEffect).ConfigureAwait(false);
    }

    /// <summary>
    /// Ensures the skill attributes of the specified skill entry are set up.
    /// </summary>
    /// <param name="skillEntry">The skill entry.</param>
    /// <param name="attackerSystem">The attacker's attribute system.</param>
    /// <returns>The skill attributes.</returns>
    public static IAttributeSystem? EnsureSkillAttributes(this SkillEntry skillEntry, IAttributeSystem attackerSystem)
    {
        var skillAttributes = skillEntry.Attributes;
        if (skillAttributes is not null)
        {
            return skillAttributes;
        }

        if (skillEntry.Skill is not { } skill)
        {
            return skillAttributes;
        }

        var baseSkills = new List<Skill> { skill };
        baseSkills.AddRange(skillEntry.Skill.GetBaseSkills());

        if (baseSkills.All(s => s.AttributeRelationships.Count == 0))
        {
            return skillAttributes;
        }

        skillAttributes = skillEntry.Attributes = new AttributeSystem([], [], []);
        var levelElement = new SimpleElement(skillEntry.Level, AggregateType.AddRaw);
        skillEntry.PropertyChanged += (_, _) => levelElement.Value = skillEntry.Level;
        skillAttributes.AddElement(levelElement, Stats.SkillLevel);
        foreach (var relationship in baseSkills.SelectMany(s => s.AttributeRelationships))
        {
            skillAttributes.AddAttributeRelationship(relationship, attackerSystem, relationship.AggregateType);
        }

        return skillAttributes;
    }

    /// <summary>
    /// Gets the total effective defense rate for PvM (Player versus Monster) encounters.
    /// </summary>
    /// <param name="defender">The defender.</param>
    /// <returns>The defense rate.</returns>
    public static float GetDefenseRatePvm(this IAttackable defender)
    {
        return defender.Attributes[Stats.DefenseRatePvm] + defender.Attributes[Stats.IncreaseBlockBonus];
    }

    private static bool IsAttackSuccessfulTo(this IAttacker attacker, IAttackable defender)
    {
        // MOBA mode: a champion's attacks / skills always land (no MU dodge roll). With the
        // flat AGI 2000 clone stats the PvP hit chance would otherwise sit at the 3% floor.
        if (attacker is Player { IsMobaClone: true })
        {
            return true;
        }

        // Lane creeps / structures / jungle monsters never miss a champion either: against the clone's defense rate (AGI-based)
        // 94 % of creep swings missed in the first 3-lane game, so creeps were harmless.
        if (attacker is NPC.Monster && defender is Player { IsMobaClone: true })
        {
            return true;
        }

        // Lane creeps never miss a turret or the nexus either (see the damage share in CalculateDamage).
        if (attacker is NPC.Monster siegeLane && defender is NPC.Monster siegeStructure
            && PlugIns.Moba.MobaTeams.GetTeam(siegeLane) != PlugIns.Moba.MobaTeam.None && !PlugIns.Moba.MobaStructures.IsStructure(siegeLane)
            && PlugIns.Moba.MobaStructures.IsStructure(siegeStructure))
        {
            return true;
        }

        // Lane creeps never miss each other either (see the damage factor in CalculateDamage).
        if (attacker is NPC.Monster lane && defender is NPC.Monster otherLane
            && PlugIns.Moba.MobaTeams.GetTeam(lane) != PlugIns.Moba.MobaTeam.None && PlugIns.Moba.MobaTeams.GetTeam(otherLane) != PlugIns.Moba.MobaTeam.None
            && !PlugIns.Moba.MobaStructures.IsStructure(lane) && !PlugIns.Moba.MobaStructures.IsStructure(otherLane))
        {
            return true;
        }

        var hitChance = attacker.GetHitChanceTo(defender);
        return Rand.NextRandomBool(hitChance);
    }

    private static float GetHitChanceTo(this IAttacker attacker, IAttackable defender)
    {
        float defenseRate;
        float attackRate;
        if (defender is Player && attacker is Player)
        {
            defenseRate = defender.Attributes[Stats.DefenseRatePvp];
            attackRate = attacker.Attributes[Stats.AttackRatePvp];
        }
        else
        {
            defenseRate = defender.GetDefenseRatePvm();
            attackRate = attacker.Attributes[Stats.AttackRatePvm];
        }

        float hitChance = 0.03f;
        if (defenseRate < attackRate)
        {
            hitChance = 1.0f - (defenseRate / attackRate);
        }

        return hitChance;
    }

    private static HitInfo CalculateMuNormalDamage(MuNormal.MuNormalConfiguration rules, IAttacker attacker, IAttackable defender, SkillEntry? skill, bool isCombo, double damageFactor)
    {
        if (attacker is NPC.Monster attackingMonster)
        {
            MuNormal.MuNormalCombat.EnsureMonsterLife(rules, attackingMonster);
        }

        if (defender is NPC.Monster defendingMonster)
        {
            MuNormal.MuNormalCombat.EnsureMonsterLife(rules, defendingMonster);
        }

        var raven = attacker as AttackerSurrogate;
        var attackerPlayer = attacker as Player ?? raven?.Owner;
        var defenderPlayer = defender as Player;
        var attributes = DamageAttributes.Undefined;
        if (attackerPlayer is not null && defenderPlayer is not null)
        {
            MuNormal.MuNormalCombat.NotePlayerFight(attackerPlayer, defenderPlayer);
        }

        double hitChance = attackerPlayer is null ? rules.MonsterHitChance : MuNormal.MuNormalCombat.GetPlayerHitChance(rules, attackerPlayer.Attributes![Stats.TotalAgility]);
        if (defenderPlayer is not null)
        {
            var dodge = MuNormal.MuNormalCombat.GetDodgeChance(rules, defenderPlayer.Attributes![Stats.TotalAgility]);
            hitChance *= 1 - (dodge * (1 + MuNormal.MuNormalBuffs.ValueOn(defender, MuNormal.MuNormalBuffs.IncreaseBlock)));
        }

        if (!Rand.NextRandomBool(hitChance))
        {
            return new HitInfo(0, 0, DamageAttributes.Undefined);
        }

        double damage;
        if (attackerPlayer is null)
        {
            damage = attacker is NPC.Monster hitter ? MuNormal.MuNormalCombat.GetMonsterValues(rules, hitter).Damage * (hitter.MuNormalBossDamage > 0 ? hitter.MuNormalBossDamage : 1) : 0;
            damage *= Rand.NextInt(85, 116) / 100.0;
        }
        else
        {
            var stats = attackerPlayer.Attributes!;
            var classNumber = attackerPlayer.SelectedCharacter!.CharacterClass!.Number;
            // A Magic Gladiator is of strength or of energy: the skill decides the stat and the weapon which counts.
            bool? isSpell = classNumber / 4 == 3 ? skill?.Skill?.DamageType == DamageType.Wizardry : null;
            damage = MuNormal.MuNormalCombat.GetStatDamage(
                rules,
                classNumber,
                new MuNormal.StatPoints(stats[Stats.TotalStrength], stats[Stats.TotalAgility], stats[Stats.TotalVitality], stats[Stats.TotalEnergy], stats[Stats.TotalLeadership]),
                isSpell);
            damage *= 1 + MuNormal.MuNormalCombat.GetWeaponQuality(rules, attackerPlayer, isSpell);
            if (isSpell is { } forSpell && MuNormal.MuNormalCombat.HasWeaponFor(attackerPlayer, forSpell))
            {
                damage *= rules.MagicGladiatorWeaponFactor;
            }

            if (raven is null)
            {
                // Skills with several hits do the damage of one skill, split over the hits.
                damage *= MuNormal.MuNormalCombat.GetSkillFactor(rules, skill) / Math.Max(1, (int)(skill?.Skill?.NumberOfHitsPerAttack ?? 1));
            }
            damage = raven is null
                ? damage * MuNormal.MuNormalCombat.GetOwnDamageShare(rules, classNumber, stats[Stats.IsHorseEquipped] > 0)
                : MuNormal.MuNormalCombat.GetRavenDamage(rules, damage, Pet.RavenCommandManager.GetAttackDelay(raven.Attributes[Stats.AttackSpeed]));

            var criticalBonus = 1 + MuNormal.MuNormalBuffs.ValueOn(attackerPlayer, MuNormal.MuNormalBuffs.CriticalDamage);
            if (Rand.NextRandomBool(attacker.Attributes[Stats.ExcellentDamageChance]))
            {
                damage *= 1.2 * criticalBonus;
                attributes |= DamageAttributes.Excellent;
            }
            else if (Rand.NextRandomBool(attacker.Attributes[Stats.CriticalDamageChance]))
            {
                damage *= 1.1 * criticalBonus;
                attributes |= DamageAttributes.Critical;
            }
            else
            {
                damage *= Rand.NextInt(90, 101) / 100.0;
            }
        }

        // Buffs and curses on the attacker.
        if (attacker is IAttackable weakened)
        {
            damage *= 1 - Math.Max(
                MuNormal.MuNormalBuffs.ValueOn(weakened, MuNormal.MuNormalBuffs.WeaknessSummoner),
                MuNormal.MuNormalBuffs.ValueOn(weakened, MuNormal.MuNormalBuffs.Weakness));
        }

        if (attackerPlayer is not null)
        {
            var classNumber = attackerPlayer.SelectedCharacter!.CharacterClass!.Number;
            damage *= 1 + MuNormal.MuNormalBuffs.ValueOn(attackerPlayer, MuNormal.MuNormalBuffs.GreaterDamage);
            damage *= 1 + MuNormal.MuNormalBuffs.ValueOn(attackerPlayer, MuNormal.MuNormalBuffs.Berserker);
            damage *= 1 + MuNormal.MuNormalBuffs.GetGladiatorAura(attackerPlayer);
            if (classNumber / 4 == 0)
            {
                damage *= 1 + MuNormal.MuNormalBuffs.ValueOn(attackerPlayer, MuNormal.MuNormalBuffs.Expansion);
            }

            // The buff of the Balrog.
            if (MuNormal.MuNormalBossVault.Of(attackerPlayer.GameContext).GetDamageBuffSeconds(attackerPlayer.Name) > 0)
            {
                damage *= 1.1;
            }

        }

        // The buff of the Hydra, against monsters and players.
        if (defenderPlayer is not null)
        {
            damage *= MuNormal.MuNormalBossVault.Of(defenderPlayer.GameContext).GetDamageTakenFactor(defenderPlayer.Name);
        }

        if (attackerPlayer is not null && defenderPlayer is not null)
        {
            damage *= rules.PlayerDamageFactor * MuNormal.MuNormalCombat.GetDuelFactor(
                rules,
                (byte)attackerPlayer.SelectedCharacter!.CharacterClass!.Number,
                (byte)defenderPlayer.SelectedCharacter!.CharacterClass!.Number,
                (attackerPlayer.Attributes![Stats.Resets] * 400) + attackerPlayer.Attributes[Stats.Level],
                (defenderPlayer.Attributes![Stats.Resets] * 400) + defenderPlayer.Attributes[Stats.Level],
                (MuNormal.MuNormalCombat.GetGearShare(attackerPlayer) + MuNormal.MuNormalCombat.GetGearShare(defenderPlayer)) / 2);
            if (attackerPlayer.SelectedCharacter!.CharacterClass!.Number / 4 == 5)
            {
                damage *= rules.SummonerDuelFactor;
            }
        }

        double defense = 0;
        if (defenderPlayer is not null)
        {
            defense = MuNormal.MuNormalCombat.GetPlayerDefense(rules, defenderPlayer.Attributes![Stats.TotalAgility], MuNormal.MuNormalCombat.GetArmorQuality(rules, defenderPlayer));
        }
        else if (defender is NPC.Monster target)
        {
            defense = MuNormal.MuNormalCombat.GetMonsterValues(rules, target).Defense;
        }

        defense *= MuNormal.MuNormalCombo.GetDefenseFactor(defender);

        // Wizards and summoners: the strength ignores a part of the defense.
        if (attackerPlayer?.SelectedCharacter?.CharacterClass?.Number / 4 is 0 or 5)
        {
            defense *= 1 - (rules.StrengthDefenseIgnoreMaximum * MuNormal.MuNormalCombat.Curve(rules, attackerPlayer!.Attributes![Stats.TotalStrength]));
        }

        if (MuNormal.MuNormalCombo.IgnoresDefense(skill, isCombo) || Rand.NextRandomBool(attacker.Attributes[Stats.DefenseIgnoreChance]))
        {
            defense = 0;
            attributes |= DamageAttributes.IgnoreDefense;
        }

        // Defense, wings, pets and item options together never take away more than the maximum of the design.
        var remaining = 1 - Math.Clamp(defense, 0, 1);
        remaining *= 1 - defender.Attributes[Stats.ArmorDamageDecrease];
        if (defenderPlayer is not null)
        {
            remaining *= defender.Attributes[Stats.DamageReceiveDecrement] * MuNormal.MuNormalPets.GetReceiveFactor(rules, defenderPlayer);
        }

        damage *= Math.Max(remaining, 1 - rules.MaximumDamageReduction);

        // Buffs are not part of that maximum.
        damage /= 1 + MuNormal.MuNormalBuffs.ValueOn(defender, MuNormal.MuNormalBuffs.GreaterDefense);
        damage *= 1 + MuNormal.MuNormalBuffs.ValueOn(defender, MuNormal.MuNormalBuffs.Innovation);
        if (attackerPlayer is not null)
        {
            damage *= attackerPlayer.Attributes![Stats.AttackDamageIncrease] * MuNormal.MuNormalPets.GetDamageFactor(rules, attackerPlayer) * damageFactor;
        }

        if (isCombo)
        {
            damage *= rules.ComboDamageFactor;
            attributes |= DamageAttributes.Combo;
        }

        if (Rand.NextRandomBool(attacker.Attributes[Stats.DoubleDamageChance]))
        {
            damage *= 2;
            attributes |= DamageAttributes.Double;
        }

        float manaToll = 0;
        var soulBarrierManaToll = defender.Attributes[Stats.SoulBarrierManaTollPerHit];
        if (soulBarrierManaToll > 0 && defender.Attributes[Stats.CurrentMana] > soulBarrierManaToll)
        {
            manaToll = soulBarrierManaToll;
            damage *= 1 - Math.Clamp(defender.Attributes[Stats.SoulBarrierReceiveDecrement], 0f, 0.9f);
        }

        if (attackerPlayer is not null && defenderPlayer is not null && attackerPlayer.CurrentMiniGame?.Definition.Type == MiniGameType.ChaosCastle)
        {
            damage /= 2;
        }

        if (attackerPlayer is not null && raven is null && isCombo)
        {
            MuNormal.MuNormalCombo.AfterFinisher(attackerPlayer, defender, skill, damage);
        }

        return defender.GetHitInfo((uint)Math.Clamp(damage, 1, int.MaxValue), attributes, attacker, (uint)manaToll);
    }

    private static float MobaProgressionDefense(Player champion)
        => PlugIns.Moba.MobaProgression.DefenseAt(Math.Clamp(champion.MobaLevel <= 0 ? 1 : champion.MobaLevel, 1, PlugIns.Moba.MobaLevels.MaxLevel));

    private static AttributeDefinition GetDefenseAttribute(this IAttackable defender, IAttacker attacker)
    {
        if (attacker is Player or AttackerSurrogate && defender is Player)
        {
            return Stats.DefensePvp;
        }

        return Stats.DefensePvm;
    }

    private static bool Overrates(this IAttackable defender, IAttacker attacker)
    {
        return defender.GetDefenseRatePvm() > attacker.Attributes[Stats.AttackRatePvm];
    }

    private static int GetDamage(this SkillEntry skillEntry, IAttacker attacker)
    {
        skillEntry.ThrowNotInitializedProperty(skillEntry.Skill is null, nameof(skillEntry.Skill));
        var skill = skillEntry.Skill;

        var result = skill.AttackDamage;
        if (attacker is Player { } player && skill.MasterDefinition is { } masterDefinition)
        {
            if (masterDefinition.TargetAttribute is null)
            {
                result += (int)skillEntry.CalculateValue();
            }

            foreach (var masterSkill in skill.GetBaseSkills(true))
            {
                if (masterSkill.MasterDefinition!.TargetAttribute is null
                    && player.SkillList!.GetSkill((ushort)masterSkill.Number) is { } masterSkillEntry)
                {
                    result += (int)masterSkillEntry.CalculateValue();
                }
            }
        }

        return result;
    }

    private static void GetSkillDmg(this IAttacker attacker, SkillEntry? skillEntry, out int skillMinimumDamage, out int skillMaximumDamage, out DamageType damageType, out bool isSummonerSkill)
    {
        skillMinimumDamage = 0;
        skillMaximumDamage = 0;
        var attackerStats = attacker.Attributes;
        damageType = DamageType.Physical;
        isSummonerSkill = attackerStats[Stats.MinimumCurseBaseDmg] > 0 && damageType != DamageType.Fenrir;

        if (skillEntry?.Skill is not { } skill)
        {
            return;
        }

        damageType = skill.DamageType;
        var skillDamage = skillEntry.GetDamage(attacker);
        skillMinimumDamage += skillDamage;
        skillMaximumDamage += skillDamage + (skillDamage / 2);

        if (skill.ElementalModifierTarget is { } resistance
            && Stats.ElementResistanceToDamageBonus.TryGetValue(resistance, out var dmgBonus))
        {
            skillMinimumDamage += (int)attackerStats[dmgBonus];
            skillMaximumDamage += (int)attackerStats[dmgBonus];
        }

        if (!isSummonerSkill && damageType != DamageType.Fenrir)
        {
            // For Summoner, the skill bonus gets added last
            skillMinimumDamage += (int)attackerStats[Stats.SkillDamageBonus];
            skillMaximumDamage += (int)attackerStats[Stats.SkillDamageBonus];
        }

        if (skillEntry.EnsureSkillAttributes(attackerStats) is { } skillAttributes)
        {
            skillMinimumDamage += (int)skillAttributes[Stats.SkillBaseDamageBonus];
            skillMaximumDamage += (int)skillAttributes[Stats.SkillBaseDamageBonus];

            var multiplier = skillAttributes[Stats.SkillBaseMultiplier];
            if (multiplier > 0)
            {
                skillMinimumDamage = (int)(skillMinimumDamage * multiplier);
                skillMaximumDamage = (int)(skillMaximumDamage * multiplier);
            }
        }

        if (damageType == DamageType.Physical && attackerStats[Stats.HasDoubleWield] > 0)
        {
            // Because double wield dmg will be doubled later, we only take half of the skill dmg here (the skill is from a single weapon)
            skillMinimumDamage /= 2;
            skillMaximumDamage /= 2;
        }

        if (isSummonerSkill)
        {
            skillMinimumDamage += (int)(attackerStats[Stats.WizardryAndCurseBaseDmgBonus] + attackerStats[Stats.MinWizardryAndCurseDmgBonus]);
            skillMaximumDamage += (int)attackerStats[Stats.WizardryAndCurseBaseDmgBonus];

            if (damageType == DamageType.Wizardry)
            {
                skillMinimumDamage += (int)attackerStats[Stats.BerserkerMinWizDmgBonus];
                skillMaximumDamage += (int)attackerStats[Stats.BerserkerMaxWizDmgBonus];
            }
            else
            {
                skillMinimumDamage += (int)attackerStats[Stats.BerserkerMinCurseDmgBonus];
                skillMaximumDamage += (int)attackerStats[Stats.BerserkerMaxCurseDmgBonus];
            }
        }
    }

    /// <summary>
    /// Returns the base damage of the attacker, using a specific skill.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="skill">Skill which is used.</param>
    /// <param name="minimumBaseDamage">Minimum base damage.</param>
    /// <param name="maximumBaseDamage">Maximum base damage.</param>
    /// <param name="damageType">The damage type.</param>
    private static void GetBaseDmg(this IAttacker attacker, SkillEntry? skill, out int minimumBaseDamage, out int maximumBaseDamage, out DamageType damageType)
    {
        minimumBaseDamage = 0;
        maximumBaseDamage = 0;
        var attackerStats = attacker.Attributes;
        GetSkillDmg(attacker, skill, out var skillMinimumDamage, out var skillMaximumDamage, out damageType, out var isSummonerSkill);

        switch (damageType)
        {
            // Common damage types
            case DamageType.Wizardry:
                minimumBaseDamage = (int)((attackerStats[Stats.MinimumWizBaseDmg] + skillMinimumDamage) * attackerStats[Stats.WizardryAttackDamageIncrease]);
                maximumBaseDamage = (int)((attackerStats[Stats.MaximumWizBaseDmg] + skillMaximumDamage) * attackerStats[Stats.WizardryAttackDamageIncrease]);
                break;
            case DamageType.Curse:
                minimumBaseDamage = (int)((attackerStats[Stats.MinimumCurseBaseDmg] + skillMinimumDamage) * attackerStats[Stats.CurseAttackDamageIncrease]);
                maximumBaseDamage = (int)((attackerStats[Stats.MaximumCurseBaseDmg] + skillMaximumDamage) * attackerStats[Stats.CurseAttackDamageIncrease]);
                break;
            case DamageType.Physical:
                minimumBaseDamage = (int)attackerStats[Stats.MinimumPhysBaseDmg] + skillMinimumDamage;
                maximumBaseDamage = (int)attackerStats[Stats.MaximumPhysBaseDmg] + skillMaximumDamage;
                break;
            case DamageType.Fenrir:
                minimumBaseDamage = (int)attackerStats[Stats.FenrirBaseDmg] + skillMinimumDamage;
                maximumBaseDamage = (int)attackerStats[Stats.FenrirBaseDmg] + skillMaximumDamage;
                break;
            default:
                // The skill has some other damage type defined that is not applicable to this calculation.
                break;
        }

        if (isSummonerSkill)
        {
            minimumBaseDamage += (int)attackerStats[Stats.SkillDamageBonus];
            maximumBaseDamage += (int)attackerStats[Stats.SkillDamageBonus];
        }
    }

    /// <summary>
    /// Applies the magic effect of the attacker's skill to the target.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="attacker">The attacker.</param>
    /// <param name="magicEffectDefinition">The magic effect definition.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="hitInfo">The hit information.</param>
    /// <param name="powerUps">The power ups of the effect.</param>
    private static async ValueTask ApplyMagicEffectAsync(this IAttackable target, IAttacker attacker, MagicEffectDefinition magicEffectDefinition, IElement duration, HitInfo? hitInfo, params (AttributeDefinition Target, IElement Boost)[] powerUps)
    {
        float finalDuration = duration.Value;

        if (magicEffectDefinition.DurationDependsOnTargetLevel)
        {
            var divisor = target is Player ? magicEffectDefinition.PlayerTargetLevelDivisor : magicEffectDefinition.MonsterTargetLevelDivisor;
            if (divisor != 0)
            {
                finalDuration -= target.Attributes[Stats.Level] / divisor;
            }
        }

        TimeSpan durationSpan = TimeSpan.FromSeconds(finalDuration);
        if (durationSpan < TimeSpan.FromSeconds(1))
        {
            return;
        }

        MagicEffect magicEffect;
        if (magicEffectDefinition.PowerUpDefinitions.Any(e => e.TargetAttribute == Stats.IsPoisoned))
        {
            magicEffect = new PoisonMagicEffect(powerUps[0].Boost, magicEffectDefinition, durationSpan, attacker, target);
        }
        else if (magicEffectDefinition.PowerUpDefinitions.Any(e => e.TargetAttribute == Stats.IsBleeding))
        {
            if (hitInfo is not { } hit || hit.HealthDamage + hit.ShieldDamage < 1)
            {
                return;
            }

            var multiplier = magicEffectDefinition.Number == ExplosionMagicEffectNumber ? attacker.Attributes[Stats.BleedingDamageMultiplier] : 0.6f;
            var damage = (hit.HealthDamage + hit.ShieldDamage) * multiplier;
            magicEffect = new BleedingMagicEffect(powerUps[0].Boost, magicEffectDefinition, durationSpan, attacker, target, damage);
        }
        else if (magicEffectDefinition.PowerUpDefinitions.Any(e => e.TargetAttribute == Stats.IsStunned))
        {
            var stunChancePowerUp = powerUps.FirstOrDefault(p => p.Target == Stats.MasteryStunChance);
            if (stunChancePowerUp.Boost is null || !Rand.NextRandomBool(stunChancePowerUp.Boost.Value))
            {
                return;
            }

            magicEffect = new MagicEffect(durationSpan, magicEffectDefinition, [.. powerUps.Where(p => p != stunChancePowerUp).Select(p => new MagicEffect.ElementWithTarget(p.Boost, p.Target))]);
        }
        else
        {
            magicEffect = new MagicEffect(durationSpan, magicEffectDefinition, [.. powerUps.Select(p => new MagicEffect.ElementWithTarget(p.Boost, p.Target))]);
        }

        if (magicEffect.Definition.SubType > 0
            && await target.MagicEffectList.TryGetActiveEffectOfSubTypeAsync(magicEffect.Definition.SubType).ConfigureAwait(false) is { } existingEffect
            && existingEffect.Id != magicEffect.Id)
        {
            // The new effect replaces an existing effect with a different number
            await existingEffect.DisposeAsync().ConfigureAwait(false);
        }

        await target.MagicEffectList.AddEffectAsync(magicEffect).ConfigureAwait(false);
        if (target is ISupportWalk walkSupporter
            && walkSupporter.IsWalking
            && magicEffectDefinition.PowerUpDefinitions.Any(e => e.TargetAttribute == Stats.IsFrozen || e.TargetAttribute == Stats.IsStunned || e.TargetAttribute == Stats.IsAsleep))
        {
            await walkSupporter.StopWalkingAsync().ConfigureAwait(false);

            // Since the actual coordinates could be out of sync with the client
            // coordinates, we simply update the position on the client side.
            if (walkSupporter is IObservable observable)
            {
                await observable.ForEachWorldObserverAsync<IObjectMovedPlugIn>(p => p.ObjectMovedAsync(walkSupporter, MoveType.Instant), true).ConfigureAwait(false);
            }
        }
    }

    private static int GetMasterSkillTreePhysicalPassiveDamageBonus(IAttacker attacker, bool preBuffsStage)
    {
        if (preBuffsStage)
        {
            if (attacker.Attributes[Stats.IsBowEquipped] > 0)
            {
                return (int)attacker.Attributes[Stats.BowStrBonusDamage];
            }
            else if (attacker.Attributes[Stats.IsCrossBowEquipped] > 0)
            {
                return (int)attacker.Attributes[Stats.CrossBowStrBonusDamage];
            }
            else if (attacker.Attributes[Stats.IsTwoHandedSwordEquipped] > 0)
            {
                return (int)attacker.Attributes[Stats.TwoHandedSwordStrBonusDamage];
            }
            else
            {
                return 0;
            }
        }
        else
        {
            int bonusDamage = 0;

            if (attacker.Attributes[Stats.IsSpearEquipped] > 0)
            {
                bonusDamage = (int)attacker.Attributes[Stats.SpearBonusDamage];
            }
            else if (attacker.Attributes[Stats.IsScepterEquipped] > 0)
            {
                bonusDamage = (int)attacker.Attributes[Stats.ScepterStrBonusDamage];
            }
            else if (attacker.Attributes[Stats.IsGloveWeaponEquipped] > 0)
            {
                bonusDamage = (int)attacker.Attributes[Stats.GloveWeaponBonusDamage];
            }
            else
            {
                if (attacker.Attributes[Stats.IsOneHandedSwordEquipped] > 0)
                {
                    bonusDamage = (int)attacker.Attributes[Stats.OneHandedSwordBonusDamage];
                }

                if (attacker.Attributes[Stats.IsMaceEquipped] > 0)
                {
                    // In case of a double wielding with different possible bonuses, take the average.
                    bonusDamage = (int)(bonusDamage == 0
                        ? attacker.Attributes[Stats.MaceBonusDamage]
                        : (bonusDamage + attacker.Attributes[Stats.MaceBonusDamage]) / 2);
                }
            }

            return bonusDamage + (int)attacker.Attributes[Stats.MasterSkillPhysBonusDmg];
        }
    }

    private static int GetMasterSkillTreeMasteryPvpDamageBonus(IAttacker attacker)
    {
        if (attacker.Attributes[Stats.IsTwoHandedSwordEquipped] > 0)
        {
            return (int)attacker.Attributes[Stats.TwoHandedSwordMasteryBonusDamage];
        }
        else if (attacker.Attributes[Stats.IsTwoHandedStaffEquipped] > 0)
        {
            return (int)attacker.Attributes[Stats.TwoHandedStaffMasteryBonusDamage];
        }
        else if (attacker.Attributes[Stats.IsCrossBowEquipped] > 0)
        {
            return (int)attacker.Attributes[Stats.CrossBowMasteryBonusDamage];
        }
        else if (attacker.Attributes[Stats.IsStickEquipped] > 0)
        {
            return (int)attacker.Attributes[Stats.StickMasteryBonusDamage];
        }
        else if (attacker.Attributes[Stats.IsScepterEquipped] > 0)
        {
            return (int)attacker.Attributes[Stats.ScepterMasteryBonusDamage];
        }
        else
        {
            return 0;
        }
    }
}
