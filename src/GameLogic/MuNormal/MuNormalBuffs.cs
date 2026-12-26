// <copyright file="MuNormalBuffs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The buffs and curses of the "MU normal" game with the new combat formulas: every one is a percentage
/// which grows with the curve of the stats of its caster, instead of a flat value.
/// Buffs which are attributes (life, soul barrier, ignore defense, reflection) replace the value of the original effect;
/// the others are remembered on the receiver and read by the damage formula while the effect is active.
/// </summary>
public static class MuNormalBuffs
{
    /// <summary>Greater Damage (High Elf).</summary>
    public const short GreaterDamage = 1;

    /// <summary>Greater Defense (High Elf).</summary>
    public const short GreaterDefense = 2;

    /// <summary>Soul Barrier (Grand Master).</summary>
    public const short SoulBarrier = 4;

    /// <summary>Increase Critical Damage (Lord Emperor).</summary>
    public const short CriticalDamage = 5;

    /// <summary>Swell Life (Blade Master).</summary>
    public const short SwellLife = 8;

    /// <summary>Damage Reflection (Summoner).</summary>
    public const short Reflection = 0x47;

    /// <summary>Sleep (Summoner).</summary>
    public const short Sleep = 0x48;

    /// <summary>Weakness.</summary>
    public const short Weakness = 0x4C;

    /// <summary>Innovation (Summoner).</summary>
    public const short Innovation = 0x4D;

    /// <summary>Berserker (Summoner).</summary>
    public const short Berserker = 0x51;

    /// <summary>Expansion of Wizardry (Grand Master).</summary>
    public const short Expansion = 0x52;

    /// <summary>Ignore Defense (Rage Fighter).</summary>
    public const short IgnoreDefense = 129;

    /// <summary>Increase Health (Rage Fighter).</summary>
    public const short IncreaseHealth = 130;

    /// <summary>Increase Block (Rage Fighter).</summary>
    public const short IncreaseBlock = 131;

    /// <summary>Weakness of the summoner (an internal number).</summary>
    public const short WeaknessSummoner = -4;

    /// <summary>The damage bonus which a Magic Gladiator gives to the party.</summary>
    public const double GladiatorAuraStrength = 0.11;

    /// <summary>The distance up to which the aura of a Magic Gladiator reaches.</summary>
    public const double GladiatorAuraRange = 15;

    /// <summary>The skill number of Heal.</summary>
    public const short HealSkill = 26;

    private static readonly ConditionalWeakTable<IAttackable, ConcurrentDictionary<short, double>> Notes = new();

    private static readonly ConditionalWeakTable<IAttackable, ConcurrentDictionary<IAttacker, DateTime>> Sleeps = new();

    private static readonly ConditionalWeakTable<IAttackable, object> Heals = new();

    /// <summary>
    /// Gets the strength of a buff or curse.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <param name="caster">The stats of the caster.</param>
    /// <returns>The share (0.1 = 10 %), or <c>null</c> if the effect is not changed by these rules.</returns>
    public static double? GetStrength(MuNormalConfiguration rules, short effectNumber, StatPoints caster)
    {
        double F(double points) => MuNormalCombat.Curve(rules, points);
        var energy = F(caster.Energy);
        return effectNumber switch
        {
            SwellLife => 0.6 + (0.4 * (energy + F(caster.Vitality)) / 2),
            SoulBarrier => 0.35 + (0.15 * (energy + F(caster.Agility)) / 2),
            Expansion or GreaterDamage or GreaterDefense or Weakness or WeaknessSummoner or Innovation or Reflection => 0.1 + (0.1 * energy),
            CriticalDamage => 0.1 + (0.1 * (energy + F(caster.Leadership)) / 2),
            Berserker => 0.2 + (0.1 * energy),
            IncreaseHealth or IncreaseBlock => 0.1 + (0.1 * Math.Max(energy, F(caster.Vitality))),
            IgnoreDefense => 0.05 + (0.05 * energy),
            _ => null,
        };
    }

