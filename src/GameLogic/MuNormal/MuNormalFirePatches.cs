// <copyright file="MuNormalFirePatches.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The fire which the Balrog leaves on the ground. A patch is a square which is announced first and then burns
/// until the fight ends. Only when there are too many, the oldest one goes out.
/// The clock of the room and the death of the boss come from different threads, so every access is locked.
/// </summary>
public sealed class MuNormalFirePatches
{
    /// <summary>
    /// How many tiles a patch reaches to each side of its center.
    /// </summary>
    public const byte Radius = 1;

    /// <summary>
    /// The time between the announcement of a patch and its burning.
    /// </summary>
    public static readonly TimeSpan Warning = TimeSpan.FromSeconds(2);

    private readonly List<(Point Center, DateTime BurnsAt)> _patches = new();

    /// <summary>
    /// Gets the number of patches on the ground.
    /// </summary>
    public int Count
    {
        get
        {
            lock (this._patches)
            {
                return this._patches.Count;
            }
        }
    }

    /// <summary>
    /// Puts a new patch on the ground, if the place isn't on fire already.
    /// </summary>
    /// <param name="center">The center.</param>
    /// <param name="utcNow">The current time.</param>
    /// <param name="maximum">The most patches which stay.</param>
    /// <returns><c>true</c>, if the patch was added.</returns>
    public bool TryAdd(Point center, DateTime utcNow, int maximum)
    {
        lock (this._patches)
        {
            if (this._patches.Any(p => Covers(p.Center, center)))
            {
                return false;
            }

            this._patches.Add((center, utcNow + Warning));
            while (this._patches.Count > Math.Max(1, maximum))
            {
                this._patches.RemoveAt(0);
            }

            return true;
        }
    }

    /// <summary>
    /// Determines whether a point burns.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="utcNow">The current time.</param>
    /// <returns><c>true</c>, if it does.</returns>
    public bool IsBurning(Point point, DateTime utcNow)
    {
        lock (this._patches)
        {
            return this._patches.Any(p => utcNow >= p.BurnsAt && Covers(p.Center, point));
        }
    }

    /// <summary>
    /// Gets the patches as they are shown to the players.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The patches.</returns>
    public IReadOnlyList<GroundFire> Show(DateTime utcNow)
    {
        lock (this._patches)
        {
            return this._patches.Select(p => new GroundFire(p.Center.X, p.Center.Y, Radius, utcNow >= p.BurnsAt)).ToList();
        }
    }

    /// <summary>
    /// Puts all patches out.
    /// </summary>
    public void Clear()
    {
        lock (this._patches)
        {
            this._patches.Clear();
        }
    }

    private static bool Covers(Point center, Point point)
        => Math.Abs(center.X - point.X) <= Radius && Math.Abs(center.Y - point.Y) <= Radius;
}
