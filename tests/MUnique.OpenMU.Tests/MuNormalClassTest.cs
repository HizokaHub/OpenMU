// <copyright file="MuNormalClassTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the buffs and the combo of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalClassTest
{
    private static readonly StatPoints Empty = new(0, 0, 0, 0, 0);
    private static readonly StatPoints Full = new(65500, 65500, 65500, 65500, 65500);
    private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Every buff grows from the decided minimum to the decided maximum.
    /// </summary>
    [TestCase(MuNormalBuffs.SwellLife, 0.6, 1.0)]
    [TestCase(MuNormalBuffs.SoulBarrier, 0.35, 0.5)]
    [TestCase(MuNormalBuffs.Expansion, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.GreaterDamage, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.GreaterDefense, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.CriticalDamage, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.WeaknessSummoner, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.Innovation, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.Berserker, 0.2, 0.3)]
    [TestCase(MuNormalBuffs.Reflection, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.IncreaseHealth, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.IncreaseBlock, 0.1, 0.2)]
    [TestCase(MuNormalBuffs.IgnoreDefense, 0.05, 0.1)]
    public void BuffStrength(short effect, double minimum, double maximum)
    {
        var rules = new MuNormalConfiguration();

        Assert.That(MuNormalBuffs.GetStrength(rules, effect, Empty), Is.EqualTo(minimum).Within(0.0001));
        Assert.That(MuNormalBuffs.GetStrength(rules, effect, Full), Is.EqualTo(maximum).Within(0.0001));
    }

    /// <summary>
    /// Heal gives back 8 % to 15 % of the life of the target.
    /// </summary>
    [Test]
    public void HealShare()
    {
        var rules = new MuNormalConfiguration();

        Assert.That(MuNormalBuffs.GetHealShare(rules, 0), Is.EqualTo(0.08).Within(0.0001));
        Assert.That(MuNormalBuffs.GetHealShare(rules, 65500), Is.EqualTo(0.15).Within(0.0001));
    }

    /// <summary>
    /// The finisher of the combo makes a Blade Master about a quarter stronger than with one skill.
    /// </summary>
    [Test]
    public void ComboGivesAQuarterMore()
    {
        Assert.That((2 + new MuNormalConfiguration().ComboDamageFactor) / 3, Is.EqualTo(1.25).Within(0.01));
    }

    /// <summary>
    /// An armor break lasts 4 seconds.
    /// </summary>
    [Test]
    public void ArmorBreakEnds()
    {
        var target = new Moq.Mock<IAttackable>().Object;

        MuNormalCombo.BreakArmor(target, Start);

        Assert.That(MuNormalCombo.GetDefenseFactor(target, Start.AddSeconds(3)), Is.EqualTo(0.85));
        Assert.That(MuNormalCombo.GetDefenseFactor(target, Start.AddSeconds(5)), Is.EqualTo(1));
    }

    /// <summary>
    /// The same target can be healed once in two seconds.
    /// </summary>
    [Test]
    public void HealOnceInTwoSeconds()
    {
        var target = new Moq.Mock<IAttackable>().Object;

        Assert.That(MuNormalBuffs.TryTakeHeal(target, Start), Is.True);
        Assert.That(MuNormalBuffs.TryTakeHeal(target, Start.AddSeconds(1)), Is.False);
        Assert.That(MuNormalBuffs.TryTakeHeal(target, Start.AddSeconds(2.1)), Is.True);
    }
}
