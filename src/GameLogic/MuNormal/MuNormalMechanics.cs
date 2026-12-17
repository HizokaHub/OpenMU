// <copyright file="MuNormalMechanics.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;

/// <summary>
/// The mechanics of each class of the "MU normal" game (rule R1: hitting with one skill is 100 %, doing the
/// mechanic of the class well gives about 25 % more): the elemental chain of the Grand Master, the marks of
/// the High Elf, the arcane edge of the mixed Duel Master and the finishers of the combo of the Blade Master.
/// </summary>
public static class MuNormalMechanics
{
    private const short TwistingSlash = 41;
    private const short RagefulBlow = 42;
    private const short DeathStab = 43;
    private const int MaximumMarks = 5;

    /// <summary>The hits of one area skill come together: within this time it is the same cast.</summary>
    private static readonly TimeSpan SameCast = TimeSpan.FromMilliseconds(150);

    private static readonly TimeSpan BreakDuration = TimeSpan.FromSeconds(4);

    private static readonly TimeSpan MarkDuration = TimeSpan.FromSeconds(10);

    private static readonly ConditionalWeakTable<Player, ElementChain> Chains = new();

    private static readonly ConditionalWeakTable<Player, ArcaneEdge> Edges = new();

    private static readonly ConditionalWeakTable<IAttackable, ConcurrentDictionary<Player, (int Count, DateTime At)>> Marks = new();

    private static readonly ConditionalWeakTable<IAttackable, Break> Breaks = new();

    private static readonly ConditionalWeakTable<Player, Break> GroupHeals = new();

    /// <summary>
    /// Gets the share of the defense which is left, after an armor break.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="now">The current time.</param>
    /// <returns>0.85 while the break lasts, otherwise 1.</returns>
    public static double GetDefenseFactor(IAttackable target, DateTime? now = null)
        => Breaks.TryGetValue(target, out var breaks) && (now ?? DateTime.UtcNow) < breaks.Until ? 0.85 : 1;

    /// <summary>
    /// Determines whether the combo hit of this skill ignores the defense.
    /// </summary>
    /// <param name="skill">The skill.</param>
    /// <param name="isCombo">If this is the finisher of a combo.</param>
    /// <returns><c>true</c> for Death Stab as finisher.</returns>
    public static bool IgnoresDefense(SkillEntry? skill, bool isCombo) => isCombo && IsSkill(skill, DeathStab);

    /// <summary>
    /// Determines whether the Duel Master raises strength and energy together.
    /// </summary>
    /// <param name="strength">The strength.</param>
    /// <param name="energy">The energy.</param>
    /// <returns><c>true</c> for the mixed style.</returns>
    public static bool IsMixedStyle(double strength, double energy)
        => Math.Max(strength, energy) > 0 && Math.Min(strength, energy) >= 0.6 * Math.Max(strength, energy);

    /// <summary>
    /// Gets the factor of the classes (and styles) which have no mechanic of their own.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="classNumber">The number of the character class.</param>
    /// <param name="strength">The strength.</param>
    /// <param name="energy">The energy.</param>
    /// <returns>The factor.</returns>
    public static double GetClassFactor(MuNormalConfiguration rules, byte classNumber, double strength, double energy) => (classNumber / 4) switch
    {
        3 when !IsMixedStyle(strength, energy) => rules.ClassWithoutMechanicFactor,
        4 or 6 => rules.ClassWithoutMechanicFactor,
        _ => 1,
    };

    /// <summary>
    /// Applies the mechanic of the class of the attacker to a hit which did not miss.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="defender">The target.</param>
    /// <param name="skill">The skill, or <c>null</c> for the basic attack.</param>
    /// <returns>The factor of the damage, and an element of the chain which has to take effect.</returns>
    public static (double Factor, SpellElement? ChainElement) Apply(MuNormalConfiguration rules, Player attacker, IAttackable defender, SkillEntry? skill)
    {
        var now = DateTime.UtcNow;
        var stats = attacker.Attributes!;
        var classNumber = attacker.SelectedCharacter!.CharacterClass!.Number;
        var skillNumber = (short)(skill?.Skill?.Number ?? 0);
        switch (classNumber / 4)
        {
            case 0 when GetElement(skill) is { } element:
                return Chains.GetOrCreateValue(attacker).Register(element, now)
                    ? (rules.ChainDamageFactor, element)
                    : (1, null);
            case 2:
                return (ApplyMarks(rules, attacker, defender, skill, now), null);
            case 3 when IsMixedStyle(stats[Stats.TotalStrength], stats[Stats.TotalEnergy]):
                var isSpell = skill?.Skill?.DamageType == DamageType.Wizardry;
                return (Edges.GetOrCreateValue(attacker).Register(isSpell, skillNumber, now) ? rules.ArcaneEdgeFactor : 1, null);
            default:
                return (1, null);
        }
    }

