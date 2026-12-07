// <copyright file="MobaBotPlayer.Dive.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Finishing a champion under an enemy turret (2026-11-28): the bot goes in only when <see cref="MobaDiveAnalysis"/> says the kill pays off,
/// and while it does, the turret aiming at it does not send it home. It asks again on every thought and walks out as soon as the answer changes.
/// </summary>
public sealed partial class MobaBotPlayer
{
    /// <summary>The farthest the bot has to close in on the rival to still call it a finish.</summary>
    private const double DiveMaxCloseTiles = 4;

    /// <summary>Another enemy champion this near the rival may join the fight.</summary>
    private const double DiveHelperTiles = 8;

    private const int HitMemorySize = 40;

    private static readonly TimeSpan DiveSlack = TimeSpan.FromSeconds(1.5);

    private static readonly TimeSpan DiveRetryDelay = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan IncomingWindow = TimeSpan.FromSeconds(3);

    private readonly object _hitMemorySync = new();

    private readonly Queue<(DateTime At, object Victim, double Amount)> _blowsDealt = new();

    private readonly Queue<(DateTime At, object Attacker, double Amount)> _championHitsTaken = new();

    private Player? _diveTarget;

    private Monster? _diveTurret;

    private DateTime _diveDeadlineUtc;

    private Player? _diveRefused;

    private DateTime _diveRefusedUntilUtc;

    private Player? _diveNoted;

    private DateTime _diveNotedUtc;

    /// <summary>Remembers a hit of this bot on an enemy champion: what its next blow on it is estimated from.</summary>
    internal void NoteBlowDealt(Player victim, double amount) => this.Remember(this._blowsDealt, (DateTime.UtcNow, victim, amount));

    /// <summary>Remembers a hit an enemy champion landed on this bot.</summary>
    internal void NoteChampionDamageTaken(Player attacker, double amount) => this.Remember(this._championHitsTaken, (DateTime.UtcNow, attacker, amount));

    private void Remember<T>(Queue<T> memory, T entry)
    {
        lock (this._hitMemorySync)
        {
            memory.Enqueue(entry);
            while (memory.Count > HitMemorySize)
            {
                memory.Dequeue();
            }
        }
    }

    /// <summary>The living enemy turret nearest to a point, no farther than <paramref name="tiles"/>.</summary>
    private Monster? EnemyTurretNear(GameMap map, Point point, int tiles)
        => map.GetAttackablesInRange(point, tiles)
            .OfType<Monster>()
            .Where(m => m.IsAlive && IsShootingTurret(m) && MobaTeams.AreEnemies(this, m) && m.GetDistanceTo(point) <= tiles)
            .MinBy(m => m.GetDistanceTo(point));

