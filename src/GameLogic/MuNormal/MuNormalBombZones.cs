// <copyright file="MuNormalBombZones.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The bombs of the Dark Phoenix: square zones which are marked on the ground first and then explode once.
/// The clock of the room and the death of the boss come from different threads, so every access is locked.
/// </summary>
public sealed class MuNormalBombZones
{
    /// <summary>
    /// How many tiles a zone reaches from its center.
    /// </summary>
    public const byte Radius = 2;

    /// <summary>
    /// The time between the marking of the zones and their explosion.
    /// </summary>
    public static readonly TimeSpan Warning = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long the fire stays visible after the explosion.
    /// </summary>
    public static readonly TimeSpan Flash = TimeSpan.FromSeconds(1);

    private readonly object _lock = new();

    private readonly List<Point> _zones = new();

    private DateTime _hitsAt;

    private bool _hasHit;

    /// <summary>
    /// Determines whether a place is inside a zone.
    /// </summary>
    /// <param name="center">The center of the zone.</param>
    /// <param name="point">The place.</param>
    /// <returns><c>true</c>, if it is inside.</returns>
    public static bool Covers(Point center, Point point)
        => Math.Abs(center.X - point.X) <= Radius && Math.Abs(center.Y - point.Y) <= Radius;

    /// <summary>
    /// Marks new zones.
    /// </summary>
    /// <param name="centers">The centers.</param>
    /// <param name="utcNow">The current time.</param>
    public void Mark(IEnumerable<Point> centers, DateTime utcNow)
    {
        lock (this._lock)
        {
            this._zones.Clear();
            this._zones.AddRange(centers);
            this._hitsAt = utcNow + Warning;
            this._hasHit = false;
        }
    }

    /// <summary>
    /// Lets the marked zones explode, once, when their time has come.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The centers of the exploding zones, or <c>null</c> if nothing explodes now.</returns>
    public IReadOnlyList<Point>? TryHit(DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._hasHit || this._zones.Count == 0 || utcNow < this._hitsAt)
            {
                return null;
            }

            this._hasHit = true;
            this._hitsAt = utcNow;
            return this._zones.ToList();
        }
    }

    /// <summary>
    /// Gets the zones as they are shown to the players.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The zones; none, after the fire faded.</returns>
    public IReadOnlyList<GroundFire> Show(DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._hasHit && utcNow >= this._hitsAt + Flash)
            {
                this._zones.Clear();
            }

            return this._zones.Select(z => new GroundFire(z.X, z.Y, Radius, this._hasHit)).ToList();
        }
    }

    /// <summary>
    /// Removes the zones.
    /// </summary>
    public void Clear()
    {
        lock (this._lock)
        {
            this._zones.Clear();
        }
    }
}
