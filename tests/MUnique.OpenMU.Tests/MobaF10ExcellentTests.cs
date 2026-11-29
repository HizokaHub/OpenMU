// <copyright file="MobaF10ExcellentTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the excellent hit under F10: every champion rolls the same chance and its own chance is an expected value inside the damage factor.
/// </summary>
[TestFixture]
public class MobaF10ExcellentTests
{
    /// <summary>
    /// The factor times the expected value of the reference roll is the expected value of the champion's own chance.
    /// </summary>
    /// <param name="chance">The chance of the champion.</param>
    [TestCase(0.0)]
    [TestCase(0.11)]
    [TestCase(0.20)]
    [TestCase(0.35)]
    public void FactorAndReferenceRollGiveTheExpectedDamageOfTheChampion(double chance)
    {
        var extra = MobaF10.ExcellentMultiplier - 1.0;

        var expected = MobaF10.ExcellentRatioOf(chance) * (1.0 + (MobaF10.ExcellentReference * extra));

        Assert.That(expected, Is.EqualTo(1.0 + (chance * extra)).Within(1e-9));
    }

    /// <summary>
    /// The chance stays capped.
    /// </summary>
    [Test]
    public void ChanceIsCapped()
        => Assert.That(MobaF10.ExcellentRatioOf(0.9), Is.EqualTo(MobaF10.ExcellentRatioOf(MobaCombatStats.MaxExcellentHitChance)).Within(1e-9));
}
