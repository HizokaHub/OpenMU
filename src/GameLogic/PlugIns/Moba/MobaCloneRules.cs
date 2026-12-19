// <copyright file="MobaCloneRules.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// What a MOBA champion (the clone which plays a match) may not do: its items and gold belong to the match, so nothing of it may
/// reach real characters, and the match is played inside the arena.
/// </summary>
/// <remarks>
/// Trading and dropping items were already closed. The personal store together with a warp out of the arena was not: items bought
/// with match gold could be sold to a real character (2026-12-19).
/// </remarks>
public static class MobaCloneRules
{
    /// <summary>The message shown when a champion tries something which only a real character may do.</summary>
    public const string Message = "[MOBA] No disponible durante una partida.";

    /// <summary>
    /// Gets whether the champion may not move to the target map. Game masters can still move anywhere.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="target">The map the player wants to go to.</param>
    /// <returns><see langword="true"/> if the champion must stay on its map.</returns>
    public static bool BlocksLeavingTheArena(Player player, GameMapDefinition? target)
        => player.IsMobaClone
           && target is not null
           && target.Number != player.CurrentMap?.Definition.Number
           && player.SelectedCharacter?.CharacterStatus != CharacterStatus.GameMaster;
}
