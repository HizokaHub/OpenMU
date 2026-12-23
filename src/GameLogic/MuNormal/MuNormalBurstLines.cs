// <copyright file="MuNormalBurstLines.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The bursts of the Hydra: straight lines from her which are marked on the ground first and then hit once.
/// The clock of the room and the death of the boss come from different threads, so every access is locked.
/// </summary>
public sealed class MuNormalBurstLines
{
    /// <summary>
    /// How many tiles a line reaches.
    /// </summary>
    public const int Length = 12;

    /// <summary>
    /// The most tiles which fit into one packet to the client; more would hit without being shown.
    /// </summary>
    public const int MaximumTiles = 62;

    /// <summary>
    /// The minimum number of tiles of a path (<see cref="MarkPath"/>).
    /// </summary>
    public const int MinimumPathLength = 8;

    /// <summary>
    /// The time between the marking of the lines and their hit.
    /// </summary>
    public static readonly TimeSpan Warning = TimeSpan.FromSeconds(2);

    /// <summary>
    /// How long the burst stays visible after its hit.
    /// </summary>
    public static readonly TimeSpan Flash = TimeSpan.FromSeconds(1);

    private readonly object _lock = new();

    private readonly HashSet<Point> _tiles = new();

    private DateTime _hitsAt;

    private bool _hasHit;

    /// <summary>
    /// Gets the number of lines of a burst: the less life she has, the more.
    /// </summary>
    /// <param name="lifeShare">The share of life she has left.</param>
    /// <returns>The number of lines.</returns>
    public static int GetCount(double lifeShare) => lifeShare < 0.33 ? 5 : lifeShare < 0.66 ? 4 : 3;

    /// <summary>
    /// Gets the angles of the lines: the first ones aim at the targets, the others fill the circle.
    /// </summary>
    /// <param name="center">The place of the boss.</param>
    /// <param name="targets">The places of the fighters, in the order in which they are picked.</param>
    /// <param name="count">The number of lines.</param>
    /// <param name="start">The angle of the first line which aims at nobody, in radians.</param>
    /// <returns>The angles in radians.</returns>
    public static IReadOnlyList<double> GetAngles(Point center, IEnumerable<Point> targets, int count, double start)
    {
        var angles = targets
            .Where(t => t != center)
            .Take(count)
            .Select(t => Math.Atan2(t.Y - center.Y, t.X - center.X))
            .ToList();
        var missing = count - angles.Count;
        for (var i = 0; i < missing; i++)
        {
            angles.Add(start + (i * 2 * Math.PI / missing));
        }

        return angles;
    }

    /// <summary>
    /// Marks a new burst.
    /// </summary>
    /// <param name="center">The place of the boss.</param>
    /// <param name="angles">The angles of the lines.</param>
    /// <param name="utcNow">The current time.</param>
    public void Mark(Point center, IEnumerable<double> angles, DateTime utcNow)
    {
        lock (this._lock)
        {
            this._tiles.Clear();
            var lines = angles.ToList();

            // With many lines they get shorter.
            var length = Math.Min(Length, MaximumTiles / Math.Max(1, lines.Count));
            foreach (var angle in lines)
            {
                for (var distance = 1; distance <= length; distance++)
                {
                    var x = center.X + (int)Math.Round(Math.Cos(angle) * distance);
                    var y = center.Y + (int)Math.Round(Math.Sin(angle) * distance);
                    if (x is >= 0 and <= byte.MaxValue && y is >= 0 and <= byte.MaxValue)
                    {
                        this._tiles.Add(new Point((byte)x, (byte)y));
                    }
                }
            }

            this._hitsAt = utcNow + Warning;
            this._hasHit = false;
        }
    }

    /// <summary>
    /// Marks one line from a place to another one, both ends included except the start.
    /// </summary>
    /// <param name="from">The start of the line.</param>
    /// <param name="to">The end of the line.</param>
    /// <param name="utcNow">The current time.</param>
    public void MarkPath(Point from, Point to, DateTime utcNow)
    {
        lock (this._lock)
        {
            this._tiles.Clear();
            var steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));

            // Past the target up to a minimum length: a line to somebody standing next to the boss would be hidden
            // under both of them.
            var length = steps == 0 ? 0 : Math.Max(steps, MinimumPathLength);
            for (var step = 1; step <= length; step++)
            {
                var x = from.X + (int)Math.Round((to.X - from.X) * step / (double)steps);
                var y = from.Y + (int)Math.Round((to.Y - from.Y) * step / (double)steps);
                if (x is >= 0 and <= byte.MaxValue && y is >= 0 and <= byte.MaxValue)
                {
                    this._tiles.Add(new Point((byte)x, (byte)y));
                }
            }

            this._hitsAt = utcNow + Warning;
            this._hasHit = false;
        }
    }

    /// <summary>
    /// Lets the marked burst hit, once, when its time has come.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The hit tiles, or <c>null</c> if nothing hits now.</returns>
    public IReadOnlySet<Point>? TryHit(DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._hasHit || this._tiles.Count == 0 || utcNow < this._hitsAt)
            {
                return null;
            }

            this._hasHit = true;
            this._hitsAt = utcNow;
            return this._tiles.ToHashSet();
        }
    }

    /// <summary>
    /// Gets the tiles as they are shown to the players.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The tiles; none, after the burst faded.</returns>
    public IReadOnlyList<GroundFire> Show(DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._hasHit && utcNow >= this._hitsAt + Flash)
            {
                this._tiles.Clear();
            }

            return this._tiles.Select(t => new GroundFire(t.X, t.Y, 0, this._hasHit, true)).ToList();
        }
    }

    /// <summary>
    /// Removes the burst.
    /// </summary>
    public void Clear()
    {
        lock (this._lock)
        {
            this._tiles.Clear();
        }
    }
}