    private MobaDiveVerdict AssessDive(GameMap map, Player rival, Monster turret, double reserve)
    {
        var now = DateTime.UtcNow;
        var pos = this.Position;
        var range = Math.Max(2, this.GetMeleeAttackRange());
        var closeTiles = Math.Max(0, rival.GetDistanceTo(pos) - range);
        if (closeTiles > DiveMaxCloseTiles)
        {
            return new(false, "the rival is too far", 0, 0, 0, 0, 0, 0);
        }

        var spot = FiringSpot(pos, rival.Position, range);
        if (this.Progress(spot.X, spot.Y) > this.Progress(turret.Position.X, turret.Position.Y) + TurretBodyMargin)
        {
            return new(false, "the rival is too deep behind the turret", 0, 0, 0, 0, 0, 0);
        }

        if (this.Attributes is not { } mine || rival.Attributes is not { } theirs)
        {
            return new(false, "no attributes", 0, 0, 0, 0, 0, 0);
        }

        (DateTime At, object Victim, double Amount)[] dealt;
        (DateTime At, object Attacker, double Amount)[] taken;
        lock (this._hitMemorySync)
        {
            dealt = this._blowsDealt.ToArray();
            taken = this._championHitsTaken.ToArray();
        }

        var recentTaken = taken.Where(h => now - h.At <= IncomingWindow).ToArray();
        var idleEnemies = map.GetAttackablesInRange(rival.Position, (int)DiveHelperTiles)
            .OfType<Player>()
            .Count(p => p.IsAlive && !ReferenceEquals(p, rival) && MobaTeams.AreEnemies(this, p)
                        && p.GetDistanceTo(rival.Position) <= DiveHelperTiles
                        && recentTaken.All(h => !ReferenceEquals(h.Attacker, p)));

        var reach = turret.Definition.AttackRange;
        var covered = this.IsCoveredByWave(map, turret);
        var rivalUnder = turret.GetDistanceTo(rival.Position) <= reach;
        var aiming = turret.IsTargetingPlayer(this);
        var inReach = turret.GetDistanceTo(pos) <= reach || turret.GetDistanceTo(spot) <= reach;
        var (shotsTaken, sinceLastShot) = MobaStructureIntelligence.RecentShotsOn(this);
        var shotSeconds = turret.Definition.AttackDelay > TimeSpan.Zero ? turret.Definition.AttackDelay.TotalSeconds : 1.0;

        var situation = new MobaDiveSituation(
            RivalPool: theirs[Stats.CurrentHealth] + theirs[Stats.CurrentShield],
            DamagePerBlow: MobaDiveAnalysis.DamagePerBlow(
                dealt.Where(h => ReferenceEquals(h.Victim, rival)).Select(h => (h.At, h.Amount)),
                dealt.Where(h => !ReferenceEquals(h.Victim, rival)).Select(h => (h.At, h.Amount)),
                now),
            BlowSeconds: 1.0 / MobaAttackSpeed.BlowsPerSecond(this.AttackSpeedFactor()),
            CloseSeconds: closeTiles * this.StepDelay.TotalSeconds,
            ExitSeconds: MobaDiveAnalysis.EscapeTiles(spot, turret.Position, this._homeSpawn, reach) * this.StepDelay.TotalSeconds,
            TurretCanShoot: inReach && (aiming || !covered || rivalUnder),
            ShotsStartAtFirstBlow: covered && !aiming,
            ShotSeconds: shotSeconds,
            FirstShotDelaySeconds: aiming ? Math.Max(0, shotSeconds - sinceLastShot) : 0,
            ShotsAlreadyTaken: shotsTaken,
            MyHp: mine[Stats.CurrentHealth],
            MyMaxHp: mine[Stats.MaximumHealth],
            MyShield: mine[Stats.CurrentShield],
            ChampionDamagePerSecond: recentTaken.Sum(h => h.Amount) / IncomingWindow.TotalSeconds,
            IdleEnemiesNear: idleEnemies,
            WeaponHit: MobaDiveAnalysis.WeaponHit(MobaStructureIntelligence.LastWeaponHitOn(this), mine[Stats.MaximumHealth]));

        return MobaDiveAnalysis.Evaluate(situation, reserve);
    }

    /// <summary>Starts a finish on the rival if it pays off.</summary>
    /// <returns><see langword="true"/> when the bot is now finishing that rival.</returns>
    private bool TryStartDive(GameMap map, Player rival, Monster turret)
    {
        if (ReferenceEquals(this._diveTarget, rival))
        {
            return true;
        }

        var now = DateTime.UtcNow;
        if (ReferenceEquals(this._diveRefused, rival) && now < this._diveRefusedUntilUtc)
        {
            return false;
        }

        var verdict = this.AssessDive(map, rival, turret, MobaDiveAnalysis.StartReserve);
        if (verdict.Go)
        {
            this._diveTarget = rival;
            this._diveTurret = turret;
            this._diveDeadlineUtc = now + TimeSpan.FromSeconds(verdict.Seconds) + DiveSlack;
            this._escapeFrom = null;
            this.LogDive("GO", rival, turret, verdict);
            return true;
        }

        // A refusal is asked again on every thought: it is written once per rival every few seconds.
        if (!ReferenceEquals(this._diveNoted, rival) || now - this._diveNotedUtc >= DiveRetryDelay)
        {
            this._diveNoted = rival;
            this._diveNotedUtc = now;
            this.LogDive("NO", rival, turret, verdict);
        }

        return false;
    }

    private void LogDive(string what, Player rival, Monster turret, MobaDiveVerdict v)
        => this.Logger.LogInformation(
            "[MOBA-DIVE] {Name} {What} on {Rival} under turret @ {X},{Y}: {Reason} (blows {Blows}, turret shots {Shots} = {TurretDamage:F0}, champion damage {ChampionDamage:F0}, hp {Hp:F0} -> {Left:F0} of {MaxHp:F0}, {Seconds:F1} s)",
            this.Name,
            what,
            rival.Name,
            turret.Position.X,
            turret.Position.Y,
            v.Reason,
            v.Blows,
            v.Shots,
            v.TurretDamage,
            v.ChampionHealthLoss,
            this.Attributes?[Stats.CurrentHealth] ?? 0f,
            v.HpLeft,
            this.Attributes?[Stats.MaximumHealth] ?? 0f,
            v.Seconds);

