// <copyright file="MuNormalCombo.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The combo of the Blade Master in the "MU normal" game, the only class mechanic: the last hit of the
/// combo hits harder, and its skill decides what else it does. The other classes use whichever skill they want.
/// </summary>
public static class MuNormalCombo
{
    private const short TwistingSlash = 41;
    private const short RagefulBlow = 42;
    private const short DeathStab = 43;

    private static readonly TimeSpan BreakDuration = TimeSpan.FromSeconds(4);

    private static readonly ConditionalWeakTable<IAttackable, Break> Breaks = new();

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
    /// Does what comes with the finisher of a combo: Twisting Slash steals life, Rageful Blow breaks the armor.
    /// </summary>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="defender">The target.</param>
    /// <param name="skill">The skill of the finisher.</param>
    /// <param name="damage">The damage of the hit.</param>
    public static void AfterFinisher(Player attacker, IAttackable defender, SkillEntry? skill, double damage)
    {
        if (IsSkill(skill, TwistingSlash) && attacker.Attributes is { } stats)
        {
            var steal = (float)Math.Min(damage * 0.03, stats[Stats.MaximumHealth] * 0.02);
            stats[Stats.CurrentHealth] = Math.Min(stats[Stats.MaximumHealth], stats[Stats.CurrentHealth] + steal);
        }
        else if (IsSkill(skill, RagefulBlow))
        {
            BreakArmor(defender);
        }
        else
        {
            // Death Stab ignores the defense of this hit, which happens before.
        }
    }

    /// <summary>
    /// Breaks the armor of the target for a few seconds. It does not stack.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="now">The current time.</param>
    public static void BreakArmor(IAttackable target, DateTime? now = null)
        => Breaks.GetOrCreateValue(target).Until = (now ?? DateTime.UtcNow) + BreakDuration;

    private static bool IsSkill(SkillEntry? skill, short number)
        => skill?.Skill is { } used
           && (used.Number == number || (used.MasterDefinition is not null && used.GetBaseSkills(true).Any(s => s.Number == number)));

    private sealed class Break
    {
        public DateTime Until { get; set; }
    }
}
