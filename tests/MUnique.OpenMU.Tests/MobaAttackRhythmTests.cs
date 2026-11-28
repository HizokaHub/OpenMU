// <copyright file="MobaAttackRhythmTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the attack clock of the MOBA bots.
/// </summary>
[TestFixture]
public class MobaAttackRhythmTests
{
    private static readonly DateTime Start = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// The blows in a minute follow the attack speed and nothing else: a timer which wakes up early, late or unevenly gives the same number.
    /// </summary>
    /// <param name="speedFactor">The attack speed factor.</param>
    [TestCase(1.0)]
    [TestCase(0.80)]
    [TestCase(0.523)]
    [TestCase(0.42)]
    [TestCase(0.31)]
    public void BlowsFollowTheSpeedAndNotTheTimer(double speedFactor)
    {
        var expected = 60_000 / (MobaAttackRhythm.Cycle.TotalMilliseconds * speedFactor / 2);
        foreach (var (shortest, longest, seed) in new[] { (20, 21, 1), (31, 32, 2), (31, 47, 3), (20, 90, 4), (45, 63, 5) })
        {
            var blows = Run(speedFactor, shortest, longest, seed, 60);
            Assert.That(blows.Count, Is.EqualTo(expected).Within(1.5), $"timer between {shortest} and {longest} ms");
        }
    }

    /// <summary>
    /// A faster champion never lands fewer blows (with the old rhythm it could).
    /// </summary>
    [Test]
    public void MoreSpeedNeverGivesFewerBlows()
    {
        var before = 0;
        for (var speedFactor = 1.0; speedFactor >= 0.3; speedFactor -= 0.01)
        {
            var blows = Run(speedFactor, 31, 47, 7, 120).Count;
            Assert.That(blows, Is.GreaterThanOrEqualTo(before - 1), $"speed factor {speedFactor:F2}");
            before = blows;
        }
    }

    /// <summary>
    /// An action and a basic attack take turns, and their scheduled times are exactly half a cycle apart, however late each one is taken.
    /// </summary>
    [Test]
    public void ActionsAndBasicsTakeTurnsOnAnExactSchedule()
    {
        var blows = Run(0.5, 31, 47, 11, 30);
        var half = TimeSpan.FromTicks(MobaAttackRhythm.Cycle.Ticks / 4);
        for (var i = 0; i < blows.Count; i++)
        {
            Assert.That(blows[i].IsAction, Is.EqualTo(i % 2 == 0));
            if (i > 0)
            {
                Assert.That(blows[i].AtUtc - blows[i - 1].AtUtc, Is.EqualTo(half));
            }
        }
    }

    /// <summary>
    /// After a pause (walking, crowd control) the champion lands one blow, not the ones it owes.
    /// </summary>
    [Test]
    public void APauseIsNotPaidBackWithABurst()
    {
        var rhythm = new MobaAttackRhythm();
        Assert.That(rhythm.TryTake(Start, 1.0), Is.Not.Null);
        var later = Start + TimeSpan.FromSeconds(5);
        var blow = rhythm.TryTake(later, 1.0);
        Assert.That(blow, Is.Not.Null);
        Assert.That(blow!.Value.AtUtc, Is.EqualTo(later - MobaAttackRhythm.MaxCarry));
        Assert.That(rhythm.TryTake(later, 1.0), Is.Null);
    }

    /// <summary>
    /// A jump holds the next blow back, and an action comes first after it.
    /// </summary>
    [Test]
    public void ADelayHoldsTheNextBlowAndPutsAnActionFirst()
    {
        var rhythm = new MobaAttackRhythm();
        rhythm.TryTake(Start, 1.0);
        rhythm.Delay(Start, TimeSpan.FromMilliseconds(500));
        Assert.That(rhythm.IsDue(Start + TimeSpan.FromMilliseconds(499)), Is.False);
        Assert.That(rhythm.TryTake(Start + TimeSpan.FromMilliseconds(500), 1.0)!.Value.IsAction, Is.True);
    }

    private static List<MobaAttackBeat> Run(double speedFactor, int shortestPulse, int longestPulse, int seed, int seconds)
    {
        var random = new Random(seed);
        var rhythm = new MobaAttackRhythm();
        var blows = new List<MobaAttackBeat>();
        var end = Start + TimeSpan.FromSeconds(seconds);
        for (var now = Start; now < end; now += TimeSpan.FromMilliseconds(random.Next(shortestPulse, longestPulse + 1)))
        {
            if (rhythm.TryTake(now, speedFactor) is { } blow)
            {
                blows.Add(blow);
            }
        }

        return blows;
    }
}
