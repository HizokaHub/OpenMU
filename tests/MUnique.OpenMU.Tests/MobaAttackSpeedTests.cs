// <copyright file="MobaAttackSpeedTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the one attack speed of the MOBA champions (bots and players).
/// </summary>
[TestFixture]
public class MobaAttackSpeedTests
{
    /// <summary>
    /// The client of a player, with the number it receives, hits as often as the attack clock of a bot with the same speed factor.
    /// </summary>
    /// <param name="factor">The speed factor.</param>
    [TestCase(1.0)]
    [TestCase(0.75)]
    [TestCase(0.5)]
    [TestCase(0.42)]
    [TestCase(0.31)]
    public void PlayerHitsAsOftenAsTheBot(double factor)
    {
        var speed = MobaAttackSpeed.ClientSpeedFor(factor);
        var playSpeed = MobaAttackSpeed.ClientBaseSpeed + (MobaAttackSpeed.ClientSpeedPerPoint * speed);
        var player = playSpeed / MobaAttackSpeed.ClientBlowSecondsAtUnitSpeed;

        Assert.That(player, Is.EqualTo(MobaAttackSpeed.BlowsPerSecond(factor)).Within(1).Percent);
    }

    /// <summary>
    /// Every step of invested agility up to the maximum of a stat gives speed: no cap before the end of the curve.
    /// </summary>
    [Test]
    public void AllTheAgilityOfAStatGivesSpeed()
    {
        var before = 0;
        for (var agility = 0; agility <= 30_000; agility += 1_000)
        {
            var speed = MobaAttackSpeed.ClientSpeedFor(MobaAttackSpeed.AgilityFactor(agility));
            Assert.That(speed, Is.GreaterThan(before), $"agility {agility}");
            before = speed;
        }
    }

    /// <summary>
    /// The ends of the curve, and room above it for the speed of the pieces.
    /// </summary>
    [Test]
    public void EndsOfTheCurve()
    {
        Assert.That(MobaAttackSpeed.ClientSpeedFor(MobaAttackSpeed.AgilityFactor(0)), Is.EqualTo(44));
        Assert.That(MobaAttackSpeed.ClientSpeedFor(MobaAttackSpeed.AgilityFactor(30_000)), Is.EqualTo(150));
        Assert.That(MobaAttackSpeed.ClientSpeedFor(MobaAttackSpeed.AgilityFactor(30_000) / 1.25), Is.InRange(195, 210));
    }
}
