// <copyright file="MuNormalBalrogTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests for the room of the Balrog: his fire, the free entries and the damage buff.
/// </summary>
[TestFixture]
public class MuNormalBalrogTest
{
    private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A patch of fire is announced first and burns afterwards, in a square around its center.
    /// </summary>
    [Test]
    public void FireBurnsAfterItsWarning()
    {
        var fire = new MuNormalFirePatches();
        Assert.That(fire.TryAdd(new Point(30, 212), Now, 14), Is.True);
        Assert.That(fire.IsBurning(new Point(30, 212), Now), Is.False);
        var later = Now + MuNormalFirePatches.Warning;
        Assert.That(fire.IsBurning(new Point(31, 213), later), Is.True);
        Assert.That(fire.IsBurning(new Point(32, 212), later), Is.False);
    }

    /// <summary>
    /// The fire stays; with too much of it, the oldest patch goes out. A burning place gets no second patch.
    /// </summary>
    [Test]
    public void OnlyTheOldestFireGoesOut()
    {
        var fire = new MuNormalFirePatches();
        fire.TryAdd(new Point(20, 200), Now, 2);
        Assert.That(fire.TryAdd(new Point(21, 200), Now, 2), Is.False);
        fire.TryAdd(new Point(30, 200), Now, 2);
        fire.TryAdd(new Point(40, 200), Now, 2);
        var later = Now.AddHours(1);
        Assert.That(fire.Count, Is.EqualTo(2));
        Assert.That(fire.IsBurning(new Point(20, 200), later), Is.False);
        Assert.That(fire.IsBurning(new Point(30, 200), later), Is.True);
    }

    /// <summary>
    /// A normal ticket only fits the event of its level; a prize ticket fits any.
    /// </summary>
    [Test]
    public void PrizeTicketFitsAnyLevel()
    {
        var ticket = new Mock<Item>();
        ticket.SetupAllProperties();
        ticket.Object.Level = 1;
        Assert.That(MuNormalEventTickets.FitsEvent(ticket.Object, 1), Is.True);
        Assert.That(MuNormalEventTickets.FitsEvent(ticket.Object, 3), Is.False);
        MuNormalEventTickets.MarkAsPrize(ticket.Object);
        Assert.That(MuNormalEventTickets.FitsEvent(ticket.Object, 3), Is.True);
    }

    /// <summary>
    /// The damage buff renews its time and runs out.
    /// </summary>
    [Test]
    public void DamageBuffRunsOut()
    {
        var vault = new MuNormalBossVault(null);
        vault.SetDamageBuff("Hero", 3600);
        vault.SetDamageBuff("Hero", 3600);
        Assert.That(vault.GetDamageBuffSeconds("Hero"), Is.EqualTo(3600));
        vault.Tick("Hero", 3000);
        Assert.That(vault.GetDamageBuffSeconds("Hero"), Is.EqualTo(600));
        Assert.That(vault.GetExperienceBuffSeconds("Hero"), Is.EqualTo(0));
        vault.Tick("Hero", 600);
        Assert.That(vault.GetDamageBuffSeconds("Hero"), Is.EqualTo(0));
    }

    /// <summary>
    /// The second boss of the order is the Balrog, and his common versions are gone from the maps.
    /// </summary>
    [Test]
    public void BalrogIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(2), Is.True);
        Assert.That(MuNormalBossSchedule.IsProgrammed(10), Is.False);
        Assert.That(MuNormalBossSchedule.GetTitle(2), Is.EqualTo(MuNormalBossSchedule.Names[1]));
        var balrog = new Mock<MonsterDefinition>();
        balrog.SetupAllProperties();
        balrog.Object.Number = 38;
        Assert.That(MuNormalBosses.IsReplacedByRoom(balrog.Object), Is.True);
    }
}
