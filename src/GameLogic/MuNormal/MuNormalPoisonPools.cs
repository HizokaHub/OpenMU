// <copyright file="MuNormalPoisonPools.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The poison pools of Selupan: marked first, then they stay for a while and hurt who stands in them.
/// </summary>
public sealed class MuNormalPoisonPools
{
    /// <summary>
    /// How many tiles a pool reaches from its center.
    /// </summary>
    public const byte Radius = 1;

    /// <summary>
    /// The time between the marking of a pool and its poison.
    /// </summary>
    public static readonly TimeSpan Warning = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long a pool stays poisonous.
    /// </summary>
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(10);

    private readonly object _lock = new();

    private readonly List<(Point Center, DateTime From)> _pools = new();

    /// <summary>
    /// Marks a new pool.
    /// </summary>
    /// <param name="center">The center.</param>
    /// <param name="utcNow">The current time.</param>
    public void Add(Point center, DateTime utcNow)
    {
        lock (this._lock)
        {
            this._pools.Add((center, utcNow + Warning));
        }
    }

    /// <summary>
    /// Determines whether a place is poisoned right now.
    /// </summary>
    /// <param name="point">The place.</param>
    /// <param name="utcNow">The current time.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public bool IsPoisoned(Point point, DateTime utcNow)
    {
        lock (this._lock)
        {
            return this._pools.Any(p => utcNow >= p.From && utcNow < p.From + Duration
                && Math.Abs(p.Center.X - point.X) <= Radius && Math.Abs(p.Center.Y - point.Y) <= Radius);
        }
    }

    /// <summary>
    /// Gets the pools as they are shown to the players, and forgets the dried up ones.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The pools.</returns>
    public IReadOnlyList<GroundFire> Show(DateTime utcNow)
    {
        lock (this._lock)
        {
            this._pools.RemoveAll(p => utcNow >= p.From + Duration);
            return this._pools.Select(p => new GroundFire(p.Center.X, p.Center.Y, Radius, utcNow >= p.From, false, true)).ToList();
        }
    }

    /// <summary>
    /// Removes all pools.
    /// </summary>
    public void Clear()
    {
        lock (this._lock)
        {
            this._pools.Clear();
        }
    }
}
