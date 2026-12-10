// <copyright file="MobaVision.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Vision v1 of the MOBA: a rule on who can be targeted, without fog on the client. An enemy champion can only
/// be targeted (basic attacks and targeted skills) while one of the attacker team's vision sources sees it: an
/// allied champion or creep within <see cref="UnitRadius"/> tiles, an allied structure within
/// <see cref="StructureRadius"/> or an allied ward within <see cref="WardRadius"/>. Wards are placed by the
/// champion (<see cref="TryPlaceWard"/>), last <see cref="WardSeconds"/> s, at most <see cref="MaxWardsPerChampion"/>
/// per champion, and the sweeper (<see cref="TrySweep"/>) destroys the enemy wards around the champion.
/// Creeps and turrets always see what is in their own range, so they need no rule.
/// </summary>
public static class MobaVision
{
    /// <summary>Gold a ward costs.</summary>
    public const int WardCost = 75;

    /// <summary>Seconds a ward lasts.</summary>
    public const int WardSeconds = 150;

    /// <summary>Wards one champion can have standing at once (the oldest is replaced).</summary>
    public const int MaxWardsPerChampion = 3;

    /// <summary>Vision radius of champions, in tiles.</summary>
    public const int UnitRadius = 14;

    /// <summary>Vision radius of the allied creeps (lane minions), in tiles (2026-10-17, requested by the user: half of a champion).</summary>
    public const int CreepRadius = 7;

    /// <summary>Vision radius of turrets and the nexus, in tiles.</summary>
    public const int StructureRadius = 17;

    /// <summary>Vision radius of the nexus, in tiles: 200 % more than a turret (so everything inside the arc of the base turrets is seen).</summary>
    public const int NexusRadius = StructureRadius * 3;

    /// <summary>Vision radius of a ward, in tiles.</summary>
    public const int WardRadius = 12;

    /// <summary>Sight radius, in tiles, of a fountain around it while a team owns it (same as the healing radius).</summary>
    public const int FountainRadius = 18;

    /// <summary>Radius in which the sweeper destroys enemy wards, in tiles.</summary>
    public const int SweepRadius = 6;

    /// <summary>Cooldown of the sweeper in seconds.</summary>
    public const int SweepCooldownSeconds = 90;

    private static readonly object WardLock = new();

    private static readonly List<Ward> Wards = new();

    private static readonly Dictionary<Player, DateTime> SweepReadyAt = new();

    /// <summary>Gets the number of standing wards (expired ones are dropped first).</summary>
    public static int WardCount
    {
        get
        {
            lock (WardLock)
            {
                Wards.RemoveAll(w => w.ExpiresUtc <= DateTime.UtcNow);
                return Wards.Count;
            }
        }
    }

    /// <summary>Whether an attacker may target the target: only enemy champions hidden from its team are off limits.</summary>
    /// <param name="attacker">The attacking player.</param>
    /// <param name="target">The target.</param>
    /// <returns><c>false</c> if the target is an enemy champion the attacker team doesn't see.</returns>
    public static bool CanTarget(Player attacker, IAttackable target)
        => !attacker.IsMobaClone
           || target is not Player { IsMobaClone: true } champion
           || !MobaTeams.AreEnemies(attacker, champion)
           || IsVisibleTo(MobaTeams.GetTeam(attacker), champion);

    /// <summary>Whether a team sees a champion.</summary>
    /// <param name="team">The watching team.</param>
    /// <param name="target">The champion.</param>
    /// <returns><c>true</c> if any vision source of the team covers it.</returns>
    public static bool IsVisibleTo(MobaTeam team, Player target)
        => target.CurrentMap is not { } map || IsPositionVisibleTo(team, map, target.Position);

    /// <summary>
    /// Determines whether a point of the map is covered by a vision source of the team (the creeps, champions, structures, wards and
    /// owned fountains around it).
    /// </summary>
    /// <param name="team">The watching team.</param>
    /// <param name="map">The map.</param>
    /// <param name="position">The point.</param>
    /// <returns><c>true</c> if any vision source of the team covers it.</returns>
    public static bool IsPositionVisibleTo(MobaTeam team, GameMap map, Point position)
    {
        if (map.GetAttackablesInRange(position, NexusRadius).Any(a => a.IsActive()
            && MobaTeams.GetTeam(a) == team
            && a.GetDistanceTo(position) <= SightRadiusOf(a)))
        {
            return true;
        }

        return IsWardedBy(team, map, position) || IsInFountainSight(MobaArena.Of(map), team, position);
    }