    private void EndDive()
    {
        // Whatever the outcome, the bot walks out of the turret it went under.
        this._escapeFrom = this._diveTurret;
        this._diveTarget = null;
        this._diveTurret = null;
    }

    /// <summary>Goes on with the finish under way while it still pays off.</summary>
    /// <returns><see langword="true"/> when the bot spent this thought on it.</returns>
    private async ValueTask<bool> TryContinueDiveAsync(GameMap map, DateTime now)
    {
        if (this._diveTarget is not { } rival || this._diveTurret is not { } turret)
        {
            return false;
        }

        if (!rival.IsAlive || !ReferenceEquals(rival.CurrentMap, map) || !turret.IsAlive || !this.IsAlive)
        {
            this.Logger.LogInformation("[MOBA-DIVE] {Name} END on {Rival} (rival down: {Down}, alive: {Alive})", this.Name, rival.Name, !rival.IsAlive, this.IsAlive);
            this.EndDive();
            return false;
        }

        var verdict = this.AssessDive(map, rival, turret, MobaDiveAnalysis.ContinueReserve);
        if (!verdict.Go || now > this._diveDeadlineUtc)
        {
            this.LogDive("ABORT", rival, turret, verdict.Go ? verdict with { Reason = "it is taking too long" } : verdict);
            this._diveRefused = rival;
            this._diveRefusedUntilUtc = now + DiveRetryDelay;
            this.EndDive();
            return false;
        }

        // The finish skips the rest of the thought, but not what keeps the bot alive: potions, buffs and the shield's skill.
        var context = this.BuildContext(map, this.Position, now);
        await MobaBotEconomy.DrinkPotionsAsync(this, context.InCombat).ConfigureAwait(false);
        await this.TickUtilityAsync(context).ConfigureAwait(false);
        await this.EngageAsync(context, rival).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Keeps the bot from walking or staying under an enemy turret for a champion when finishing it does not pay off. Striking from outside the
    /// turret's reach is always allowed: the turret cannot answer.
    /// </summary>
    /// <returns><see langword="true"/> when the bot held back and must not attack this thought.</returns>
    private async ValueTask<bool> TryHoldBackFromTurretAsync(BotContext c, Player rival)
    {
        if (ReferenceEquals(this._diveTarget, rival)
            || this.EnemyTurretNear(c.Map, rival.Position, TurretDangerTiles) is not { } turret)
        {
            return false;
        }

        var reach = turret.Definition.AttackRange;
        var spot = FiringSpot(c.Pos, rival.Position, Math.Max(2, this.GetMeleeAttackRange()));
        if ((turret.GetDistanceTo(c.Pos) > reach && turret.GetDistanceTo(spot) > reach)
            || this.TryStartDive(c.Map, rival, turret))
        {
            return false;
        }

        var edge = PointAtDistance(turret.Position, c.Pos, reach + TurretWaitMargin);
        if (edge.EuclideanDistanceTo(c.Pos) > 1.5)
        {
            await this.WalkTowardAsync(edge).ConfigureAwait(false);
        }

        this.EngageNote("tower-dive hold at edge", rival);
        return true;
    }

    /// <summary>
    /// Before walking out of a turret: is there a champion at hand whose finish pays off? If so, the bot takes it instead of leaving.
    /// </summary>
    private async ValueTask<bool> TryFinishInsteadOfLeavingAsync(GameMap map, Monster turret, DateTime now)
    {
        var reachTiles = Math.Max(2, this.GetMeleeAttackRange()) + (int)DiveMaxCloseTiles;
        var rival = map.GetAttackablesInRange(this.Position, reachTiles)
            .OfType<Player>()
            .Where(p => p.IsAlive && p is not MobaBotPlayer { IsDummy: true } && MobaTeams.AreEnemies(this, p)
                        && turret.GetDistanceTo(p.Position) <= TurretDangerTiles && p.Attributes is not null)
            .MinBy(p => p.Attributes![Stats.CurrentHealth] + p.Attributes[Stats.CurrentShield]);
        if (rival is null || !this.TryStartDive(map, rival, turret))
        {
            return false;
        }

        await this.StopWalkingAndShowAsync().ConfigureAwait(false);
        var context = this.BuildContext(map, this.Position, now);
        await this.EngageAsync(context, rival).ConfigureAwait(false);
        return true;
    }
}
