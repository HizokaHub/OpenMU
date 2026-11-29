// <copyright file="MobaDiveAnalysis.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.Pathfinding;

/// <summary>What a bot knows when it asks itself whether finishing a champion under an enemy turret pays off.</summary>
/// <param name="RivalPool">The rival's current health plus shield.</param>
/// <param name="DamagePerBlow">What a blow of the bot takes from that pool (see <see cref="MobaDiveAnalysis.DamagePerBlow"/>); 0 when unknown.</param>
/// <param name="BlowSeconds">Time between two blows of the bot.</param>
/// <param name="CloseSeconds">Walking time until the rival is in range.</param>
/// <param name="ExitSeconds">Walking time from where the bot strikes until it is out of the turret's reach.</param>
/// <param name="TurretCanShoot">Whether the turret can aim at the bot during the finish (the bot stands in its reach and has no minion to hide behind, or hits an enemy champion there).</param>
/// <param name="ShotsStartAtFirstBlow">Whether the turret only turns to the bot once it hits (a wave covers the walk in).</param>
/// <param name="ShotSeconds">Time between two turret shots.</param>
/// <param name="FirstShotDelaySeconds">Time until the next shot can come (0 when the turret may fire at once).</param>
/// <param name="ShotsAlreadyTaken">Consecutive shots the bot has already taken: the next one hits harder.</param>
/// <param name="MyHp">The bot's current health (turret shots go straight to it).</param>
/// <param name="MyMaxHp">The bot's maximum health.</param>
/// <param name="MyShield">The bot's current shield (it absorbs most champion damage, none of the turret's).</param>
/// <param name="ChampionDamagePerSecond">What enemy champions have been taking from the bot lately.</param>
/// <param name="IdleEnemiesNear">Other enemy champions near the rival that have not hit the bot yet but can.</param>
/// <param name="WeaponHit">What the small hit of each turret shot takes from the bot (see <see cref="MobaDiveAnalysis.WeaponHit"/>).</param>
internal readonly record struct MobaDiveSituation(
    double RivalPool,
    double DamagePerBlow,
    double BlowSeconds,
    double CloseSeconds,
    double ExitSeconds,
    bool TurretCanShoot,
    bool ShotsStartAtFirstBlow,
    double ShotSeconds,
    double FirstShotDelaySeconds,
    int ShotsAlreadyTaken,
    double MyHp,
    double MyMaxHp,
    double MyShield,
    double ChampionDamagePerSecond,
    int IdleEnemiesNear,
    double WeaponHit);

/// <summary>The answer to a <see cref="MobaDiveSituation"/>, with the numbers behind it (they go to the log).</summary>
internal readonly record struct MobaDiveVerdict(
    bool Go,
    string Reason,
    int Blows,
    int Shots,
    double TurretDamage,
    double ChampionHealthLoss,
    double HpLeft,
    double Seconds);

/// <summary>
/// Whether a bot should finish an enemy champion under an enemy turret (2026-11-28): how many blows the kill needs, how long the bot stays in
/// the turret's reach to land them and walk out, how many shots it eats meanwhile and whether its health holds them.
/// </summary>
internal static class MobaDiveAnalysis
{
    /// <summary>A finish that needs more blows than this is a fight, not a finish: the estimate is too uncertain.</summary>
    public const int MaxBlows = 4;

    /// <summary>The fourth consecutive shot kills even a champion with full health.</summary>
    public const int MaxShots = 3;

    /// <summary>Share of its maximum health the bot wants to keep when it starts a finish.</summary>
    public const double StartReserve = 0.05;

    /// <summary>Share it wants to keep to go on with a finish already started (lower, so that it does not turn back on a rounding difference).</summary>
    public const double ContinueReserve = 0.02;

    /// <summary>Extra health the rival is assumed to have (potions, regeneration, a weak roll).</summary>
    private const double RivalPoolMargin = 1.10;

    /// <summary>Time between deciding and walking: a thought of the brain (280 ms) and a little more.</summary>
    private const double ReactionSeconds = 0.35;

    /// <summary>Health another nearby enemy champion is assumed to take if it joins.</summary>
    private const double IdleEnemyShare = 0.08;

    /// <summary>Champion damage that reaches health even while the shield holds.</summary>
    private const double LeakThroughShield = 0.15;

    /// <summary>Hits closer together than this are one blow (the arrows of a volley, the ticks of one cast).</summary>
    private static readonly TimeSpan SameBlow = TimeSpan.FromMilliseconds(150);

    /// <summary>How old a hit may be to say something about the next one.</summary>
    private static readonly TimeSpan BlowMemory = TimeSpan.FromSeconds(15);

    private const int BlowsAveraged = 8;

    /// <summary>
    /// What the next blow on the rival is expected to take, from the bot's own recent hits: on that rival if there are any (they carry its
    /// defense), otherwise on other champions with a bigger discount. 0 when there is nothing to go by.
    /// </summary>
    /// <param name="onRival">Hits on the rival, oldest first.</param>
    /// <param name="onOthers">Hits on other champions, oldest first.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The expected damage of a blow.</returns>
    public static double DamagePerBlow(IEnumerable<(DateTime At, double Amount)> onRival, IEnumerable<(DateTime At, double Amount)> onOthers, DateTime now)
    {
        var own = Blows(onRival, now);
        if (own.Count > 0)
        {
            return own.Average() * (own.Count > 1 ? 0.9 : 0.75);
        }

        var others = Blows(onOthers, now);
        return others.Count > 1 ? others.Average() * 0.75 : 0;
    }

