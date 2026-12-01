// <copyright file="MobaCastPace.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// The time Rageful Blow of a Blade Knight family champion must wait to be cast again: its pose, which plays at a fixed speed in the client (11 keys at 0.38).
/// A person holding the button cannot repeat it faster (the client waits for the pose, <c>World/Moba/MobaSkillPace</c>; before 2026-12-01 it was sent twice per
/// pose), so the bots keep the same time. The other attacks are not held back (the user rejected slowing their poses down, 2026-12-01).
/// </summary>
public static class MobaCastPace
{
    /// <summary>The seconds Rageful Blow takes.</summary>
    public const double RagefulBlowSeconds = 1.16;

    private const short RagefulBlow = 42;

    /// <summary>Gets the time the cast takes for a champion, <see cref="TimeSpan.Zero"/> if it is not bound to one.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns>The time before the same attack can be cast again.</returns>
    public static TimeSpan Of(Player champion, short skillNumber)
        => skillNumber == RagefulBlow && champion.IsMobaClone && MobaPassives.FamilyOf(champion) == MobaFamily.Knight
            ? TimeSpan.FromSeconds(RagefulBlowSeconds)
            : TimeSpan.Zero;
}
