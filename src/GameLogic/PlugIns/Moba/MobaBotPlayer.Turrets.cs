// <copyright file="MobaBotPlayer.Turrets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// How the bots treat enemy turrets (2026-11-28). A turret takes minions before champions and kills a champion in about three shots, so a bot
/// only hits one while an allied minion stands inside its reach, walks out at once when there is none or when it is aimed at, and only stays
/// to finish a champion when that pays off (see MobaBotPlayer.Dive).
/// </summary>
public sealed partial class MobaBotPlayer
{
    /// <summary>How far outside a turret's reach a bot waits for its minions.</summary>
    private const int TurretWaitMargin = 2;

    /// <summary>How near an allied minion must be to a structure that does not shoot (inhibitor, nexus) to count as support.</summary>
    private const int StructureWaveTiles = TurretDangerTiles + 3;

    /// <summary>How near an enemy minion must be to a bot waiting under a turret to be hit meanwhile.</summary>
    private const int TurretWaitMinionTiles = 12;

    private bool _leavingTurret;

    /// <summary>The turret the bot went under to finish a champion and still has to walk out of.</summary>
    private Monster? _escapeFrom;

    private bool _hittingMinionsWhileWaiting;

    /// <summary>Whether the structure shoots: only the turrets do (the inhibitors and the nexus never attack).</summary>
    private static bool IsShootingTurret(Monster structure)
        => MobaStructures.GetStructureType(structure) == MobaStructureType.Turret;

    private static Point PointAtDistance(Point center, Point toward, int tiles)
    {
        var dx = toward.X - center.X;
        var dy = toward.Y - center.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < 0.1)
        {
            return toward;
        }

