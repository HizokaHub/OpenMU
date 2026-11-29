// <copyright file="MobaDiveAnalysisTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests the decision of a MOBA bot about finishing a champion under an enemy turret.
/// </summary>
[TestFixture]
public class MobaDiveAnalysisTests
{
    private const double MaxHp = 8000;

    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    // Two blows to kill, 1.3 s to walk out: blow at 0.33 s and 1.0 s, out 2.65 s after the start = 3 shots.
    private static MobaDiveSituation Situation(
        double rivalPool = 1500,
        double perBlow = 1000,
        double hp = MaxHp,
        double exit = 1.3,
        bool canShoot = true,
        int taken = 0,
        double championDps = 0,
        double shield = 0,
        int idle = 0,
        double weaponHit = 60)
        => new(rivalPool, perBlow, 0.665, 0, exit, canShoot, false, 1.25, 0, taken, hp, MaxHp, shield, championDps, idle, weaponHit);

    /// <summary>With full health the bot accepts three turret shots to get the kill.</summary>
    [Test]
    public void FullHealthHoldsThreeShots()
    {
        var verdict = MobaDiveAnalysis.Evaluate(Situation());

        Assert.Multiple(() =>
        {
            Assert.That(verdict.Go, Is.True, verdict.Reason);
            Assert.That(verdict.Blows, Is.EqualTo(2));
            Assert.That(verdict.Shots, Is.EqualTo(3));
        });
    }

    /// <summary>The same finish is refused with less health, and a quicker way out makes it good again.</summary>
    [Test]
    public void TheHealthLeftDecides()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 6000)).Go, Is.False);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 6000, rivalPool: 800, exit: 0.8)).Go, Is.True);
            // One shot takes 1340: the bot goes in only if 400 (5 %) are left after it.
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 1900, rivalPool: 800, exit: 0.1)).Go, Is.True);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 1500, rivalPool: 800, exit: 0.1)).Go, Is.False);
        });
    }

    /// <summary>The small hit of each shot counts: where it is large, three shots are too many even with full health.</summary>
    [Test]
    public void TheSmallHitOfEachShotCounts()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(weaponHit: 170)).Go, Is.False);
            Assert.That(MobaDiveAnalysis.WeaponHit(150, 5000), Is.EqualTo(165).Within(0.01));
            Assert.That(MobaDiveAnalysis.WeaponHit(0, 2470), Is.EqualTo(200).Within(0.01));
            Assert.That(MobaDiveAnalysis.WeaponHit(0, 8000), Is.EqualTo(240).Within(0.01));
        });
    }

    /// <summary>Four shots are never accepted, nor a rival that needs more than four blows, nor a bot that does not know its damage.</summary>
    [Test]
    public void RefusesLongOrUnknownFinishes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(exit: 3)).Shots, Is.GreaterThan(MobaDiveAnalysis.MaxShots));
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(exit: 3)).Go, Is.False);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(rivalPool: 4000)).Go, Is.False);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(perBlow: 0)).Go, Is.False);
        });
    }

    /// <summary>Shots already taken make the next ones harder.</summary>
    [Test]
    public void ShotsAlreadyTakenCount()
    {
        var fresh = Situation(rivalPool: 800, hp: 5000, exit: 0.8);

        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.Evaluate(fresh).Go, Is.True);
            Assert.That(MobaDiveAnalysis.Evaluate(fresh with { ShotsAlreadyTaken = 2 }).Go, Is.False);
        });
    }

    /// <summary>A turret that cannot aim at the bot costs nothing; other enemy champions do, unless the shield takes most of it.</summary>
    [Test]
    public void CountsOnlyWhatCanHurt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 600, canShoot: false)).Go, Is.True);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 600, canShoot: false, championDps: 400)).Go, Is.False);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 600, canShoot: false, championDps: 400, shield: 3000)).Go, Is.True);
            Assert.That(MobaDiveAnalysis.Evaluate(Situation(hp: 600, canShoot: false, idle: 2)).Go, Is.False);
        });
    }

    /// <summary>The damage of a blow comes from the hits on that rival, merged when they land together, with a discount.</summary>
    [Test]
    public void EstimatesTheBlowFromRecentHits()
    {
        var volley = new[] { (Now.AddSeconds(-2), 100.0), (Now.AddSeconds(-1.95), 100.0), (Now.AddSeconds(-1), 400.0) };
        var old = new[] { (Now.AddSeconds(-30), 5000.0) };
        var none = Array.Empty<(DateTime, double)>();

        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.DamagePerBlow(volley, none, Now), Is.EqualTo(270).Within(0.01));
            Assert.That(MobaDiveAnalysis.DamagePerBlow(old, volley, Now), Is.EqualTo(225).Within(0.01));
            Assert.That(MobaDiveAnalysis.DamagePerBlow(none, old, Now), Is.Zero);
        });
    }

    /// <summary>The way out is the walk home: from behind the turret it crosses the whole reach.</summary>
    [Test]
    public void TheWayOutLeadsHome()
    {
        var turret = new Point(100, 100);
        var home = new Point(100, 20);

        Assert.Multiple(() =>
        {
            Assert.That(MobaDiveAnalysis.EscapeTiles(new Point(100, 94), turret, home, 7), Is.EqualTo(2).Within(0.5));
            Assert.That(MobaDiveAnalysis.EscapeTiles(new Point(100, 106), turret, home, 7), Is.EqualTo(14).Within(0.5));
            Assert.That(MobaDiveAnalysis.EscapeTiles(new Point(100, 90), turret, home, 7), Is.Zero);
        });
    }
}
