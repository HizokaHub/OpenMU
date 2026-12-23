// <copyright file="MuNormalRedDragonTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests for the room of the Red Dragon.
/// </summary>
[TestFixture]
public class MuNormalRedDragonTest
{
    /// <summary>
    /// He takes off at 80, 60, 40 and 20 % of his life, not before.
    /// </summary>
    [Test]
    public void TakesOffEveryFifthOfHisLife()
    {
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(1.0), Is.EqualTo(0));
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(0.81), Is.EqualTo(0));
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(0.80), Is.EqualTo(1));
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(0.55), Is.EqualTo(2));
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(0.2), Is.EqualTo(4));
        Assert.That(MuNormalRedDragonRoom.GetDueFlights(0.01), Is.EqualTo(4));
    }

    /// <summary>
    /// More fighters bring more small dragons; later flights throw more lines of fire.
    /// </summary>
    [Test]
    public void FlightsGrowWithFightersAndTime()
    {
        Assert.That(MuNormalRedDragonRoom.GetHelperCount(1), Is.EqualTo(4));
        Assert.That(MuNormalRedDragonRoom.GetHelperCount(10), Is.EqualTo(7));
        Assert.That(MuNormalRedDragonRoom.GetFireLines(1), Is.EqualTo(3));
        Assert.That(MuNormalRedDragonRoom.GetFireLines(4), Is.EqualTo(6));
        Assert.That(MuNormalRedDragonRoom.GetFireLines(9), Is.EqualTo(6));
    }

    /// <summary>
    /// The eighth boss of the order is the Red Dragon, his common version is gone and the title is kept in the vault.
    /// </summary>
    [Test]
    public void RedDragonIsProgrammedAndTheTitleLasts()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalRedDragonRoom.Order), Is.True);
        Assert.That(MuNormalBossSchedule.GetBoss(new DateTime(1, 1, 1, 7, 0, 0, DateTimeKind.Utc)), Is.EqualTo(8));
        var dragon = new Mock<MonsterDefinition>();
        dragon.SetupAllProperties();
        dragon.Object.Number = MuNormalRedDragonRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(dragon.Object), Is.True);

        var vault = new MuNormalBossVault(null);
        Assert.That(vault.GetDragonSlayerSeconds("Ana"), Is.EqualTo(0));
        vault.SetDragonSlayer("Ana", 72 * 3600);
        Assert.That(vault.GetDragonSlayerSeconds("Ana"), Is.EqualTo(72 * 3600));
        vault.Tick("Ana", 3600);
        Assert.That(vault.GetDragonSlayerSeconds("Ana"), Is.EqualTo(71 * 3600));
        vault.Tick("Ana", 71 * 3600);
        Assert.That(vault.GetDragonSlayerSeconds("Ana"), Is.EqualTo(0));
    }

    /// <summary>
    /// Only the rooms of the Red Dragon are open to attacks between players.
    /// </summary>
    [Test]
    public void OnlyTheDragonRoomIsPvp()
    {
        Assert.That(MuNormalBossRoom.IsPvpMap(null), Is.False);
    }

    /// <summary>
    /// Every tile which hits fits into the packet which shows it.
    /// </summary>
    [Test]
    public void EveryLineOfFireIsShown()
    {
        var lines = new MuNormalBurstLines();
        var center = new Point(100, 100);
        var count = MuNormalRedDragonRoom.GetFireLines(4);
        var now = DateTime.UtcNow;
        lines.Mark(center, MuNormalBurstLines.GetAngles(center, [], count, 0), now);

        Assert.That(lines.Show(now), Has.Count.LessThanOrEqualTo(MuNormalBurstLines.MaximumTiles));
    }

    /// <summary>
    /// A player whose client is still loading the room (on no map, not alive yet) stays in the room.
    /// </summary>
    [Test]
    public void LoadingTheRoomIsNotLeavingIt()
    {
        Assert.That(MuNormalBossRoom.HasLeft(null, false, null!), Is.False);
    }
}
