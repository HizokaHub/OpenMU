// <copyright file="MuNormalClassTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Entities;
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
    /// With the combo, a Blade Master does about a quarter more than hitting only with Death Stab, and every
    /// combo is better than that.
    /// </summary>
    [Test]
    public void ComboBeatsDeathStab()
    {
        var finisher = new MuNormalConfiguration().ComboDamageFactor;
        const double Slash = 1.0, Twisting = 1.1, Rageful = 1.2, DeathStab = 1.3;

        Assert.That((Slash + Rageful + (DeathStab * finisher)) / 3 / DeathStab, Is.InRange(1.2, 1.3));
        Assert.That((Slash + Twisting + (Rageful * finisher)) / 3, Is.GreaterThan(DeathStab * 1.1), "the weakest combo");
    }

    /// <summary>
    /// The skills of a class are in steps of 10 %.
    /// </summary>
    [TestCase(23, 1.0)]
    [TestCase(41, 1.1)]
    [TestCase(42, 1.2)]
    [TestCase(43, 1.3)]
    [TestCase(232, 1.4)]
    [TestCase(9999, 1.0)]
    public void SkillSteps(short number, double factor)
    {
        var skill = new SkillEntry { Skill = new DataModel.Configuration.Skill { Number = number } };

        Assert.That(MuNormalCombat.GetSkillFactor(new MuNormalConfiguration(), skill), Is.EqualTo(factor).Within(0.0001));
    }

    /// <summary>
    /// A Magic Gladiator uses the strength for sword skills and the energy for spells.
    /// </summary>
    [Test]
    public void MagicGladiatorStatFollowsTheSkill()
    {
        var rules = new MuNormalConfiguration();
        var strong = new StatPoints(65500, 65500, 0, 100, 0);

        Assert.That(MuNormalCombat.GetStatDamage(rules, 12, strong, false), Is.GreaterThan(MuNormalCombat.GetStatDamage(rules, 12, strong, true) * 10));
    }

    /// <summary>
    /// The curses of the Summoner always land with the new rules.
    /// </summary>
    [Test]
    public void CurseChanceOfOthersIsUnchanged()
    {
        var caster = new Moq.Mock<IAttacker>().Object;

        Assert.That(MuNormalBuffs.GetChance(caster, MuNormalBuffs.Innovation, 0.2f), Is.EqualTo(0.2f), "not a player");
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

    /// <summary>
    /// A large potion gives back 10 % of the life against monsters and 1 % while fighting players.
    /// </summary>
    [TestCase(1.0, false, 0.1)]
    [TestCase(1.0, true, 0.01)]
    [TestCase(0.4, false, 0.04)]
    public void PotionShare(double size, bool isFighting, double expected)
    {
        Assert.That(MuNormalCombat.GetPotionShare(new MuNormalConfiguration(), size, isFighting), Is.EqualTo(expected).Within(0.0001));
    }

    /// <summary>
    /// The fight between two players is remembered for ten seconds.
    /// </summary>
    [Test]
    public async ValueTask PlayerFightIsRememberedAsync()
    {
        var first = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var second = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        Assert.That(MuNormalCombat.IsFightingPlayer(first, Start), Is.False);

        MuNormalCombat.NotePlayerFight(first, second, Start);

        Assert.That(MuNormalCombat.IsFightingPlayer(second, Start.AddSeconds(9)), Is.True);
        Assert.That(MuNormalCombat.IsFightingPlayer(first, Start.AddSeconds(11)), Is.False);
    }

    /// <summary>
    /// The duel balance takes the classes at the progress of the attacker and the length at the middle of both.
    /// </summary>
    [Test]
    public void DuelFactorIsInterpolated()
    {
        static string Row(int progress, double length, double knightAgainstWizard)
        {
            var pairs = Enumerable.Repeat("1", 49).ToArray();
            pairs[7] = knightAgainstWizard.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return $"{progress}:{length.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{string.Join(',', pairs)}";
        }

        var rules = new MuNormalConfiguration { DuelTable = Row(100, 1, 1) + ";" + Row(300, 2, 2) };

        Assert.That(MuNormalCombat.GetDuelFactor(rules, 4, 0, 200, 200), Is.EqualTo(1.5 * 1.5).Within(0.0001));
        Assert.That(MuNormalCombat.GetDuelFactor(rules, 4, 0, 50, 50), Is.EqualTo(1).Within(0.0001));
        Assert.That(MuNormalCombat.GetDuelFactor(rules, 6, 0, 300, 100), Is.EqualTo(1.5 * 2).Within(0.0001), "the classes at 300, the length at 200");
        Assert.That(MuNormalCombat.GetDuelFactor(new MuNormalConfiguration { DuelTable = string.Empty }, 4, 0, 200, 200), Is.EqualTo(1));
    }

    /// <summary>
    /// The default table is complete, from a new character to a full one.
    /// </summary>
    [Test]
    public void DefaultDuelTableIsComplete()
    {
        var rows = new MuNormalConfiguration().DuelTable.Split(';');

        Assert.That(rows.Length, Is.GreaterThan(40));
        Assert.That(rows.All(row => row.Split(':').Length == 3 && row.Split(':')[2].Split(',').Length == 49), Is.True);
        Assert.That(rows[^1], Does.StartWith("53200:"));
    }
}
