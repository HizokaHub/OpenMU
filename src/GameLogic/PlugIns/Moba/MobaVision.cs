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
/// per champion, and the sweeper (<see cref="TrySweep"/>) destroys the enemy wards around the champion. Both use charges: <see cref="ChargesPerTrip"/> of each every time the champion leaves its base (no gold, no cooldown).
/// Creeps and turrets always see what is in their own range, so they need no rule.
/// </summary>
public static class MobaVision
{
    /// <summary>Wards (and sweeper uses) a champion gets each time it leaves the base: no gold and no cooldown, only this limit (2026-12-11, requested by the user).</summary>
    public const int ChargesPerTrip = 5;

    /// <summary>Seconds a ward lasts (60 since 2026-12-11, requested by the user; it was 150).</summary>
    public const int WardSeconds = 60;

    /// <summary>Wards one champion can have standing at once (the oldest is replaced).</summary>
    public const int MaxWardsPerChampion = ChargesPerTrip;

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

    private static readonly object WardLock = new();

    private static readonly List<Ward> Wards = new();

    private static readonly Dictionary<Player, int> WardChargesLeft = new();

    private static readonly Dictionary<Player, int> SweepChargesLeft = new();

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
                && position.EuclideanDistanceTo(new Point(MobaFountains.PositionOf(arena.MapNumber, i).X, MobaFountains.PositionOf(arena.MapNumber, i).Y)) <= MobaFountains.SightRadiusOf(i))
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

    /// <summary>Gets what the HUD slots 10 and 11 show: the wards the champion has standing and the sweeper seconds left (always 0: the sweeper has no cooldown now; kept for the clients which still read it).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The standing wards of the champion and the sweeper seconds left (0 = ready).</returns>
    public static (int Wards, int SweepSeconds) StatusOf(Player champion)
    {
        lock (WardLock)
        {
            var now = DateTime.UtcNow;
            return (Wards.Count(w => w.ExpiresUtc > now && ReferenceEquals(w.Owner, champion)), 0);
        }
    }

    /// <summary>Gets the charges the champion has left (refilled while it is in its base).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The ward charges and the sweeper charges left.</returns>
    public static (int Ward, int Sweep) ChargesOf(Player champion)
    {
        lock (WardLock)
        {
            RefillIfInBase(champion);
            return (WardChargesLeft.GetValueOrDefault(champion, ChargesPerTrip), SweepChargesLeft.GetValueOrDefault(champion, ChargesPerTrip));
        }
    }

    /// <summary>Whether the champion stands in the green zone next to its blacksmith (the healing zone of its base, <see cref="MobaBaseAura"/>): the only place where the charges are refilled.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns><c>true</c> if it does.</returns>
    public static bool IsInBase(Player champion)
        => MobaBaseAura.Contains(champion.CurrentMap?.MapId ?? MobaMapVariant.ClassicNumber, MobaTeams.GetTeam(champion), champion.Position.X, champion.Position.Y);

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

    /// <summary>Places a ward of the champion at its position, using one of its <see cref="ChargesPerTrip"/> charges (no gold, no cooldown).</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="free">Whether the ward is a gift (a golden gem): it does not use a charge.</param>
    /// <returns>A message for the champion (success or why not).</returns>
    public static string TryPlaceWard(Player champion, bool free = false)
    {
        if (!champion.IsMobaClone || champion.CurrentMap is not { } map)
        {
            return "[MOBA] Tienes que estar en una partida.";
        }

        if (!champion.IsAlive)
        {
            // The body stays where it died: a dead champion must not light up that spot.
            return "[MOBA] Estás muerto.";
        }

        lock (WardLock)
        {
            RefillIfInBase(champion);
            var left = WardChargesLeft.GetValueOrDefault(champion, ChargesPerTrip);
            if (!free && left <= 0)
            {
                return "[MOBA] No te quedan wards: entra en la zona verde junto a tu herrero para recargar 5.";
            }

            if (!free)
            {
                WardChargesLeft[champion] = --left;
            }

            Wards.RemoveAll(w => w.ExpiresUtc <= DateTime.UtcNow);
            var own = Wards.Where(w => ReferenceEquals(w.Owner, champion)).OrderBy(w => w.ExpiresUtc).ToList();
            if (own.Count >= MaxWardsPerChampion)
            {
                Wards.Remove(own[0]);
            }

            Wards.Add(new Ward(champion, MobaTeams.GetTeam(champion), map, champion.Position, DateTime.UtcNow.AddSeconds(WardSeconds)));
            return $"[MOBA] Ward puesto ({WardSeconds} s, radio {WardRadius}); te quedan {left}.";
        }
    }

    /// <summary>Destroys the enemy wards around the champion (sweeper): it uses one of its <see cref="ChargesPerTrip"/> charges (no gold, no cooldown).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>A message for the champion.</returns>
    public static string TrySweep(Player champion)
    {
        if (!champion.IsMobaClone || champion.CurrentMap is not { } map)
        {
            return "[MOBA] Tienes que estar en una partida.";
        }

        if (!champion.IsAlive)
        {
            return "[MOBA] Estás muerto.";
        }

        lock (WardLock)
        {
            RefillIfInBase(champion);
            var left = SweepChargesLeft.GetValueOrDefault(champion, ChargesPerTrip);
            if (left <= 0)
            {
                return "[MOBA] No te quedan usos del barredor: entra en la zona verde junto a tu herrero para recargar 5.";
            }

            SweepChargesLeft[champion] = --left;
            var team = MobaTeams.GetTeam(champion);
            var removed = Wards.RemoveAll(w => w.ExpiresUtc > DateTime.UtcNow && w.Team != team && ReferenceEquals(w.Map, map)
                                               && w.Position.EuclideanDistanceTo(champion.Position) <= SweepRadius);
            return removed > 0 ? $"[MOBA] El barredor destruyó {removed} ward(s); te quedan {left}." : $"[MOBA] No hay wards enemigos cerca; te quedan {left}.";
        }
    }

    /// <summary>Refills both charges while the champion is in its base, so each trip out of the base starts with <see cref="ChargesPerTrip"/>. Call with the lock taken.</summary>
    private static void RefillIfInBase(Player champion)
    {
        if (IsInBase(champion))
        {
            WardChargesLeft[champion] = ChargesPerTrip;
            SweepChargesLeft[champion] = ChargesPerTrip;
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
            WardChargesLeft.Clear();
            SweepChargesLeft.Clear();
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
