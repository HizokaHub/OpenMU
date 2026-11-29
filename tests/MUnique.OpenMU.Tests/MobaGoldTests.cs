// <copyright file="MobaGoldTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the phase-based gold curve of the MOBA economy.
/// </summary>
[TestFixture]
public class MobaGoldTests
{
    /// <summary>Income grows with every phase.</summary>
    [Test]
    public void PhaseMultiplierGrowsWithPhase()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaGold.PhaseMultiplierOf(MobaShopTier.T1), Is.EqualTo(1.0));
            Assert.That(MobaGold.PhaseMultiplierOf(MobaShopTier.T2), Is.EqualTo(1.0));
            Assert.That(MobaGold.PhaseMultiplierOf(MobaShopTier.T3), Is.EqualTo(2.6));
        });
    }

    /// <summary>The gold earned by playing is stretched with the clock; the gold paid per level or per one-off event is not.</summary>
    /// <param name="reason">The gold source.</param>
    /// <param name="stretched">Whether it is stretched.</param>
    [TestCase("passive", true)]
    [TestCase("creep", true)]
    [TestCase("jungle", true)]
    [TestCase("champion", true)]
    [TestCase("assist", true)]
    [TestCase("levelup", false)]
    [TestCase("inhibitor", false)]
    public void OnlyTheGoldEarnedByPlayingIsStretched(string reason, bool stretched)
    {
        Assert.That(MobaGold.ClockStretchOf(reason), Is.EqualTo(stretched ? MobaGold.ClockStretchGold : 1.0));
    }
}
