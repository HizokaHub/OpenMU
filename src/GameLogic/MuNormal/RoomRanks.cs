// <copyright file="RoomRanks.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// The eight ranks which separate players into rooms of events and bosses.
/// With at least one reset the number of resets decides, otherwise the level.
/// </summary>
public static class RoomRanks
{
    /// <summary>
    /// The highest rank.
    /// </summary>
    public const int Highest = 8;

    private static readonly int[] MinimumResets = [1, 6, 21, 41, 61, 91];

    /// <summary>
    /// Gets the rank of a character.
    /// </summary>
    /// <param name="resets">The number of resets.</param>
    /// <param name="level">The level.</param>
    /// <returns>The rank, from 1 to <see cref="Highest"/>.</returns>
    public static int GetRank(int resets, int level)
    {
        if (resets <= 0)
        {
            return level <= 200 ? 1 : 2;
        }

        var rank = 2;
        foreach (var minimum in MinimumResets)
        {
            if (resets >= minimum)
            {
                rank++;
            }
        }

        return rank;
    }
}