    /// <summary>
    /// Gets the strength of a buff which is put on another one. The caster keeps the full strength on themselves.
    /// </summary>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <returns>The share, or <c>null</c> for curses and effects which are not shared.</returns>
    public static double? GetAllyStrength(short effectNumber) => effectNumber switch
    {
        SoulBarrier => 0.08,
        SwellLife => 0.09,
        GreaterDamage or GreaterDefense or IncreaseBlock => 0.10,
        IncreaseHealth => 0.11,
        CriticalDamage or Reflection => 0.12,
        _ => null,
    };

    /// <summary>
    /// Gets the damage bonus of the aura of the Magic Gladiator: party members near one hit harder.
    /// It needs no skill, and more than one Magic Gladiator adds nothing.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <returns>The share, or 0.</returns>
    public static double GetGladiatorAura(Player attacker)
    {
        if (attacker.Party is not { } party || GetRules(attacker) is not { } rules)
        {
            return 0;
        }

        foreach (var member in party.PartyList.ToArray())
        {
            if (member is Player player
                && !ReferenceEquals(player, attacker)
                && player.SelectedCharacter?.CharacterClass?.Number / 4 == 3
                && player.IsAlive
                && ReferenceEquals(player.CurrentMap, attacker.CurrentMap)
                && player.GetDistanceTo(attacker) <= GladiatorAuraRange)
            {
                return GladiatorAuraStrength * rules.AllyBuffFactor;
            }
        }

        return 0;
    }

    /// <summary>
    /// Gets the share of the maximum life of the target which Heal gives back.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="energy">The energy of the caster.</param>
    /// <returns>The share, 0.08 to 0.15.</returns>
    public static double GetHealShare(MuNormalConfiguration rules, double energy) => 0.08 + (0.07 * MuNormalCombat.Curve(rules, energy));

    /// <summary>
    /// Gets the rules, if the new buffs apply to this caster.
    /// </summary>
    /// <param name="caster">The caster.</param>
    /// <returns>The rules, or <c>null</c>.</returns>
    public static MuNormalConfiguration? GetRules(IAttacker caster)
        => caster is Player { IsMobaClone: false } player && player.GameContext.GetMuNormalRules() is { UseStatCurve: true } rules
            ? rules
            : null;

    /// <summary>
    /// Gets the chance that an effect lands: the curses of the Summoner always do, because she needs them in a duel.
    /// </summary>
    /// <param name="caster">The caster.</param>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <param name="chance">The chance of the original effect.</param>
    /// <returns>The chance.</returns>
    public static float GetChance(IAttacker caster, short effectNumber, float chance)
        => effectNumber is Weakness or WeaknessSummoner or Innovation && GetRules(caster) is not null ? 1 : chance;

