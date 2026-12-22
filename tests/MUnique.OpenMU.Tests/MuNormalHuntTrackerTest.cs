// <copyright file="MuNormalHuntTrackerTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the counter of the daily hunting limit of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalHuntTrackerTest
{
    private static readonly DateTime Noon = new(2026, 12, 19, 12, 0, 0);

    /// <summary>
    /// Kills within the same 5 minutes count once, a kill in the next block counts again.
    /// </summary>
    [Test]
    public void KillsCountInBlocksOfFiveMinutes()
    {
        var tracker = new MuNormalHuntTracker();
        Assert.That(tracker.Record("a", "1.1.1.1", Noon), Is.EqualTo((0, 5)));
        Assert.That(tracker.Record("a", "1.1.1.1", Noon.AddMinutes(4)), Is.EqualTo((5, 5)));
        Assert.That(tracker.Record("a", "1.1.1.1", Noon.AddMinutes(5)), Is.EqualTo((5, 10)));
        Assert.That(tracker.GetUsedMinutes("b", "2.2.2.2", Noon.AddHours(1)), Is.Zero);
    }

    /// <summary>
    /// Two accounts of the same IP address spend the time together, and changing the address doesn't give it back.
    /// </summary>
    [Test]
    public void AccountsOfAnAddressShareTheTime()
    {
        var tracker = new MuNormalHuntTracker();
        tracker.Record("a", "1.1.1.1", Noon);
        tracker.Record("b", "1.1.1.1", Noon);
        Assert.That(tracker.GetUsedMinutes("a", "1.1.1.1", Noon), Is.EqualTo(10));
        Assert.That(tracker.GetUsedMinutes("c", "1.1.1.1", Noon), Is.EqualTo(10));
        Assert.That(tracker.GetUsedMinutes("a", "3.3.3.3", Noon), Is.EqualTo(5));
    }

    /// <summary>
    /// The day starts again at midnight.
    /// </summary>
    [Test]
    public void TheDayStartsAgain()
    {
        var tracker = new MuNormalHuntTracker();
        tracker.Record("a", "1.1.1.1", Noon);
        Assert.That(tracker.GetUsedMinutes("a", "1.1.1.1", Noon.AddDays(1)), Is.Zero);
    }

    /// <summary>
    /// The blocks survive a restart of the server.
    /// </summary>
    [Test]
    public void RestoresASavedDay()
    {
        var tracker = new MuNormalHuntTracker();
        tracker.Record("a", "1.1.1.1", Noon);
        var (day, blocks) = tracker.GetSnapshot();
        var restored = new MuNormalHuntTracker();
        restored.Restore(day, blocks);
        Assert.That(restored.GetUsedMinutes("a", "1.1.1.1", Noon), Is.EqualTo(5));
    }
}