    /// <summary>
    /// Does what comes with a hit after its damage is known: the life steal and armor break of the combo,
    /// and the effect of the element which ends a chain.
    /// </summary>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="defender">The target.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="isCombo">If this is the finisher of a combo.</param>
    /// <param name="chainElement">The element which ends a chain.</param>
    /// <param name="damage">The damage of the hit.</param>
    public static void AfterHit(Player attacker, IAttackable defender, SkillEntry? skill, bool isCombo, SpellElement? chainElement, double damage)
    {
        if (isCombo && IsSkill(skill, TwistingSlash) && attacker.Attributes is { } stats)
        {
            var steal = (float)Math.Min(damage * 0.03, stats[Stats.MaximumHealth] * 0.02);
            stats[Stats.CurrentHealth] = Math.Min(stats[Stats.MaximumHealth], stats[Stats.CurrentHealth] + steal);
        }

        if ((isCombo && IsSkill(skill, RagefulBlow)) || chainElement == SpellElement.Ice)
        {
            BreakArmor(defender);
        }

        if (chainElement == SpellElement.Fire)
        {
            _ = RunAsync(attacker, () => BurnAsync(attacker, defender, (uint)(damage * 0.1)));
        }
        else if (chainElement == SpellElement.Lightning)
        {
            _ = RunAsync(attacker, () => JumpAsync(attacker, defender, (uint)(damage * 0.5)));
        }
    }

    /// <summary>
    /// Breaks the armor of the target for a few seconds. It does not stack.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="now">The current time.</param>
    public static void BreakArmor(IAttackable target, DateTime? now = null)
        => Breaks.GetOrCreateValue(target).Until = (now ?? DateTime.UtcNow) + BreakDuration;

    /// <summary>
    /// Counts the marks of the hunter on a target: hits add one, the finisher consumes them.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="attacker">The elf.</param>
    /// <param name="defender">The target.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The factor of the damage.</returns>
    public static double ApplyMarks(MuNormalConfiguration rules, Player attacker, IAttackable defender, SkillEntry? skill, DateTime now)
    {
        var marks = Marks.GetOrCreateValue(defender);
        var count = marks.TryGetValue(attacker, out var current) && now - current.At < MarkDuration ? current.Count : 0;
        if (!IsFinisher(rules, skill))
        {
            marks[attacker] = (Math.Min(MaximumMarks, count + 1), now);
            return 1;
        }

        marks.TryRemove(attacker, out _);
        if (count > 0 && attacker.Attributes is { } stats && stats[Stats.TotalEnergy] > stats[Stats.TotalAgility])
        {
            HealGroup(attacker, 0.02 * count, now);
        }

        return 1 + (rules.MarkDamageFactor * count);
    }

