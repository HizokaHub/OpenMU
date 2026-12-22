// <copyright file="MuNormalIceRing.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The ice ring of the Ice Queen: which tiles it hits and how they are marked on the ground. The rule of the hit
/// and the marks come from the same place, so what is marked is what hurts.
/// </summary>
public static class MuNormalIceRing
{
    /// <summary>
    /// The reach of the near ring, in tiles.
    /// </summary>
    public const int NearReach = 3;

    /// <summary>
    /// The reach of the far ring, in tiles.
    /// </summary>
    public const int FarReach = 7;

    private static readonly IReadOnlyList<(int X, int Y, int Radius)> NearSquares = Cover(true);

    private static readonly IReadOnlyList<(int X, int Y, int Radius)> FarSquares = Cover(false);

    /// <summary>
    /// Gets whether a distance from the Ice Queen is inside the ring.
    /// </summary>
    /// <param name="distance">The distance in tiles.</param>
    /// <param name="isNear">Whether the near ring is the one which hits; otherwise the far one.</param>
    /// <returns><c>true</c> if it hits.</returns>
    public static bool IsHit(double distance, bool isNear) => isNear ? distance <= NearReach : distance > NearReach && distance <= FarReach;

    /// <summary>
    /// Gets the ring as squares, which is how the client draws the ground. They cover exactly the tiles which hit.
    /// </summary>
    /// <param name="center">The place of the Ice Queen.</param>
    /// <param name="isNear">Whether it's the near ring.</param>
    /// <param name="isBurning">Whether it hits already; otherwise it's only announced.</param>
    /// <returns>The marks, which are drawn blue like the ice.</returns>
    public static IReadOnlyList<GroundFire> Show(Point center, bool isNear, bool isBurning)
    {
        var marks = new List<GroundFire>();
        foreach (var (x, y, radius) in isNear ? NearSquares : FarSquares)
        {
            var column = center.X + x;
            var row = center.Y + y;
            if (column is >= 0 and <= byte.MaxValue && row is >= 0 and <= byte.MaxValue)
            {
                marks.Add(new GroundFire((byte)column, (byte)row, (byte)radius, isBurning, true));
            }
        }

        return marks;
    }

    private static IReadOnlyList<(int X, int Y, int Radius)> Cover(bool isNear)
    {
        var remaining = new HashSet<(int X, int Y)>();
        for (var x = -FarReach; x <= FarReach; x++)
        {
            for (var y = -FarReach; y <= FarReach; y++)
            {
                if (IsHit(Math.Sqrt((x * x) + (y * y)), isNear))
                {
                    remaining.Add((x, y));
                }
            }
        }

        // A packet holds few marks, so the ring is cut into the biggest squares which fit inside it.
        var squares = new List<(int X, int Y, int Radius)>();
        while (remaining.Count > 0)
        {
            var best = remaining
                .OrderBy(t => t.X)
                .ThenBy(t => t.Y)
                .Select(t => (t.X, t.Y, Radius: GetBiggestRadius(remaining, t)))
                .MaxBy(s => s.Radius);
            squares.Add(best);
            for (var x = best.X - best.Radius; x <= best.X + best.Radius; x++)
            {
                for (var y = best.Y - best.Radius; y <= best.Y + best.Radius; y++)
                {
                    remaining.Remove((x, y));
                }
            }
        }

        return squares;
    }

    private static int GetBiggestRadius(HashSet<(int X, int Y)> tiles, (int X, int Y) center)
    {
        var radius = 0;
        while (Fits(tiles, center, radius + 1))
        {
            radius++;
        }

        return radius;
    }

    private static bool Fits(HashSet<(int X, int Y)> tiles, (int X, int Y) center, int radius)
    {
        for (var x = center.X - radius; x <= center.X + radius; x++)
        {
            for (var y = center.Y - radius; y <= center.Y + radius; y++)
            {
                if (!tiles.Contains((x, y)))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
