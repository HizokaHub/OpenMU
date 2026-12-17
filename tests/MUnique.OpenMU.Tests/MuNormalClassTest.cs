// <copyright file="MuNormalClassTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the buffs and class mechanics of the "MU normal" game.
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
    /// The third different element in a row is powered, and the hits of one area spell count once.
    /// </summary>
    [Test]
    public void ElementalChain()
    {
        var chain = new MuNormalMechanics.ElementChain();

        Assert.That(chain.Register(SpellElement.Fire, Start), Is.False);
        Assert.That(chain.Register(SpellElement.Ice, Start.AddSeconds(1)), Is.False);
        Assert.That(chain.Register(SpellElement.Lightning, Start.AddSeconds(2)), Is.True);
        Assert.That(chain.Register(SpellElement.Lightning, Start.AddSeconds(2.05)), Is.True, "second target of the same cast");
        Assert.That(chain.Register(SpellElement.Fire, Start.AddSeconds(3)), Is.False);
        Assert.That(chain.Register(SpellElement.Fire, Start.AddSeconds(4)), Is.False, "the same element again");
    }

    /// <summary>
    /// Three alternations give a powered attack; repeating one kind gives nothing.
    /// </summary>
    [Test]
    public void ArcaneEdge()
    {
        var edge = new MuNormalMechanics.ArcaneEdge();
        var powered = Enumerable.Range(0, 9).Select(i => edge.Register(i % 2 == 1, (short)(i % 2), Start.AddSeconds(i))).ToList();
        Assert.That(powered, Is.EqualTo(new[] { false, false, false, false, true, false, false, false, true }));

        var same = new MuNormalMechanics.ArcaneEdge();
        Assert.That(Enumerable.Range(0, 9).Any(i => same.Register(false, 1, Start.AddSeconds(i))), Is.False);
    }

    /// <summary>
    /// Only the classes and styles without a mechanic get the factor.
    /// </summary>
    [TestCase((byte)0, 100, 100, 1.0)]
    [TestCase((byte)4, 100, 100, 1.0)]
    [TestCase((byte)12, 1000, 100, 1.12)]
    [TestCase((byte)12, 1000, 900, 1.0)]
    [TestCase((byte)16, 100, 100, 1.12)]
    [TestCase((byte)24, 100, 100, 1.12)]
    public void ClassFactor(byte classNumber, double strength, double energy, double expected)
    {
        Assert.That(MuNormalMechanics.GetClassFactor(new MuNormalConfiguration(), classNumber, strength, energy), Is.EqualTo(expected));
    }

    /// <summary>
    /// Every mechanic done well gives about a quarter more damage per second (the mixed Duel Master: 12 %).
    /// </summary>
    [Test]
    public void MechanicsGiveAQuarterMore()
    {
        var rules = new MuNormalConfiguration();

        Assert.That((2 + rules.ComboDamageFactor) / 3, Is.EqualTo(1.25).Within(0.01), "combo of 3 hits");
        Assert.That((2 + rules.ChainDamageFactor) / 3, Is.EqualTo(1.25).Within(0.01), "chain of 3 spells");
        Assert.That((5 + 1 + (5 * rules.MarkDamageFactor)) / 6, Is.EqualTo(1.25).Within(0.01), "5 marks and the finisher");
        Assert.That((3 + rules.ArcaneEdgeFactor) / 4, Is.EqualTo(1.125).Within(0.01), "3 charges and the powered attack");
    }

    /// <summary>
    /// An armor break lasts 4 seconds.
    /// </summary>
    [Test]
    public void ArmorBreakEnds()
    {
        var target = new Moq.Mock<IAttackable>().Object;

        MuNormalMechanics.BreakArmor(target, Start);

        Assert.That(MuNormalMechanics.GetDefenseFactor(target, Start.AddSeconds(3)), Is.EqualTo(0.85));
        Assert.That(MuNormalMechanics.GetDefenseFactor(target, Start.AddSeconds(5)), Is.EqualTo(1));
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
