// <copyright file="MuNormalGuildRoles.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.Interfaces;

/// <summary>
/// The roles of a guild in the "MU normal" game: the guild master, one assistant (sub-leader) and a few battle masters (officers).
/// The guild master can do everything but leave the guild without disbanding it. The assistant and the officers invite and expel.
/// An officer expels only normal members, the assistant also the officers, and nobody expels the guild master.
/// </summary>
public static class MuNormalGuildRoles
{
    /// <summary>
    /// Gets the rules, if the guild roles of the "MU normal" game apply to this player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The rules, or <c>null</c>.</returns>
    public static MuNormalConfiguration? GetRules(Player player)
        => !player.IsMobaClone && player.GameContext.GetMuNormalRules() is { GuildRoles: true } rules ? rules : null;

    /// <summary>
    /// Determines whether the position may invite and accept new members.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <param name="rolesApply">Do the roles of the "MU normal" game apply?</param>
    /// <returns><c>true</c>, if it may.</returns>
    public static bool CanAcceptMembers(GuildPosition position, bool rolesApply)
        => position == GuildPosition.GuildMaster
           || (rolesApply && position is GuildPosition.AssistantMaster or GuildPosition.BattleMaster);

    /// <summary>
    /// Determines whether the position may write the notice of the guild.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <returns><c>true</c>, if it may.</returns>
    public static bool CanWriteNotice(GuildPosition position)
        => position is GuildPosition.GuildMaster or GuildPosition.AssistantMaster;

    /// <summary>
    /// Determines whether a member may expel another one.
    /// </summary>
    /// <param name="kicker">The position of the one who expels.</param>
    /// <param name="target">The position of the one who is expelled.</param>
    /// <param name="rolesApply">Do the roles of the "MU normal" game apply?</param>
    /// <returns><c>true</c>, if he may.</returns>
    public static bool CanKick(GuildPosition kicker, GuildPosition target, bool rolesApply)
    {
        if (kicker == GuildPosition.GuildMaster)
        {
            return true;
        }

        if (!rolesApply || target is GuildPosition.GuildMaster or GuildPosition.Undefined)
        {
            return false;
        }

        return kicker switch
        {
            GuildPosition.AssistantMaster => target is GuildPosition.NormalMember or GuildPosition.BattleMaster,
            GuildPosition.BattleMaster => target == GuildPosition.NormalMember,
            _ => false,
        };
    }

    /// <summary>
    /// Determines whether the guild master may give this role to a member, counting the roles the others already have.
    /// </summary>
    /// <param name="newRole">The role to give.</param>
    /// <param name="currentRole">The current role of the member.</param>
    /// <param name="roles">The roles of all members of the guild.</param>
    /// <param name="rules">The rules.</param>
    /// <returns><c>true</c>, if it can be given.</returns>
    public static bool CanAssign(GuildPosition newRole, GuildPosition currentRole, IEnumerable<GuildPosition> roles, MuNormalConfiguration rules)
    {
        if (currentRole is GuildPosition.GuildMaster or GuildPosition.Undefined)
        {
            return false;
        }

        var list = roles.ToList();
        return newRole switch
        {
            GuildPosition.NormalMember => true,
            GuildPosition.AssistantMaster => currentRole == GuildPosition.AssistantMaster || list.Count(r => r == GuildPosition.AssistantMaster) < rules.GuildAssistants,
            GuildPosition.BattleMaster => currentRole == GuildPosition.BattleMaster || list.Count(r => r == GuildPosition.BattleMaster) < rules.GuildOfficers,
            _ => false,
        };
    }
}