    private static int SightRadiusOf(IAttackable a) => MobaStructures.GetStructureType(a) switch
    {
        MobaStructureType.Nexus => NexusRadius,
        MobaStructureType.None => a is Player ? UnitRadius : CreepRadius,
        _ => StructureRadius,
    };

    /// <summary>Whether a fountain the team owns (see <see cref="MobaFountains"/>) sees the position: an owned fountain gives its team vision around it.</summary>
    /// <param name="arena">The arena.</param>
    /// <param name="team">The watching team.</param>
    /// <param name="position">The position.</param>
    /// <returns><c>true</c> if the position is within <see cref="FountainRadius"/> tiles of a fountain the team owns.</returns>
    public static bool IsInFountainSight(MobaArena arena, MobaTeam team, Point position)
    {
        for (var i = 0; i < MobaFountains.PointCount; i++)
        {
            if (MobaFountains.StateOf(arena, i).Owner == team
                && position.EuclideanDistanceTo(new Point(MobaFountains.PositionOf(i).X, MobaFountains.PositionOf(i).Y)) <= MobaFountains.SightRadiusOf(i))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the positions of the standing wards of a team on a map (for the minimap).</summary>
    /// <param name="team">The team.</param>
    /// <param name="map">The map.</param>
    /// <returns>The ward positions.</returns>
    public static IReadOnlyList<Point> WardsOf(MobaTeam team, GameMap map)
    {
        lock (WardLock)
        {
            Wards.RemoveAll(w => w.ExpiresUtc <= DateTime.UtcNow);
            return Wards.Where(w => w.Team == team && ReferenceEquals(w.Map, map)).Select(w => w.Position).ToList();
        }
    }

    /// <summary>Gets the standing wards of a team on a map with the share of their life left (0-100), for the minimap and the 3D marks of the client.</summary>
    /// <param name="team">The team.</param>
    /// <param name="map">The map.</param>
    /// <returns>The ward positions and the percentage of their <see cref="WardSeconds"/> left.</returns>
    public static IReadOnlyList<(Point Position, byte Percent)> WardMarksOf(MobaTeam team, GameMap map)
    {
        lock (WardLock)
        {
            var now = DateTime.UtcNow;
            Wards.RemoveAll(w => w.ExpiresUtc <= now);
            return Wards.Where(w => w.Team == team && ReferenceEquals(w.Map, map))
                .Select(w => (w.Position, (byte)Math.Clamp((int)Math.Ceiling((w.ExpiresUtc - now).TotalSeconds * 100.0 / WardSeconds), 1, 100)))
                .ToList();
        }
    }

    /// <summary>Gets what the HUD slots 10 and 11 show: the wards the champion has standing and the seconds left of the sweeper cooldown.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The standing wards of the champion and the sweeper seconds left (0 = ready).</returns>
    public static (int Wards, int SweepSeconds) StatusOf(Player champion)
    {
        lock (WardLock)
        {
            var now = DateTime.UtcNow;
            var own = Wards.Count(w => w.ExpiresUtc > now && ReferenceEquals(w.Owner, champion));
            var sweep = SweepReadyAt.TryGetValue(champion, out var ready) && ready > now ? (int)Math.Ceiling((ready - now).TotalSeconds) : 0;
            return (own, sweep);
        }
    }

    /// <summary>Whether a standing ward of the champion's team is within <paramref name="radius"/> tiles of it.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="radius">The radius in tiles.</param>
    /// <returns><c>true</c> if one is.</returns>
    public static bool OwnWardNear(Player champion, int radius) => WardNear(champion, radius, ownTeam: true);

    /// <summary>Whether a standing ward of the enemy team is within <paramref name="radius"/> tiles of the champion.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="radius">The radius in tiles.</param>
    /// <returns><c>true</c> if one is.</returns>
    public static bool EnemyWardNear(Player champion, int radius) => WardNear(champion, radius, ownTeam: false);

    /// <summary>Places a ward of the champion at its position, paying <see cref="WardCost"/> gold.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>A message for the champion (success or why not).</returns>
    public static string TryPlaceWard(Player champion, bool free = false)
    {
        if (!champion.IsMobaClone || champion.CurrentMap is not { } map)
        {
            return "[MOBA] You need to be in a match.";
        }

        if (!free && champion.Money < WardCost)
        {
            return $"[MOBA] A ward costs {WardCost} gold.";
        }

        if (!free)
        {
            champion.Money -= WardCost;
        }

        lock (WardLock)
        {
            Wards.RemoveAll(w => w.ExpiresUtc <= DateTime.UtcNow);
            var own = Wards.Where(w => ReferenceEquals(w.Owner, champion)).OrderBy(w => w.ExpiresUtc).ToList();
            if (own.Count >= MaxWardsPerChampion)
            {
                Wards.Remove(own[0]);
            }

            Wards.Add(new Ward(champion, MobaTeams.GetTeam(champion), map, champion.Position, DateTime.UtcNow.AddSeconds(WardSeconds)));
        }

        return $"[MOBA] Ward placed ({WardSeconds} s, radius {WardRadius}).";
    }

    /// <summary>Destroys the enemy wards around the champion (sweeper), with a cooldown.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>A message for the champion.</returns>
    public static string TrySweep(Player champion)
    {
        if (!champion.IsMobaClone || champion.CurrentMap is not { } map)
        {
            return "[MOBA] You need to be in a match.";
        }

        lock (WardLock)
        {
            if (SweepReadyAt.TryGetValue(champion, out var ready) && ready > DateTime.UtcNow)
            {
                return $"[MOBA] Sweeper ready in {(int)(ready - DateTime.UtcNow).TotalSeconds} s.";
            }

            SweepReadyAt[champion] = DateTime.UtcNow.AddSeconds(SweepCooldownSeconds);
            var team = MobaTeams.GetTeam(champion);
            var removed = Wards.RemoveAll(w => w.ExpiresUtc > DateTime.UtcNow && w.Team != team && ReferenceEquals(w.Map, map)
                                               && w.Position.EuclideanDistanceTo(champion.Position) <= SweepRadius);
            return removed > 0 ? $"[MOBA] Sweeper destroyed {removed} ward(s)." : "[MOBA] No enemy wards nearby.";
        }
    }

    private static bool WardNear(Player champion, int radius, bool ownTeam)
    {
        if (champion.CurrentMap is not { } map)
        {
            return false;
        }

        var team = MobaTeams.GetTeam(champion);
        lock (WardLock)
        {
            return Wards.Any(w => w.ExpiresUtc > DateTime.UtcNow && ReferenceEquals(w.Map, map) && (w.Team == team) == ownTeam
                                  && w.Position.EuclideanDistanceTo(champion.Position) <= radius);
        }
    }

    /// <summary>Removes every ward and cooldown (a match ended).</summary>
    public static void Reset()
    {
        lock (WardLock)
        {
            Wards.Clear();
            SweepReadyAt.Clear();
        }
    }

    /// <summary>Adds a ward without paying (tests).</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="team">The team.</param>
    /// <param name="map">The map.</param>
    /// <param name="position">The position.</param>
    /// <param name="expiresUtc">When it expires.</param>
    internal static void AddWardForTest(Player owner, MobaTeam team, GameMap map, Point position, DateTime expiresUtc)
    {
        lock (WardLock)
        {
            Wards.Add(new Ward(owner, team, map, position, expiresUtc));
        }
    }

    private static bool IsWardedBy(MobaTeam team, GameMap map, Point position)
    {
        lock (WardLock)
        {
            Wards.RemoveAll(w => w.ExpiresUtc <= DateTime.UtcNow);
            return Wards.Any(w => w.Team == team && ReferenceEquals(w.Map, map) && w.Position.EuclideanDistanceTo(position) <= WardRadius);
        }
    }

    private sealed record Ward(Player Owner, MobaTeam Team, GameMap Map, Point Position, DateTime ExpiresUtc);
}
