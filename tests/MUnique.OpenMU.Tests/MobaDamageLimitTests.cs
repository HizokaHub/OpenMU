// <copyright file="MobaDamageLimitTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the two damage limits of the MOBA: the per-hit cap and the burst brake against groups.
/// </summary>
[TestFixture]
public class MobaDamageLimitTests
{
    /// <summary>
    /// Under the cap a hit counts in full; above it, only the given share of the excess counts.
    /// </summary>
    /// <param name="damage">The damage.</param>
    /// <param name="share">The share of the excess which counts.</param>
    /// <param name="expected">The expected damage.</param>
    [TestCase(299, 0.35, 299)]
    [TestCase(300, 0.35, 300)]
    [TestCase(600, 0.35, 405)]
    [TestCase(600, 0.0, 300)]
    [TestCase(600, 1.0, 600)]
    public void TheCapKeepsPartOfTheExcess(int damage, double share, int expected)
    {
        Assert.That(MobaDefense.CapHit(damage, 300, share), Is.EqualTo(expected));
    }

    /// <summary>
    /// A hit which invests more always takes more life, even above the cap.
    /// </summary>
    [Test]
    public void MoreDamageAlwaysCounts()
    {
        var before = 0;
        for (var damage = 1; damage <= 2000; damage += 10)
        {
            var counted = MobaDefense.CapHit(damage, 300, 0.35);
            Assert.That(counted, Is.GreaterThan(before));
            before = counted;
        }
    }

    /// <summary>
    /// The brake does not act against one champion, acts in full against a real group, and in between it grows with the share of the others.
    /// </summary>
    /// <param name="biggest">The damage of the biggest attacker.</param>
    /// <param name="total">The damage of all of them.</param>
    /// <param name="expected">The expected weight.</param>
    [TestCase(1000, 1000, 0.0)]
    [TestCase(950, 1000, 0.2)]
    [TestCase(875, 1000, 0.5)]
    [TestCase(750, 1000, 1.0)]
    [TestCase(400, 1000, 1.0)]
    [TestCase(0, 0, 0.0)]
    public void TheBrakeActsAgainstGroups(double biggest, double total, double expected)
    {
        Assert.That(MobaDefense.GroupBrakeWeight(biggest, total), Is.EqualTo(expected).Within(0.001));
    }
}
