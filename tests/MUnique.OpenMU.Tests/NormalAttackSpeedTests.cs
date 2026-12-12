// <copyright file="NormalAttackSpeedTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;

/// <summary>
/// Tests the attack speed table of the normal game.
/// </summary>
[TestFixture]
public class NormalAttackSpeedTests
{
    /// <summary>
    /// Without weapons or buffs the speed follows the table of the design.
    /// </summary>
    /// <param name="agility">The total agility.</param>
    /// <param name="expected">The expected speed.</param>
    [TestCase(20, 1)]
    [TestCase(1000, 41)]
    [TestCase(2000, 83)]
    [TestCase(3000, 124)]
    [TestCase(3001, 124)]
    [TestCase(16000, 139)]
    [TestCase(33000, 149)]
    [TestCase(65500, 160)]
    [TestCase(70000, 160)]
    public void SpeedOfAgility(int agility, int expected)
    {
        Assert.That(NormalAttackSpeed.Of(agility, 0), Is.EqualTo(expected));
    }

    /// <summary>
    /// Weapons and buffs add at most 40, so the maximum is 200.
    /// </summary>
    [Test]
    public void BonusIsCapped()
    {
        Assert.That(NormalAttackSpeed.Of(20, 25), Is.EqualTo(26));
        Assert.That(NormalAttackSpeed.Of(65500, 90), Is.EqualTo(200));
    }

    /// <summary>
    /// A point of agility never lowers the speed.
    /// </summary>
    [Test]
    public void NeverFalls()
    {
        var previous = 0.0;
        for (var agility = 0; agility <= 70000; agility++)
        {
            var speed = Math.Round(NormalAttackSpeed.FromAgility(agility));
            Assert.That(speed, Is.GreaterThanOrEqualTo(previous), $"agility {agility}");
            previous = speed;
        }
    }
}
