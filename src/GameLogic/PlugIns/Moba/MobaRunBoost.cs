// <copyright file="MobaRunBoost.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The run boost (2026-12-18, requested by the user, as in League of Legends): walking from the base to the lane took too long, so a champion
/// moves <see cref="Multiplier"/> times faster while it is behind the outermost living turret of its team in the lane it is walking along.
/// The boost ends when the champion reaches that turret and comes back when it retreats behind it again (or when the turrets of the lane
/// have all fallen: then it lasts until half of the lane). Bots get it too, so they are not slower than people.
/// The factor goes through <see cref="Stats.MovementSpeedFactor"/>, so the server walker, the speed hack detector and the speeds sent
/// to the clients (<c>D5 37</c>) all follow it.
/// </summary>
public static class MobaRunBoost
{
    /// <summary>The factor on the walking speed while the boost is on.</summary>
    public const float Multiplier = 1.5f;

    /// <summary>The champion stops being boosted this many tiles (along the lane) before the turret.</summary>
    public const double TilesBeforeTurret = 1.0;

    private static readonly ConditionalWeakTable<Player, State> States = new();

    /// <summary>
    /// Decides whether a champion is boosted.
    /// </summary>
    /// <param name="team">The team of the champion.</param>
    /// <param name="lane">The lane the champion is walking along.</param>
    /// <param name="championArc">The distance along the lane, counted from the base of the team.</param>
    /// <param name="turretArcs">The distance along the lane of every living turret of the team in it.</param>
    /// <param name="laneLength">The length of the lane.</param>
    /// <returns><see langword="true"/> while the champion is behind the outermost living turret.</returns>
    public static bool IsBehindFront(double championArc, IReadOnlyCollection<double> turretArcs, double laneLength)
    {
        var front = turretArcs.Count > 0 ? turretArcs.Max() : laneLength / 2;
        return championArc < front - TilesBeforeTurret;
    }

    /// <summary>
    /// Switches the boost on or off for every champion of the arenas (called every second by the match tick).
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>A task.</returns>
    public static async ValueTask TickAsync(IGameContext gameContext)
    {
        var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
        foreach (var champion in players)
        {
            if (champion.Attributes is not { } attributes)
            {
                continue;
            }

            var boosted = ShouldBoost(champion);
            var state = States.GetOrCreateValue(champion);
            if (boosted == (state.Element is not null))
            {
                continue;
            }

            champion.Logger.LogInformation("[MOBA-BOOST] '{Name}' run boost {State} at ({X},{Y}).", champion.SelectedCharacter?.Name, boosted ? "ON" : "OFF", champion.Position.X, champion.Position.Y);
            if (boosted)
            {
                var element = new SimpleElement(Multiplier, AggregateType.Multiplicate);
                attributes.AddElement(element, Stats.MovementSpeedFactor);
                state.Element = element;
            }
            else
            {
                attributes.RemoveElement(state.Element!, Stats.MovementSpeedFactor);
                state.Element = null;
            }
        }
    }

    private static bool ShouldBoost(Player champion)
    {
        if (!champion.IsMobaClone
            || !champion.IsAlive
            || champion is MobaBotPlayer { IsDummy: true }
            || champion.CurrentMap is not { } map
            || !MobaMapVariant.IsArena(map.MapId))
        {
            return false;
        }

        var team = MobaTeams.GetTeam(champion);
        if (team == MobaTeam.None)
        {
            return false;
        }

        var x = champion.Position.X;
        var y = champion.Position.Y;
        var lane = MobaLayout.Of(champion.CurrentMap).NearestLane(x, y);
        var waypoints = MobaLayout.Of(champion.CurrentMap).WaypointsFor(team, lane);
        var turretArcs = MobaStructureSpawner.LivingTurretPositions(map, team, lane)
            .Select(p => MobaLayout.ArcOf(waypoints, p.X, p.Y))
            .ToArray();

        return IsBehindFront(MobaLayout.ArcOf(waypoints, x, y), turretArcs, MobaLayout.LengthOf(waypoints));
    }

    private sealed class State
    {
        public SimpleElement? Element;
    }
}
