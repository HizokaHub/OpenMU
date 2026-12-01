// <copyright file="MobaShieldSkills.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The skill of the equipped off-hand item, which raises the 30 s "Aegis" barrier (see <see cref="MobaCastEffects"/>). Only the Summoner's books have one:
/// the skill they already carry (the curses). The shields had Spell of Protection (210) until 2026-12-01, when the user removed it (it showed as a black
/// square in the bar), so a shield champion has no barrier. The number is still the key of the barrier's own clock.
/// </summary>
public static class MobaShieldSkills
{
    /// <summary>The skill number of Spell of Protection, which no item gives any more; the key of the barrier clock.</summary>
    public const short ShieldSkillNumber = 210;

    /// <summary>Cooldown in seconds by shield tier 1..3 (the barrier itself lasts 30 s).</summary>
    private static readonly double[] CooldownSecondsByTier = { 0, 60, 50, 40 };

    /// <summary>Gets a value indicating whether the skill is the shield skill.</summary>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns><c>true</c> for Spell of Protection.</returns>
    public static bool IsShieldSkill(short skillNumber) => skillNumber == ShieldSkillNumber;

    /// <summary>The cooldown of the shield skill for the champion's equipped shield.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The cooldown by the tier of the equipped off-hand item.</returns>
    public static TimeSpan CooldownOf(Player champion)
        => TimeSpan.FromSeconds(CooldownSecondsByTier[Math.Clamp(MobaItemPower.OffhandTierOf(champion), 1, 3)]);

    /// <summary>
    /// Whether the cast skill is the skill of the champion's equipped off-hand item (shield or book),
    /// which is what raises the Aegis barrier.
    /// </summary>
    /// <param name="champion">The casting champion.</param>
    /// <param name="skill">The skill that was cast.</param>
    /// <returns><c>true</c> if the skill comes from the equipped shield / book.</returns>
    public static bool IsEquippedOffhandSkill(Player champion, Skill skill)
        => MobaItemPower.OffhandOf(champion) is { Item: { HasSkill: true, Definition.Skill: { } offhandSkill } }
           && offhandSkill.Number == skill.Number;
}
