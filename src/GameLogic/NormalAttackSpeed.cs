// <copyright file="NormalAttackSpeed.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The attack speed and magic speed of a character of the normal game (user decision, 2026-12-12; docs/mu-normal-mapa-de-temas.md, §20). The same table for every
/// class: the agility gives from 1 up to 160, and weapons, items and buffs add up to 40 more, so that the maximum of 200 needs the full agility.
/// <para>
/// It replaces the native <see cref="Stats.AttackSpeed"/> and <see cref="Stats.MagicSpeed"/> (agility divided by a number of the class, full with a few thousand
/// points). MOBA champions have their own speed (MobaAttackSpeed).
/// </para>
/// </summary>
public static class NormalAttackSpeed
{
    /// <summary>The agility up to which the speed rises in a straight line.</summary>
    public const double FastRampAgility = 3000;

    /// <summary>The speed of the agility alone at <see cref="FastRampAgility"/>.</summary>
    public const double SpeedAtFastRamp = 124;

    /// <summary>The agility at which the speed of the agility alone stops rising.</summary>
    public const double FullAgility = 65500;

    /// <summary>The most which weapons, items and buffs add together.</summary>
    public const double MaximumBonusSpeed = 40;

    private const double CurveBase = 100;

    private const double CurveRange = 60;

    private const double CurveExponent = 0.3;

    /// <summary>The speed which the agility gives on its own.</summary>
    /// <param name="agility">The total agility.</param>
    /// <returns>From 1 to 160.</returns>
    public static double FromAgility(double agility)
        => agility <= FastRampAgility
            ? Math.Max(1, SpeedAtFastRamp * agility / FastRampAgility)
            : CurveBase + (CurveRange * Math.Pow(Math.Min(agility, FullAgility) / FullAgility, CurveExponent));

    /// <summary>The speed of a character.</summary>
    /// <param name="agility">The total agility.</param>
    /// <param name="bonus">The speed of weapons, items and buffs.</param>
    /// <returns>The speed, from 1 to 200.</returns>
    public static ushort Of(double agility, double bonus)
        => (ushort)Math.Round(FromAgility(agility) + Math.Clamp(bonus, 0, MaximumBonusSpeed));

    /// <summary>The speed of a character, from its attributes. Attack speed and magic speed are the same number.</summary>
    /// <param name="attributes">The attributes of the character.</param>
    /// <returns>The speed, from 1 to 200.</returns>
    public static ushort Of(IAttributeSystem attributes)
        => Of(attributes[Stats.TotalAgility], attributes[Stats.AttackSpeedAny]);
}
