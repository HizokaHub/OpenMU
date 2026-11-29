// <copyright file="MobaF10PaceTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the pace of the F10 families: how long their fights last, without changing their duel power.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MobaF10PaceTests
{
    /// <summary>
    /// What the pace takes from the damage it gives to the life, so the product (the duel power) stays the same.
    /// </summary>
    /// <param name="pace">The pace.</param>
    [TestCase(-0.5)]
    [TestCase(0.0)]
    [TestCase(0.76)]
    public void PaceKeepsTheDuelPower(double pace)
    {
        var previous = MobaF10.PaceAt(MobaFamily.RageFighter, 18);
        try
        {
            MobaF10.SetPace(MobaFamily.RageFighter, pace, 18);
            var (damage, life) = MobaF10.PaceFactors(MobaFamily.RageFighter, 18);

            Assert.That(damage * life, Is.EqualTo(1.0).Within(1e-9));
            Assert.That(life, Is.EqualTo(Math.Exp(pace)).Within(1e-9));
        }
        finally
        {
            MobaF10.SetPace(MobaFamily.RageFighter, previous, 18);
        }
    }

    /// <summary>
    /// A pace set at one level of one family does not move the other levels or families.
    /// </summary>
    [Test]
    public void PaceBelongsToOneFamilyAndLevel()
    {
        var previous = MobaF10.PaceAt(MobaFamily.Summoner, 8);
        var neighbour = MobaF10.PaceAt(MobaFamily.Summoner, 9);
        var other = MobaF10.PaceAt(MobaFamily.Knight, 8);
        try
        {
            MobaF10.SetPace(MobaFamily.Summoner, previous + 0.3, 8);

            Assert.That(MobaF10.PaceAt(MobaFamily.Summoner, 8), Is.EqualTo(previous + 0.3).Within(1e-9));
            Assert.That(MobaF10.PaceAt(MobaFamily.Summoner, 9), Is.EqualTo(neighbour).Within(1e-9));
            Assert.That(MobaF10.PaceAt(MobaFamily.Knight, 8), Is.EqualTo(other).Within(1e-9));
        }
        finally
        {
            MobaF10.SetPace(MobaFamily.Summoner, previous, 8);
        }
    }
}
