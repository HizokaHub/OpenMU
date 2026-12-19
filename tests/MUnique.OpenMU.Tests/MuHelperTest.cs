// <copyright file="MuHelperTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Reflection;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuHelper;

/// <summary>
/// Tests for the MU Helper and its zen.
/// </summary>
[TestFixture]
public class MuHelperTest
{
    /// <summary>
    /// When the zen runs out the helper stops by itself; it can be stopped and started again afterwards.
    /// </summary>
    [Test]
    public async Task RunningOutOfZenStopsTheHelperAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes![Stats.Level] = 10;
        var helper = new MuHelper(player);
        var configuration = new MuHelperConfiguration
        {
            PayInterval = TimeSpan.FromMilliseconds(50),
            CostPerStage = new List<int> { 10 },
        };
        typeof(MuHelper).GetField("_configuration", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(helper, configuration);
        var cost = MuHelperZenCostCalculator.Calculate(player, configuration, DateTime.UtcNow);
        Assert.That(cost, Is.GreaterThan(0));

        // Enough for the start and one payment, not for the next one.
        player.Money = cost * 2;
        Assert.That(await helper.TryStartAsync().ConfigureAwait(false), Is.True);
        await Task.Delay(1000).ConfigureAwait(false);
        Assert.That(player.Money, Is.EqualTo(0));

        var stop = helper.StopAsync().AsTask();
        Assert.That(await Task.WhenAny(stop, Task.Delay(2000)).ConfigureAwait(false), Is.SameAs(stop), "stopping hangs");

        player.Money = cost;
        var start = helper.TryStartAsync().AsTask();
        Assert.That(await Task.WhenAny(start, Task.Delay(2000)).ConfigureAwait(false), Is.SameAs(start));
        Assert.That(await start.ConfigureAwait(false), Is.True, "it can be started again");
    }
}
