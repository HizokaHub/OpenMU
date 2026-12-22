// <copyright file="MuNormalErohimTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the room of Erohim: his protectors and the guild blessing.
/// </summary>
[TestFixture]
public class MuNormalErohimTest
{
    /// <summary>
    /// Each protector alive takes a fifth off the damage on him.
    /// </summary>
    [Test]
    public void ProtectorsTakeAFifthEach()
    {
        Assert.That(MuNormalErohimRoom.GetDamageShare(0), Is.EqualTo(1).Within(1e-9));
        Assert.That(MuNormalErohimRoom.GetDamageShare(1), Is.EqualTo(0.8).Within(1e-9));
        Assert.That(MuNormalErohimRoom.GetDamageShare(4), Is.EqualTo(0.2).Within(1e-9));
    }

    /// <summary>
    /// The guild with the most damage together wins, also against a single stronger fighter.
    /// </summary>
    [Test]
    public void TheGuildWithTheMostDamageWins()
    {
        var winner = MuNormalGuildBlessing.GetWinner([("Alone", null, null, 50), ("One", 7u, null, 30), ("Two", 7u, null, 30)]);
        Assert.That(winner.GuildId, Is.EqualTo(7u));
    }

    /// <summary>
    /// Without a guild the party counts together.
    /// </summary>
    [Test]
    public void WithoutGuildThePartyWins()
    {
        var party = new object();
        var winner = MuNormalGuildBlessing.GetWinner([("Guilded", 7u, null, 50), ("One", null, party, 30), ("Two", null, party, 30)]);
        Assert.That(winner.GuildId, Is.Null);
        Assert.That(winner.Party, Is.SameAs(party));
    }

    /// <summary>
    /// The blessing is kept, renews and runs out.
    /// </summary>
    [Test]
    public void BlessingRenewsAndRunsOut()
    {
        var vault = new MuNormalBossVault(null);
        vault.SetGuildBlessing("Hero", 7200);
        vault.SetGuildBlessing("Hero", 7200);
        Assert.That(vault.GetGuildBlessingSeconds("Hero"), Is.EqualTo(7200));
        vault.Tick("Hero", 7200);
        Assert.That(vault.GetGuildBlessingSeconds("Hero"), Is.EqualTo(0));
    }

    /// <summary>
    /// The ninth boss of the order is Erohim, and his common version is gone from the maps.
    /// </summary>
    [Test]
    public void ErohimIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalErohimRoom.Order), Is.True);
        var erohim = new Mock<MonsterDefinition>();
        erohim.SetupAllProperties();
        erohim.Object.Number = MuNormalErohimRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(erohim.Object), Is.True);
    }
}
