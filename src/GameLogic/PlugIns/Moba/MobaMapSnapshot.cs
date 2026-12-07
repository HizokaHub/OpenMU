// <copyright file="MobaMapSnapshot.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using System.Threading;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// One picture of the structures and champions of a map, shared by everyone who needs the whole map.
/// A whole-map look reads every bucket of the map under its lock; with 100 bots doing it several times per step, the
/// threads queued on those locks and the match stalled (50v50 tests of 2026-12-06). The picture is renewed at most
/// every <see cref="MaxAgeMs"/>. It only fixes who is on the list: positions and life are read live from the objects,
/// so callers still filter by what they need (alive, team, lane...).
/// </summary>
public static class MobaMapSnapshot
{
    /// <summary>How old the picture may get before the next reader renews it.</summary>
    internal const long MaxAgeMs = 200;

    private static readonly ConditionalWeakTable<GameMap, Holder> Holders = new();

    /// <summary>Gets the MOBA structures (turrets, inhibitors, nexuses) of the map.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The structures; the caller still checks whether they are alive.</returns>
    public static IReadOnlyList<NPC.Monster> Structures(GameMap map) => Current(map).Structures;

    /// <summary>Gets the champions of the map (people, bots and training dummies).</summary>
    /// <param name="map">The map.</param>
    /// <returns>The champions.</returns>
    public static IReadOnlyList<Player> Champions(GameMap map) => Current(map).Champions;

    /// <summary>Gets how many champions play a match on the map: duelists and training dummies do not count.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The number of champions.</returns>
    public static int MatchChampions(GameMap map) => Current(map).MatchChampions;

    /// <summary>Drops the picture of a map, so the next reader takes a new one.</summary>
    /// <param name="map">The map.</param>
    internal static void Forget(GameMap map) => Holders.Remove(map);

    private static Picture Current(GameMap map)
    {
        var holder = Holders.GetValue(map, _ => new Holder());
        var picture = holder.Picture;
        if (picture is not null && Environment.TickCount64 - picture.TakenMs < MaxAgeMs)
        {
            return picture;
        }

        // Only one reader renews it; the others keep the previous one instead of piling up on the same locks.
        var renews = Interlocked.CompareExchange(ref holder.Renewing, 1, 0) == 0;
        if (!renews && picture is not null)
        {
            return picture;
        }

        try
        {
            picture = Take(map);
            holder.Picture = picture;
            return picture;
        }
        finally
        {
            if (renews)
            {
                Volatile.Write(ref holder.Renewing, 0);
            }
        }
    }

    private static Picture Take(GameMap map)
    {
        var takenMs = Environment.TickCount64;
        var structures = new List<NPC.Monster>();
        var champions = new List<Player>();
        var matchChampions = 0;
        foreach (var attackable in map.GetAttackablesInRange(new Point(128, 128), 400))
        {
            if (attackable is NPC.Monster monster && MobaStructures.IsStructure(monster))
            {
                structures.Add(monster);
            }
            else if (attackable is Player { IsMobaClone: true } champion)
            {
                champions.Add(champion);
                if (champion is not MobaBotPlayer { DuelMode: true } and not MobaBotPlayer { IsDummy: true })
                {
                    matchChampions++;
                }
            }
        }

        return new Picture(takenMs, structures, champions, matchChampions);
    }

    private sealed record Picture(long TakenMs, IReadOnlyList<NPC.Monster> Structures, IReadOnlyList<Player> Champions, int MatchChampions);

    private sealed class Holder
    {
        public int Renewing;

        public volatile Picture? Picture;
    }
}
