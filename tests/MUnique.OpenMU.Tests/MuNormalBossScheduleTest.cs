// <copyright file="MuNormalBossScheduleTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>The calendar of the ten bosses, the room ranks and the raffle.</summary>
[TestFixture]
public class MuNormalBossScheduleTest
{
    /// <summary>One boss per hour, and each one returns ten hours later.</summary>
    [Test]
    public void EachBossReturnsEveryTenHours()
    {
        var start = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc);
        var day = Enumerable.Range(0, 10).Select(h => MuNormalBossSchedule.GetBoss(start.AddHours(h))).ToList();

        Assert.That(day, Is.Unique);
        Assert.That(MuNormalBossSchedule.GetBoss(start.AddHours(10)), Is.EqualTo(day[0]));
    }

    /// <summary>Beginners have no room; veterans have the two extra ones.</summary>
    [Test]
    public void RanksStartAtLevelThirtyAndEndWithVeterans()
    {
        Assert.That(MuNormalBossSchedule.GetRank(0, 29), Is.Zero);
        Assert.That(MuNormalBossSchedule.GetRank(0, 30), Is.GreaterThan(0));
        Assert.That(MuNormalBossSchedule.GetRank(300, 1), Is.EqualTo(9));
        Assert.That(MuNormalBossSchedule.GetRank(600, 1), Is.EqualTo(10));
    }

    /// <summary>The prize of the raffle falls in proportion to the damage.</summary>
    [Test]
    public void RaffleFollowsDamage()
    {
        var damage = new[] { ("a", 75.0), ("b", 25.0) };

        Assert.That(MuNormalBossSchedule.Raffle(damage, 0.74), Is.EqualTo("a"));
        Assert.That(MuNormalBossSchedule.Raffle(damage, 0.76), Is.EqualTo("b"));
    }
}
