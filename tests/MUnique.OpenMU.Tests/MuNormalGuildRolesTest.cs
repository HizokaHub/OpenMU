// <copyright file="MuNormalGuildRolesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Tests for the roles of a guild in the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalGuildRolesTest
{
    private const GuildPosition Master = GuildPosition.GuildMaster;
    private const GuildPosition Assistant = GuildPosition.AssistantMaster;
    private const GuildPosition Officer = GuildPosition.BattleMaster;
    private const GuildPosition Normal = GuildPosition.NormalMember;

    /// <summary>
    /// The officer expels only normal members, the assistant also officers, and nobody expels the guild master.
    /// </summary>
    [Test]
    public void WhoExpelsWhom()
    {
        Assert.That(MuNormalGuildRoles.CanKick(Officer, Normal, true), Is.True);
        Assert.That(MuNormalGuildRoles.CanKick(Officer, Officer, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Officer, Assistant, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Assistant, Officer, true), Is.True);
        Assert.That(MuNormalGuildRoles.CanKick(Assistant, Normal, true), Is.True);
        Assert.That(MuNormalGuildRoles.CanKick(Assistant, Assistant, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Assistant, Master, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Officer, Master, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Normal, Normal, true), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Master, Officer, true), Is.True);
    }

    /// <summary>
    /// Without the rules of the MU normal game, only the guild master does anything.
    /// </summary>
    [Test]
    public void WithoutTheRulesOnlyTheMasterActs()
    {
        Assert.That(MuNormalGuildRoles.CanKick(Assistant, Normal, false), Is.False);
        Assert.That(MuNormalGuildRoles.CanKick(Master, Normal, false), Is.True);
        Assert.That(MuNormalGuildRoles.CanAcceptMembers(Officer, false), Is.False);
        Assert.That(MuNormalGuildRoles.CanAcceptMembers(Master, false), Is.True);
        Assert.That(MuNormalGuildRoles.CanAcceptMembers(Officer, true), Is.True);
        Assert.That(MuNormalGuildRoles.CanAcceptMembers(Normal, true), Is.False);
    }

    /// <summary>
    /// A guild has one assistant and three officers, and the notice is for the master and the assistant.
    /// </summary>
    [Test]
    public void RolesHaveALimit()
    {
        var rules = new MuNormalConfiguration();
        GuildPosition[] roles = [Master, Assistant, Officer, Officer, Normal, Normal];
        Assert.That(MuNormalGuildRoles.CanAssign(Assistant, Normal, roles, rules), Is.False);
        Assert.That(MuNormalGuildRoles.CanAssign(Assistant, Assistant, roles, rules), Is.True);
        Assert.That(MuNormalGuildRoles.CanAssign(Officer, Normal, roles, rules), Is.True);
        Assert.That(MuNormalGuildRoles.CanAssign(Officer, Normal, [.. roles, Officer], rules), Is.False);
        Assert.That(MuNormalGuildRoles.CanAssign(Normal, Officer, roles, rules), Is.True);
        Assert.That(MuNormalGuildRoles.CanAssign(Officer, Master, roles, rules), Is.False);
        Assert.That(MuNormalGuildRoles.CanWriteNotice(Assistant), Is.True);
        Assert.That(MuNormalGuildRoles.CanWriteNotice(Officer), Is.False);
    }
}
