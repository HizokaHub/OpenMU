// <copyright file="MuNormalPvpZenPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// In the "MU normal" game, the killer of a player gets a part of the zen of the killed player.
/// Without <see cref="MuNormalFeaturePlugIn"/>, it does nothing.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: zen of player kills", Description = "The killer of a player gets a part of the zen of the killed player.")]
[Guid("C58D1F3A-7E24-4B9C-9A06-3F2E81D4B7A5")]
public class MuNormalPvpZenPlugIn : IAttackableGotKilledPlugIn
{
    /// <inheritdoc />
    public ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        if (killed is Player victim && (killer as Player ?? (killer as Monster)?.SummonedBy) is { } attacker)
        {
            MuNormalPvp.TransferZenOfKill(victim, attacker);
        }

        return ValueTask.CompletedTask;
    }
}
