// <copyright file="MobaRunBoostTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the rule of the run boost: faster while behind the outermost living turret of the lane.
/// </summary>
[TestFixture]
public class MobaRunBoostTests
{
    private const double LaneLength = 200;

    /// <summary>
    /// In the base (start of the lane) the champion is boosted.
    /// </summary>
    [Test]
    public void BoostedInTheBase()
    {
        Assert.That(MobaRunBoost.IsBehindFront(0, new[] { 40.0, 70.0, 100.0 }, LaneLength), Is.True);
    }

    /// <summary>
    /// The boost ends at the outermost living turret (the one furthest along the lane), not at the first one.
    /// </summary>
    [Test]
    public void BoostEndsAtTheOutermostLivingTurret()
    {
        var turrets = new[] { 40.0, 70.0, 100.0 };
        Assert.That(MobaRunBoost.IsBehindFront(90, turrets, LaneLength), Is.True);
        Assert.That(MobaRunBoost.IsBehindFront(99.5, turrets, LaneLength), Is.False);
        Assert.That(MobaRunBoost.IsBehindFront(130, turrets, LaneLength), Is.False);
    }

    /// <summary>
    /// When the outer turret falls the front moves back to the next living one, so the boost reaches less far.
    /// </summary>
    [Test]
    public void FrontMovesBackWhenTheOuterTurretFalls()
    {
        Assert.That(MobaRunBoost.IsBehindFront(80, new[] { 40.0, 70.0, 100.0 }, LaneLength), Is.True);
        Assert.That(MobaRunBoost.IsBehindFront(80, new[] { 40.0, 70.0 }, LaneLength), Is.False);
    }

    /// <summary>
    /// With no turret left in the lane the boost lasts until half of the lane.
    /// </summary>
    [Test]
    public void WithoutTurretsItLastsUntilHalfOfTheLane()
    {
        Assert.That(MobaRunBoost.IsBehindFront(60, Array.Empty<double>(), LaneLength), Is.True);
        Assert.That(MobaRunBoost.IsBehindFront(120, Array.Empty<double>(), LaneLength), Is.False);
    }
}
