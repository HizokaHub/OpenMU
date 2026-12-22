// <copyright file="MuNormalKundunTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the room of Kundun: his phases and the blessing of the server.
/// </summary>
[TestFixture]
public class MuNormalKundunTest
{
    /// <summary>
    /// The phases change at each quarter of his life and never go back.
    /// </summary>
    [Test]
    public void PhasesByQuarters()
    {
        Assert.That(MuNormalKundunRoom.GetPhase(1.0, 0), Is.EqualTo(1));
        Assert.That(MuNormalKundunRoom.GetPhase(0.75, 1), Is.EqualTo(2));
        Assert.That(MuNormalKundunRoom.GetPhase(0.5, 2), Is.EqualTo(3));
        Assert.That(MuNormalKundunRoom.GetPhase(0.25, 3), Is.EqualTo(4));
        Assert.That(MuNormalKundunRoom.GetPhase(1.0, 4), Is.EqualTo(4));
    }

    /// <summary>
    /// One hour for the first kill, ten minutes for each further one, at most two hours; after its end it starts over.
    /// </summary>
    [Test]
    public void ServerBlessingGrowsUpToTwoHours()
    {
        var vault = new MuNormalBossVault(null);
        var now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        Assert.That(vault.AddServerBlessing(now), Is.EqualTo(TimeSpan.FromHours(1)));
        Assert.That(vault.AddServerBlessing(now), Is.EqualTo(TimeSpan.FromMinutes(70)));
        for (var i = 0; i < 20; i++)
        {
            vault.AddServerBlessing(now);
        }

        Assert.That(vault.GetServerBlessing(now), Is.EqualTo(TimeSpan.FromHours(2)));
        Assert.That(vault.GetServerBlessing(now.AddHours(2)), Is.EqualTo(TimeSpan.Zero));
        Assert.That(vault.AddServerBlessing(now.AddHours(10)), Is.EqualTo(TimeSpan.FromHours(1)));
    }

    /// <summary>
    /// Kundun is the tenth boss; the Illusion of Kundun of Kalima stays, it has its own boxes.
    /// </summary>
    [Test]
    public void KundunIsProgrammedAndTheIllusionStays()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalKundunRoom.Order), Is.True);
        var illusion = new Mock<MonsterDefinition>();
        illusion.SetupAllProperties();
        illusion.Object.Number = MuNormalKundunRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(illusion.Object), Is.False);
    }
}
