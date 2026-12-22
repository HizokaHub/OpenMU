// <copyright file="MuNormalHydraTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests for the room of the Hydra: her bursts and the defense buff.
/// </summary>
[TestFixture]
public class MuNormalHydraTest
{
    private static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    private static readonly Point Center = new(20, 228);

    /// <summary>
    /// A burst hits once, after its warning, only on its lines, and fades afterwards.
    /// </summary>
    [Test]
    public void BurstHitsOnceAfterItsWarning()
    {
        var bursts = new MuNormalBurstLines();
        bursts.Mark(Center, new[] { 0.0 }, Now);
        Assert.That(bursts.TryHit(Now), Is.Null);
        Assert.That(bursts.Show(Now).All(t => !t.IsBurning && t.IsWater), Is.True);

        var later = Now + MuNormalBurstLines.Warning;
        var hit = bursts.TryHit(later);
        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Contains(new Point(23, 228)), Is.True);
        Assert.That(hit.Contains(new Point(23, 229)), Is.False);
        Assert.That(hit.Count, Is.EqualTo(MuNormalBurstLines.Length));
        Assert.That(bursts.TryHit(later), Is.Null);
        Assert.That(bursts.Show(later).All(t => t.IsBurning), Is.True);
        Assert.That(bursts.Show(later + MuNormalBurstLines.Flash), Is.Empty);
    }

    /// <summary>
    /// She sends more lines the less life she has; the first ones aim at the fighters.
    /// </summary>
    [Test]
    public void MoreLinesWithLessLife()
    {
        Assert.That(MuNormalBurstLines.GetCount(1), Is.EqualTo(3));
        Assert.That(MuNormalBurstLines.GetCount(0.5), Is.EqualTo(4));
        Assert.That(MuNormalBurstLines.GetCount(0.2), Is.EqualTo(5));

        var target = new Point(20, 236);
        var bursts = new MuNormalBurstLines();
        var angles = MuNormalBurstLines.GetAngles(Center, new[] { target }, 3, 0);
        Assert.That(angles, Has.Count.EqualTo(3));
        bursts.Mark(Center, angles, Now);
        Assert.That(bursts.TryHit(Now + MuNormalBurstLines.Warning)!.Contains(target), Is.True);
    }

    /// <summary>
    /// The defense buff takes a tenth off the damage until it runs out.
    /// </summary>
    [Test]
    public void DefenseBuffRunsOut()
    {
        var vault = new MuNormalBossVault(null);
        Assert.That(vault.GetDamageTakenFactor("Hero"), Is.EqualTo(1));
        vault.SetDefenseBuff("Hero", 1800);
        vault.SetDefenseBuff("Hero", 1800);
        Assert.That(vault.GetDefenseBuffSeconds("Hero"), Is.EqualTo(1800));
        Assert.That(vault.GetDamageTakenFactor("Hero"), Is.EqualTo(0.9));
        vault.Tick("Hero", 1800);
        Assert.That(vault.GetDamageTakenFactor("Hero"), Is.EqualTo(1));
    }

    /// <summary>
    /// The third boss of the order is the Hydra, and her common versions are gone from the maps.
    /// </summary>
    [Test]
    public void HydraIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalHydraRoom.Order), Is.True);
        var hydra = new Mock<MonsterDefinition>();
        hydra.SetupAllProperties();
        hydra.Object.Number = MuNormalHydraRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(hydra.Object), Is.True);
    }
}
