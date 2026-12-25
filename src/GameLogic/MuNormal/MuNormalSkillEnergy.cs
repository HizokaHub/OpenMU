// <copyright file="MuNormalSkillEnergy.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// In the "MU normal" game, skills don't ask for energy, neither to learn them nor to use them.
/// </summary>
public static class MuNormalSkillEnergy
{
    /// <summary>
    /// Determines whether the requirement of a skill (or of the orb or scroll which teaches it) is waived for this player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="attribute">The required attribute.</param>
    /// <returns><c>True</c>, if the player does not need to fulfill it.</returns>
    public static bool IsWaived(Player player, AttributeDefinition? attribute)
        => attribute == Stats.TotalEnergy && MuNormalBuffs.GetRules(player) is not null;
}
