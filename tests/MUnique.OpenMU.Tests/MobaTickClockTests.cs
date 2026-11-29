// <copyright file="MobaTickClockTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests for <see cref="MobaTickClock"/>.
/// </summary>
[TestFixture]
public class MobaTickClockTests
{
    private static readonly DateTime Start = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Three game servers tick one second apart each, a few hundred milliseconds out of step: every one is paid a whole second.</summary>
    [Test]
    public void EveryServerIsPaidItsOwnSeconds()
    {
        var clock = new MobaTickClock();
        var servers = new[] { new object(), new object(), new object() };
        var paid = new double[3];
        for (var second = 0; second < 10; second++)
        {
            for (var i = 0; i < servers.Length; i++)
            {
                paid[i] += clock.Advance(servers[i], Start.AddSeconds(second).AddMilliseconds(100 * i));
            }
        }

        Assert.That(paid, Is.All.EqualTo(10.0).Within(0.001));
    }

    /// <summary>A payment every five seconds with three game servers on one second timers, some ticks a little early: every server gets all of its own.</summary>
    [Test]
    public void EveryServerGetsAllItsPeriods()
    {
        var clock = new MobaTickClock();
        var servers = new[] { new object(), new object(), new object() };
        var paid = new int[3];
        for (var second = 0; second < 60; second++)
        {
            for (var i = 0; i < servers.Length; i++)
            {
                var early = second % 2 == 0 ? 0 : -8;
                if (clock.TryTakePeriod(servers[i], Start.AddSeconds(second).AddMilliseconds((100 * i) + early), TimeSpan.FromSeconds(5)))
                {
                    paid[i]++;
                }
            }
        }

        Assert.That(paid, Is.All.EqualTo(12));
    }

    /// <summary>A long pause is not paid all at once.</summary>
    [Test]
    public void ALongPauseIsCapped()
    {
        var clock = new MobaTickClock();
        var server = new object();
        clock.Advance(server, Start);

        Assert.That(clock.Advance(server, Start.AddSeconds(60)), Is.EqualTo(2.5));
    }
}