    /// <summary>
    /// Is called when a buff or curse is applied: it gives the values of the new rules.
    /// </summary>
    /// <param name="caster">The caster.</param>
    /// <param name="target">The receiver.</param>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <param name="duration">The duration of the effect.</param>
    /// <param name="powerUps">The power ups of the effect.</param>
    /// <param name="now">The current time.</param>
    /// <returns><c>false</c>, if the effect must not be applied at all.</returns>
    public static bool Prepare(IAttacker caster, IAttackable target, short effectNumber, ref IElement duration, ref (AttributeDefinition Target, IElement Boost)[] powerUps, DateTime? now = null)
    {
        if (GetRules(caster) is not { } rules || ((Player)caster).Attributes is not { } stats)
        {
            return true;
        }

        var time = now ?? DateTime.UtcNow;
        if (effectNumber == Sleep)
        {
            if (target is not Player)
            {
                return true;
            }

            var sleeps = Sleeps.GetOrCreateValue(target);
            if (sleeps.TryGetValue(caster, out var last) && time - last < TimeSpan.FromSeconds(15))
            {
                return false;
            }

            sleeps[caster] = time;
            duration = new SimpleElement(Math.Min(duration.Value, 3), duration.AggregateType);
            return true;
        }

        var points = new StatPoints(stats[Stats.TotalStrength], stats[Stats.TotalAgility], stats[Stats.TotalVitality], stats[Stats.TotalEnergy], stats[Stats.TotalLeadership]);
        if (GetStrength(rules, effectNumber, points) is not { } strength)
        {
            return true;
        }

        // A buff on another one has its own small value, so that every class adds something and none decides a fight alone.
        // It never weakens what the target already has.
        if (!ReferenceEquals(caster, target) && GetAllyStrength(effectNumber) is { } allyStrength)
        {
            strength = Math.Max(allyStrength * rules.AllyBuffFactor, ValueOn(target, effectNumber));
        }

        NoteEffect(target, effectNumber, strength);
        if (effectNumber is Weakness or WeaknessSummoner or Innovation && target is Player)
        {
            // In a duel a curse lasts long enough to be worth casting.
            duration = new SimpleElement(Math.Max(duration.Value, 15), duration.AggregateType);
        }

        switch (effectNumber)
        {
            case SwellLife or IncreaseHealth:
                powerUps = Replace(powerUps, Stats.SwellLifeHealthIncrease, strength, onlyOne: true);
                break;
            case SoulBarrier:
                powerUps = Replace(powerUps, Stats.SoulBarrierReceiveDecrement, strength);
                break;
            case IgnoreDefense:
                powerUps = Replace(powerUps, Stats.DefenseIgnoreChance, strength);
                break;
            case Reflection:
                powerUps = Replace(powerUps, Stats.DamageReflection, strength);
                break;
            case Berserker:
                powerUps = Replace(powerUps, Stats.BerserkerHealthDecrement, -0.1);
                break;
            default:
                // The damage formula reads the note.
                break;
        }

        return true;
    }

    /// <summary>
    /// Remembers the strength of an effect on a receiver.
    /// </summary>
    /// <param name="target">The receiver.</param>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <param name="strength">The strength.</param>
    public static void NoteEffect(IAttackable target, short effectNumber, double strength)
        => Notes.GetOrCreateValue(target)[effectNumber] = strength;

    /// <summary>
    /// Gets the strength of an effect which is active on the target right now.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="effectNumber">The number of the magic effect.</param>
    /// <returns>The strength, or 0 if the effect is not active.</returns>
    public static double ValueOn(IAttackable target, short effectNumber)
        => Notes.TryGetValue(target, out var notes) && notes.TryGetValue(effectNumber, out var strength) && IsActive(target, effectNumber)
            ? strength
            : 0;

    /// <summary>
    /// Takes the right to heal the target, which is given once in two seconds.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="now">The current time.</param>
    /// <returns><c>true</c>, if the target can be healed now.</returns>
    public static bool TryTakeHeal(IAttackable target, DateTime? now = null)
    {
        var time = now ?? DateTime.UtcNow;
        var holder = Heals.GetValue(target, _ => new HealTime());
        lock (holder)
        {
            var heal = (HealTime)holder;
            if (time - heal.Last < TimeSpan.FromSeconds(2))
            {
                return false;
            }

            heal.Last = time;
            return true;
        }
    }

    private static bool IsActive(IAttackable target, short effectNumber)
    {
        try
        {
            return target.MagicEffectList.ActiveEffects.ContainsKey(effectNumber);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static (AttributeDefinition Target, IElement Boost)[] Replace((AttributeDefinition Target, IElement Boost)[] powerUps, AttributeDefinition attribute, double value, bool onlyOne = false)
    {
        var result = powerUps.ToArray();
        var first = true;
        for (var i = 0; i < result.Length; i++)
        {
            if (!Equals(result[i].Target, attribute))
            {
                continue;
            }

            result[i] = (attribute, new SimpleElement(first ? (float)value : 0, result[i].Boost.AggregateType));
            first = false;
        }

        if (first)
        {
            // The original effect has another target (Increase Health gives vitality): it becomes this one.
            var replaced = new SimpleElement((float)value, AggregateType.AddRaw);
            return onlyOne ? [(attribute, replaced)] : [.. result, (attribute, replaced)];
        }

        return result;
    }

    private sealed class HealTime
    {
        public DateTime Last { get; set; }
    }
}
