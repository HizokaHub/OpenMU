// <copyright file="MobaCastPace.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// How long the same attack of the Blade Knight family must wait to be cast again (2026-12-01, user decision: five casts must last five seconds). A person
/// holding the button cannot repeat faster: the client stretches the repeated pose to this time and waits for it (<c>World/Moba/MobaSkillPace</c> of the client).
/// A different attack is not held back (the combo goes at the pace of the poses, as before). The bots follow the same rule.
/// </summary>
public static class MobaCastPace
{
    /// <summary>The seconds one cast takes: with the five casts of <see cref="MobaCooldowns.UsesPerCycle"/> it makes the five seconds.</summary>
    public const double CastSeconds = 1.0;

    /// <summary>The seconds Rageful Blow takes: its pose plays at a fixed speed in the client (11 keys at 0.38).</summary>
    public const double RagefulBlowSeconds = 1.16;

    private const short RagefulBlow = 42;

    private static readonly HashSet<short> Attacks = new() { 19, 20, 21, 22, 23, 41, 42, 43, MobaRush.SkillNumber };

    /// <summary>Gets the time a cast takes for a champion, <see cref="TimeSpan.Zero"/> if it is not bound to one.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns>The time before its next attack.</returns>
    public static TimeSpan Of(Player champion, short skillNumber)
    {
        if (!champion.IsMobaClone || !Attacks.Contains(skillNumber) || MobaPassives.FamilyOf(champion) != MobaFamily.Knight)
        {
            return TimeSpan.Zero;
        }

        return TimeSpan.FromSeconds(skillNumber == RagefulBlow ? RagefulBlowSeconds : CastSeconds);
    }
}
