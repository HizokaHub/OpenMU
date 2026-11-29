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