    /// <summary>
    /// What the small hit of a turret shot is expected to take: what it really took the last time, with a margin; before the first shot, a
    /// careful guess (measured in two bot fights on 2026-11-29: 37 to 194 points, up to 10 % of the health of a low level champion).
    /// </summary>
    /// <param name="lastMeasured">What it took the last time, 0 when never hit.</param>
    /// <param name="maxHp">The champion's maximum health.</param>
    /// <returns>The damage.</returns>
    public static double WeaponHit(double lastMeasured, double maxHp)
        => lastMeasured > 0 ? lastMeasured * 1.1 : Math.Max(200, maxHp * 0.03);

    /// <summary>Damage of the n-th consecutive turret shot on a champion with that maximum health (the small weapon hit plus the true damage).</summary>
    /// <param name="maxHp">The champion's maximum health.</param>
    /// <param name="shotNumber">The shot, counting from 1.</param>
    /// <param name="weaponHit">What the small hit takes.</param>
    /// <returns>The damage.</returns>
    public static double ShotDamage(double maxHp, int shotNumber, double weaponHit)
        => weaponHit
           + (maxHp * MobaStructureIntelligence.TurretChampionMaxHealthFraction
              * Math.Pow(MobaStructureIntelligence.TurretRampBase, Math.Min(shotNumber, 12) - 1));

    /// <summary>
    /// Tiles the bot walks on its way home until it is out of a turret's reach (it leaves a turret by walking home, which from behind the turret
    /// means crossing its whole reach). Straight line: walls are covered by the reserve.
    /// </summary>
    /// <param name="from">Where the bot starts.</param>
    /// <param name="turret">The turret.</param>
    /// <param name="home">The bot's home.</param>
    /// <param name="reach">The turret's reach.</param>
    /// <returns>The tiles to walk; 0 when it is already out.</returns>
    public static double EscapeTiles(Point from, Point turret, Point home, int reach)
    {
        static double Distance(double x, double y, Point p) => Math.Sqrt(((x - p.X) * (x - p.X)) + ((y - p.Y) * (y - p.Y)));
        if (Distance(from.X, from.Y, turret) > reach)
        {
            return 0;
        }

        var dx = (double)home.X - from.X;
        var dy = (double)home.Y - from.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < 1)
        {
            return reach + 1;
        }

        for (var walked = 0.5; walked <= 40; walked += 0.5)
        {
            if (Distance(from.X + (dx / length * walked), from.Y + (dy / length * walked), turret) > reach + 0.5)
            {
                return walked;
            }
        }

        return 40;
    }

    /// <summary>Decides about a finish.</summary>
    /// <param name="s">The situation.</param>
    /// <param name="reserve">Share of its maximum health the bot must keep.</param>
    /// <returns>The verdict.</returns>
    public static MobaDiveVerdict Evaluate(in MobaDiveSituation s, double reserve = StartReserve)
    {
        if (s.DamagePerBlow <= 0)
        {
            return new(false, "no recent hit to estimate my damage", 0, 0, 0, 0, s.MyHp, 0);
        }

        var blows = Math.Max(1, (int)Math.Ceiling(s.RivalPool * RivalPoolMargin / s.DamagePerBlow));
        if (blows > MaxBlows)
        {
            return new(false, "the rival needs too many blows", blows, 0, 0, 0, s.MyHp, 0);
        }

        var killSeconds = s.CloseSeconds + (s.BlowSeconds * 0.5) + ((blows - 1) * s.BlowSeconds);
        var seconds = killSeconds + ReactionSeconds + (s.TurretCanShoot ? s.ExitSeconds : 0);

        var shots = 0;
        if (s.TurretCanShoot)
        {
            var exposed = (s.ShotsStartAtFirstBlow ? seconds - s.CloseSeconds : seconds) - s.FirstShotDelaySeconds;
            shots = exposed < 0 ? 0 : 1 + (int)(exposed / Math.Max(0.25, s.ShotSeconds));
        }

        var (maxHp, weaponHit) = (s.MyMaxHp, s.WeaponHit);
        var turretDamage = Enumerable.Range(s.ShotsAlreadyTaken + 1, shots).Sum(n => ShotDamage(maxHp, n, weaponHit));
        var championDamage = (s.ChampionDamagePerSecond * seconds) + (s.IdleEnemiesNear * IdleEnemyShare * s.MyMaxHp);
        var championLoss = Math.Max(championDamage * LeakThroughShield, championDamage - s.MyShield);
        var left = s.MyHp - turretDamage - championLoss;

        var reason = shots > MaxShots ? "too many turret shots before getting out"
            : left < s.MyMaxHp * reserve ? "my health does not hold it"
            : "worth it";
        return new(reason == "worth it", reason, blows, shots, turretDamage, championLoss, left, seconds);
    }

    private static List<double> Blows(IEnumerable<(DateTime At, double Amount)> hits, DateTime now)
    {
        var blows = new List<double>();
        var blowStart = DateTime.MinValue;
        foreach (var (at, amount) in hits)
        {
            if (now - at > BlowMemory || amount <= 0)
            {
                continue;
            }

            if (blows.Count > 0 && at - blowStart <= SameBlow)
            {
                blows[^1] += amount;
            }
            else
            {
                blows.Add(amount);
                blowStart = at;
            }
        }

        return blows.Count > BlowsAveraged ? blows.GetRange(blows.Count - BlowsAveraged, BlowsAveraged) : blows;
    }
}
