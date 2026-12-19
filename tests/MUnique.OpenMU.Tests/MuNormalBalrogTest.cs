// <copyright file="MuNormalBalrogTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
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
    /// A free entry has the level of the event which fits the character.
    /// </summary>
    /// <param name="level">The level of the character.</param>
    /// <param name="isSpecial">Whether it's a special class.</param>
    /// <param name="isMaster">Whether it's a master.</param>
    /// <param name="expected">The expected level of the ticket, or -1 if no event fits.</param>
    [TestCase(30, false, false, 1)]
    [TestCase(90, false, false, 2)]
    [TestCase(70, true, false, 2)]
    [TestCase(400, false, false, 2)]
    [TestCase(400, false, true, 3)]
    [TestCase(5, false, false, -1)]
    public void TicketFitsTheCharacter(int level, bool isSpecial, bool isMaster, int expected)
    {
        var ticket = new Mock<ItemDefinition>().Object;
        var events = new[]
        {
            Event(ticket, 1, 15, 80, 10, 60),
            Event(ticket, 2, 81, 400, 61, 400),
            Event(ticket, 3, 0, 400, 0, 400, true),
        };

        Assert.That(MuNormalEventTickets.GetTicketLevel(events, ticket, level, isSpecial, isMaster) ?? -1, Is.EqualTo(expected));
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
        Assert.That(MuNormalBossSchedule.IsProgrammed(3), Is.False);
        Assert.That(MuNormalBossSchedule.GetTitle(2), Is.EqualTo(MuNormalBossSchedule.Names[1]));
        var balrog = new Mock<MonsterDefinition>();
        balrog.SetupAllProperties();
        balrog.Object.Number = 38;
        Assert.That(MuNormalBosses.IsReplacedByRoom(balrog.Object), Is.True);
    }

    private static MiniGameDefinition Event(ItemDefinition ticket, int ticketLevel, int minimum, int maximum, int specialMinimum, int specialMaximum, bool master = false)
    {
        var definition = new Mock<MiniGameDefinition>();
        definition.SetupAllProperties();
        definition.Object.TicketItem = ticket;
        definition.Object.TicketItemLevel = ticketLevel;
        definition.Object.MinimumCharacterLevel = minimum;
        definition.Object.MaximumCharacterLevel = maximum;
        definition.Object.MinimumSpecialCharacterLevel = specialMinimum;
        definition.Object.MaximumSpecialCharacterLevel = specialMaximum;
        definition.Object.RequiresMasterClass = master;
        return definition.Object;
    }
}
