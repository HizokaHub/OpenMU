// <copyright file="BotInvasionSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The invasions: their monsters appear when they start and leave when they end.
/// </summary>
[TestFixture]
public class BotInvasionSimulationTest
{
    /// <summary>
    /// Runs one whole invasion.
    /// </summary>
    /// <param name="type">The plugin of the invasion.</param>
    [TestCase(typeof(WhiteWizardInvasionPlugIn))]
    [TestCase(typeof(GoldenInvasionPlugIn))]
    [TestCase(typeof(RedDragonInvasionPlugIn))]
    public async Task AppearAndLeaveAsync(Type type)
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var plugIn = (IPeriodicTaskPlugIn)Activator.CreateInstance(type)!;
        var configuration = (PeriodicInvasionConfiguration)((ISupportDefaultCustomConfiguration)plugIn).CreateDefaultConfig();
        configuration.PreStartMessageDelay = TimeSpan.Zero;
        configuration.TaskDuration = TimeSpan.FromSeconds(8);
        configuration.Timetable.Clear();
        type.GetProperty("Configuration")!.SetValue(plugIn, configuration);

        var ids = configuration.Mobs.Select(m => m.MonsterId).ToHashSet();
        var mapIds = configuration.Mobs.SelectMany(m => m.MapIds).Distinct().ToList();
        async Task<List<string>> CountAsync()
        {
            var found = new List<string>();
            foreach (var mapId in mapIds)
            {
                var map = await world.Context.GetMapAsync(mapId).ConfigureAwait(false);
                var monsters = map!.GetAttackablesInRange(new Point(128, 128), 250).OfType<Monster>()
                    .Where(m => m.IsAlive && ids.Contains((ushort)m.Definition.Number));
                found.AddRange(monsters.GroupBy(m => m.Definition.Designation.ToString()).Select(g => $"{map.Definition.Name}: {g.Count()} {g.Key}"));
            }

            return found;
        }

        var before = await CountAsync().ConfigureAwait(false);
        plugIn.ForceStart();
        for (var i = 0; i < 3; i++)
        {
            await plugIn.ExecuteTaskAsync(world.Context).ConfigureAwait(false);
            await Task.Delay(500).ConfigureAwait(false);
        }

        var during = await CountAsync().ConfigureAwait(false);
        await Task.Delay(9000).ConfigureAwait(false);
        await plugIn.ExecuteTaskAsync(world.Context).ConfigureAwait(false);
        await Task.Delay(1000).ConfigureAwait(false);
        var after = await CountAsync().ConfigureAwait(false);

        TestContext.Out.WriteLine($"antes: {string.Join("; ", before)}");
        TestContext.Out.WriteLine($"durante: {string.Join("; ", during)}");
        TestContext.Out.WriteLine($"después: {string.Join("; ", after)}");
        Assert.That(during.Count, Is.GreaterThan(before.Count), "no monsters appeared");
        Assert.That(after.Count, Is.EqualTo(before.Count), "monsters stayed after the end");
    }
}
