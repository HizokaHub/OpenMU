// <copyright file="MuNormalBosses.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The bosses of the "MU normal" game: the ten designed ones, and every monster which takes very long to respawn.
/// They don't follow the table of the hunting monsters, don't use up the hunting hours of the day and drop their loot in full.
/// </summary>
public static class MuNormalBosses
{
    private static readonly TimeSpan LongRespawnDelay = TimeSpan.FromMinutes(10);

    private static readonly HashSet<short> Numbers = new()
    {
        25, // Ice Queen
        38, // Balrog
        49, // Hydra
        59, // Zaikan
        309, // Hell Maine
        77, // Dark Phoenix
        76, // Shield of the Dark Phoenix
        459, // Selupan
        44, // Red Dragon
        295, // Erohim
        275, // Kundun
    };

    /// <summary>
    /// Determines whether the monster is a boss.
    /// </summary>
    /// <param name="monster">The definition of the monster.</param>
    /// <returns><c>true</c>, if it's a boss.</returns>
    public static bool IsBoss(MonsterDefinition monster)
        => Numbers.Contains(monster.Number) || monster.RespawnDelay >= LongRespawnDelay;
}