        var x = (int)Math.Round(center.X + (dx / length * tiles));
        var y = (int)Math.Round(center.Y + (dy / length * tiles));
        return new Point((byte)Math.Clamp(x, byte.MinValue, byte.MaxValue), (byte)Math.Clamp(y, byte.MinValue, byte.MaxValue));
    }

    /// <summary>
    /// Whether the allied wave covers an attack on the structure: for a turret, a minion inside its reach (that is who it shoots first);
    /// for a structure that does not shoot, a minion nearby.
    /// </summary>
    private bool IsCoveredByWave(GameMap map, Monster structure)
    {
        var tiles = IsShootingTurret(structure) ? structure.Definition.AttackRange : StructureWaveTiles;
        return map.GetAttackablesInRange(structure.Position, tiles)
            .OfType<Monster>()
            .Any(m => m.IsAlive && !MobaStructures.IsStructure(m) && MobaTeams.AreAllies(this, m));
    }

    /// <summary>Where the bot strikes a target from: where it stands when the target is in range, otherwise one tile inside its range.</summary>
    private static Point FiringSpot(Point from, Point target, int range)
        => from.EuclideanDistanceTo(target) <= range ? from : StepShortOf(from, target, Math.Max(1, range - 1));

    /// <summary>An enemy turret that reaches the point and has no allied minion to shoot at.</summary>
    private Monster? OpenTurretOver(GameMap map, Point point)
        => this.EnemyTurretNear(map, point, TurretDangerTiles) is { } turret
           && turret.GetDistanceTo(point) <= turret.Definition.AttackRange
           && !this.IsCoveredByWave(map, turret)
            ? turret
            : null;

    /// <summary>
    /// Walks home out of an enemy turret: at once when the bot stands in its reach with no allied minion in it, whatever it was doing; also
    /// when the turret aims at it; and after a finish under it. A finish that pays off comes first.
    /// </summary>
    /// <returns><see langword="true"/> when the bot spent this thought on it.</returns>
    private async ValueTask<bool> TryGetOutOfTurretAsync(GameMap map, DateTime now)
    {
        var turret = map.GetAttackablesInRange(this.Position, TurretDangerTiles)
            .OfType<Monster>()
            .Where(m => m.IsAlive && IsShootingTurret(m) && MobaTeams.AreEnemies(this, m))
            .FirstOrDefault(m => m.IsTargetingPlayer(this)
                                 || (m.GetDistanceTo(this.Position) <= m.Definition.AttackRange && !this.IsCoveredByWave(map, m)));
        if (turret is null)
        {
            if (this._escapeFrom is { IsAlive: true } dived && dived.GetDistanceTo(this.Position) <= dived.Definition.AttackRange)
            {
                turret = dived;
            }
            else
            {
                this._escapeFrom = null;
                this._leavingTurret = false;
                return false;
            }
        }

        if (await this.TryFinishInsteadOfLeavingAsync(map, turret, now).ConfigureAwait(false))
        {
            this._leavingTurret = false;
            return true;
        }

        if (!this._leavingTurret)
        {
            this._leavingTurret = true;

            // A walk already under way may lead further in: it is replaced by the way home.
            await this.StopWalkingAsync().ConfigureAwait(false);
            MobaLog.Detail(this).LogInformation(
                "[MOBA-AI] {Name} {What} (turret @ {X},{Y}, covered by wave: {Covered})",
                this.Name,
                turret.IsTargetingPlayer(this) ? "leaving turret fire" : "leaving turret reach",
                turret.Position.X,
                turret.Position.Y,
                this.IsCoveredByWave(map, turret));
        }

        await MobaBotEconomy.DrinkPotionsAsync(this, true).ConfigureAwait(false);
        await this.WalkTowardAsync(this._homeSpawn).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Whether a bot that waits under a turret may hit an enemy minion meanwhile without stepping into the turret's reach: the bot stands outside
    /// it, the minion is near, and either it is already in the bot's range or it is far enough from the turret (and short of the lane limit) to walk to.
    /// </summary>
    internal static bool MayHitWhileWaiting(double botToTurret, double botToMinion, double minionToTurret, bool minionShortOfLaneLimit, int botRange, int turretRange)
        => botToTurret > turretRange
           && botToMinion <= TurretWaitMinionTiles
           && (botToMinion <= botRange || (minionToTurret >= turretRange + TurretWaitMargin && minionShortOfLaneLimit));

    /// <summary>
    /// Keeps the bot just outside an enemy turret's reach while no allied minion is inside it; meanwhile it hits the nearest enemy minion
    /// it can reach from outside.
    /// </summary>
    /// <returns><see langword="true"/> when the bot is waiting and must not attack the turret.</returns>
    private async ValueTask<bool> TryWaitForMinionsAsync(BotContext c, Monster structure)
    {
        if (!IsShootingTurret(structure))
        {
            // A creep that can only be hit from inside an enemy turret with no wave: the bot waits for that turret instead.
            // EngageAsync also asks here about the creep hit below: that call must not end the wait, or its log line repeats on every tick.
            if (!MobaStructures.IsStructure(structure)
                && this.OpenTurretOver(c.Map, FiringSpot(c.Pos, structure.Position, Math.Max(2, this.GetMeleeAttackRange()))) is { } open)
            {
                return await this.TryWaitForMinionsAsync(c, open).ConfigureAwait(false);
            }

            return false;
        }

        if (this.IsCoveredByWave(c.Map, structure))
        {
            this._hittingMinionsWhileWaiting = false;
            return false;
        }

        if (this.MinionToHitWhileWaiting(c, structure) is { } minion)
        {
            if (!this._hittingMinionsWhileWaiting)
            {
                this._hittingMinionsWhileWaiting = true;

                // Written once per wait: the engage notes of the minion fight would otherwise alternate with this one on every tick.
                MobaLog.Detail(this).LogInformation(
                    "[MOBA-AI] {Name} hitting minions while waiting under the turret (turret @ {X},{Y}, minion @ {Mx},{My})",
                    this.Name,
                    structure.Position.X,
                    structure.Position.Y,
                    minion.Position.X,
                    minion.Position.Y);
            }

            await this.EngageAsync(c, minion).ConfigureAwait(false);
            return true;
        }

        this._hittingMinionsWhileWaiting = false;
        var spot = PointAtDistance(structure.Position, c.Pos, structure.Definition.AttackRange + TurretWaitMargin);
        await this.WalkTowardAsync(spot).ConfigureAwait(false);
        this.EngageNote("waiting for minions under the turret", structure);
        return true;
    }

    private Monster? MinionToHitWhileWaiting(BotContext c, Monster turret)
    {
        var range = Math.Max(2, this.GetMeleeAttackRange());
        var turretRange = turret.Definition.AttackRange;
        var botToTurret = turret.GetDistanceTo(c.Pos);

        // Same limit ClampToLaneLimit applies without a wave: a walk past it would be cut short and leave the bot standing.
        var laneLimit = this.Progress(turret.Position.X, turret.Position.Y) - LaneLimitMargin;

        return c.Map.GetAttackablesInRange(c.Pos, TurretWaitMinionTiles)
            .OfType<Monster>()
            .Where(m => m.IsAlive && !MobaStructures.IsStructure(m) && MobaTeams.AreEnemies(this, m)
                && MayHitWhileWaiting(
                    botToTurret,
                    m.GetDistanceTo(c.Pos),
                    turret.GetDistanceTo(m.Position),
                    this.Progress(m.Position.X, m.Position.Y) <= laneLimit,
                    range,
                    turretRange)
                && this.OpenTurretOver(c.Map, FiringSpot(c.Pos, m.Position, range)) is null)
            .OrderBy(m => m.GetDistanceTo(c.Pos))
            .FirstOrDefault();
    }
}
