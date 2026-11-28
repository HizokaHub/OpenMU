// <copyright file="MobaBotTurretTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests which enemy minions a MOBA bot may hit while it waits for its wave under an enemy turret (reach 7).
/// </summary>
[TestFixture]
public class MobaBotTurretTests
{
    /// <summary>
    /// A minion already in range is hit from where the bot stands, even if the minion is inside the turret's reach.
    /// </summary>
    [TestCase(9, 5, 4.5, 6)]
    [TestCase(9, 2, 8, 2)]
    public void HitsMinionAlreadyInRange(double botToTurret, double botToMinion, double minionToTurret, int botRange)
    {
        Assert.That(MobaBotPlayer.MayHitWhileWaiting(botToTurret, botToMinion, minionToTurret, false, botRange, 7), Is.True);
    }

    /// <summary>
    /// A bot walks to a minion only when it is 9 tiles or more from the turret and short of the lane limit.
    /// </summary>
    [TestCase(9, true, true)]
    [TestCase(8.5, true, false)]
    [TestCase(11, false, false)]
    public void WalksOnlyToMinionsAwayFromTheTurret(double minionToTurret, bool shortOfLimit, bool expected)
    {
        Assert.That(MobaBotPlayer.MayHitWhileWaiting(10, 6, minionToTurret, shortOfLimit, 2, 7), Is.EqualTo(expected));
    }

    /// <summary>
    /// A bot inside the turret's reach leaves it first, and minions further than 12 tiles are ignored.
    /// </summary>
    [TestCase(7, 2)]
    [TestCase(10, 12.5)]
    public void IgnoresMinionsFromInsideReachOrTooFar(double botToTurret, double botToMinion)
    {
        Assert.That(MobaBotPlayer.MayHitWhileWaiting(botToTurret, botToMinion, 15, true, 6, 7), Is.False);
    }
}