    private static bool IsFinisher(MuNormalConfiguration rules, SkillEntry? skill)
        => (rules.ElfFinisherSkills ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(text => short.TryParse(text, out var number) && IsSkill(skill, number));

    private static bool IsSkill(SkillEntry? skill, short number)
        => skill?.Skill is { } used
           && (used.Number == number || (used.MasterDefinition is not null && used.GetBaseSkills(true).Any(s => s.Number == number)));

    private static SpellElement? GetElement(SkillEntry? skill)
    {
        if (skill?.Skill is not { DamageType: DamageType.Wizardry } used)
        {
            return null;
        }

        var resistance = used.ElementalModifierTarget;
        return resistance is null ? null
            : Equals(resistance, Stats.FireResistance) ? SpellElement.Fire
            : Equals(resistance, Stats.IceResistance) ? SpellElement.Ice
            : Equals(resistance, Stats.LightningResistance) ? SpellElement.Lightning
            : Equals(resistance, Stats.PoisonResistance) ? SpellElement.Poison
            : Equals(resistance, Stats.WaterResistance) ? SpellElement.Water
            : Equals(resistance, Stats.WindResistance) ? SpellElement.Wind
            : Equals(resistance, Stats.EarthResistance) ? SpellElement.Earth
            : null;
    }

    private static void HealGroup(Player elf, double share, DateTime now)
    {
        // An area finisher consumes the marks of many targets: it heals once.
        var last = GroupHeals.GetOrCreateValue(elf);
        if (now - last.Until < SameCast)
        {
            return;
        }

        last.Until = now;
        var members = elf.Party?.PartyList.OfType<Player>() ?? [elf];
        foreach (var member in members.Where(m => m.IsAlive && ReferenceEquals(m.CurrentMap, elf.CurrentMap) && m.Attributes is not null))
        {
            var stats = member.Attributes!;
            stats[Stats.CurrentHealth] = (float)Math.Min(stats[Stats.MaximumHealth], stats[Stats.CurrentHealth] + (stats[Stats.MaximumHealth] * share));
        }
    }

    private static async Task RunAsync(Player attacker, Func<Task> action)
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            attacker.Logger.LogError(exception, "Error in a class mechanic.");
        }
    }

    private static async Task BurnAsync(Player attacker, IAttackable target, uint damagePerSecond)
    {
        for (var i = 0; i < 3 && damagePerSecond > 0; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
            if (!target.IsAlive)
            {
                return;
            }

            await target.ApplyPoisonDamageAsync(attacker, damagePerSecond).ConfigureAwait(false);
        }
    }

    private static async Task JumpAsync(Player attacker, IAttackable target, uint damage)
    {
        if (damage == 0 || attacker.CurrentMap is not { } map)
        {
            return;
        }

        var others = map.GetAttackablesInRange(target.Position, 3)
            .Where(other => other is Monster { SummonedBy: null, IsAlive: true } && !ReferenceEquals(other, target))
            .Take(2)
            .ToList();
        foreach (var other in others)
        {
            await other.ApplyPoisonDamageAsync(attacker, damage).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Three spells of different elements in a row power the third one.
    /// </summary>
    public sealed class ElementChain
    {
        private readonly List<SpellElement> _elements = [];
        private SpellElement _last;
        private DateTime _lastAt;
        private bool _isPowered;

        /// <summary>
        /// Registers a hit of a spell.
        /// </summary>
        /// <param name="element">The element of the spell.</param>
        /// <param name="now">The current time.</param>
        /// <returns><c>true</c>, if this cast is powered.</returns>
        public bool Register(SpellElement element, DateTime now)
        {
            lock (this._elements)
            {
                var isSameCast = element == this._last && now - this._lastAt < SameCast;
                this._last = element;
                this._lastAt = now;
                if (isSameCast)
                {
                    return this._isPowered;
                }

                if (this._elements.Contains(element))
                {
                    this._elements.Clear();
                }

                this._elements.Add(element);
                this._isPowered = this._elements.Count >= 3;
                if (this._isPowered)
                {
                    this._elements.Clear();
                }

                return this._isPowered;
            }
        }
    }

    /// <summary>
    /// Alternating sword and spell gives charges; with three, the next attack is powered.
    /// </summary>
    public sealed class ArcaneEdge
    {
        private readonly object _lock = new();
        private bool? _wasSpell;
        private short _lastSkill;
        private DateTime _lastAt;
        private int _charges;
        private bool _isPowered;

        /// <summary>
        /// Registers a hit.
        /// </summary>
        /// <param name="isSpell">If the hit is a spell.</param>
        /// <param name="skillNumber">The number of the skill.</param>
        /// <param name="now">The current time.</param>
        /// <returns><c>true</c>, if this cast is powered.</returns>
        public bool Register(bool isSpell, short skillNumber, DateTime now)
        {
            lock (this._lock)
            {
                var isSameCast = skillNumber == this._lastSkill && now - this._lastAt < SameCast;
                this._lastSkill = skillNumber;
                this._lastAt = now;
                if (isSameCast)
                {
                    return this._isPowered;
                }

                this._isPowered = this._charges >= 3;
                if (this._isPowered)
                {
                    this._charges = 0;
                }
                else if (this._wasSpell is { } wasSpell && wasSpell != isSpell)
                {
                    this._charges++;
                }
                else
                {
                    // The same kind again: no new charge.
                }

                this._wasSpell = isSpell;
                return this._isPowered;
            }
        }
    }

    private sealed class Break
    {
        public DateTime Until { get; set; }
    }
}

/// <summary>
/// The element of a spell.
/// </summary>
public enum SpellElement
{
    /// <summary>Fire.</summary>
    Fire,

    /// <summary>Ice.</summary>
    Ice,

    /// <summary>Lightning.</summary>
    Lightning,

    /// <summary>Poison.</summary>
    Poison,

    /// <summary>Water.</summary>
    Water,

    /// <summary>Wind.</summary>
    Wind,

    /// <summary>Earth.</summary>
    Earth,
}
