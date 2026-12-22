// <copyright file="MuNormalDarkPhoenixTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests for the room of the Dark Phoenix.
/// </summary>
[TestFixture]
public class MuNormalDarkPhoenixTest
{
    /// <summary>
    /// Her zones are marked first and explode once; born again, she marks twice as many.
    /// </summary>
    [Test]
    public void BombsExplodeOnce()
    {
        Assert.That(MuNormalDarkPhoenixRoom.GetZoneCount(false), Is.EqualTo(3));
        Assert.That(MuNormalDarkPhoenixRoom.GetZoneCount(true), Is.EqualTo(6));
        Assert.That(MuNormalBombZones.Covers(new Point(10, 10), new Point(12, 8)), Is.True);
        Assert.That(MuNormalBombZones.Covers(new Point(10, 10), new Point(13, 10)), Is.False);

        var now = DateTime.UtcNow;
        var zones = new MuNormalBombZones();
        zones.Mark([new Point(10, 10)], now);
        Assert.That(zones.TryHit(now), Is.Null);
        Assert.That(zones.TryHit(now + MuNormalBombZones.Warning), Has.Count.EqualTo(1));
        Assert.That(zones.TryHit(now + MuNormalBombZones.Warning), Is.Null);
        Assert.That(zones.Show(now + MuNormalBombZones.Warning + MuNormalBombZones.Flash), Is.Empty);
    }

    /// <summary>
    /// The sixth boss of the order is the Dark Phoenix, and her common version is gone from the maps.
    /// </summary>
    [Test]
    public void DarkPhoenixIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalDarkPhoenixRoom.Order), Is.True);
        var phoenix = new Mock<MonsterDefinition>();
        phoenix.SetupAllProperties();
        phoenix.Object.Number = MuNormalDarkPhoenixRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(phoenix.Object), Is.True);
    }
}
