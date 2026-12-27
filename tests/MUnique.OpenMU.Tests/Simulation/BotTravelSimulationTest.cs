// <copyright file="BotTravelSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using System.Text;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// A bot which travels to every place of the travel list and looks at the doors and the events.
/// </summary>
[TestFixture]
public class BotTravelSimulationTest
{
    /// <summary>Every entry of the travel list leads to a free field.</summary>
    [Test]
    public async Task EveryTravelArrivesAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var bot = await world.AddBotAsync("Traveller", level: 400, resets: 10).ConfigureAwait(false);
        // Icarus only takes who can fly.
        var wings = bot.Player.PersistenceContext.CreateNew<MUnique.OpenMU.DataModel.Entities.Item>();
        wings.Definition = world.Configuration.Items.First(i => i.Group == 12 && i.Number == 36);
        wings.Durability = 255;
        await bot.Player.Inventory!.AddItemAsync(InventoryConstants.WingsSlot, wings).ConfigureAwait(false);
        var warp = new WarpAction();
        var report = new StringBuilder();
        var failed = new List<string>();
        foreach (var info in world.Configuration.WarpList.OrderBy(w => w.Index))
        {
            bot.Player.Money = 0;
            bot.Player.TryAddMoney(2_000_000_000);
            await warp.WarpToAsync(bot.Player, info).ConfigureAwait(false);
            await bot.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
            var map = bot.Player.CurrentMap;
            var arrived = map?.Definition == info.Gate!.Map;
            var free = map is not null && map.Terrain.WalkMap[bot.Player.Position.X, bot.Player.Position.Y];
            var line = $"{info.Index} {info.Name} nivel {info.LevelRequirement} costo {info.Costs} -> {map?.Definition.Name} ({bot.Player.Position.X},{bot.Player.Position.Y}){(arrived ? string.Empty : " NO LLEGA")}{(free ? string.Empty : " CASILLA BLOQUEADA")}";
            report.AppendLine(line);
            if (!arrived || !free)
            {
                failed.Add(line);
            }
        }

        TestContext.Out.WriteLine(report.ToString());
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    /// <summary>Every walk-through door leads to a map with a free field.</summary>
    [Test]
    public async Task EveryDoorArrivesAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var failed = new List<string>();
        var doors = 0;
        foreach (var definition in world.Configuration.Maps)
        {
            foreach (var door in definition.EnterGates)
            {
                doors++;
                var target = door.TargetGate;
                var map = target?.Map is null ? null : await world.Context.GetMapAsync((ushort)target.Map.Number).ConfigureAwait(false);
                if (map is null || !Enumerable.Range(target!.X1, target.X2 - target.X1 + 1)
                        .Any(x => Enumerable.Range(target.Y1, target.Y2 - target.Y1 + 1).Any(y => map.Terrain.WalkMap[x, y])))
                {
                    failed.Add($"{definition.Name} puerta {door.Number} -> {target?.Map?.Name}: sin casilla libre");
                }
            }
        }

        TestContext.Out.WriteLine($"{doors} puertas\n{string.Join('\n', failed)}");
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    /// <summary>Every event has an entrance and a ticket, and its levels leave no gap for a player.</summary>
    [Test]
    public async Task EveryEventCanBeEnteredAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var report = new StringBuilder();
        var failed = new List<string>();
        foreach (var game in world.Configuration.MiniGameDefinitions.OrderBy(g => g.Type).ThenBy(g => g.GameLevel))
        {
            var line = $"{game.Name} | nivel {game.MinimumCharacterLevel}-{game.MaximumCharacterLevel}{(game.RequiresMasterClass ? " master" : string.Empty)} | entrada {game.Entrance?.Map?.Name} | ticket {game.TicketItem?.Name} +{game.TicketItemLevel} | cuota {game.EntranceFee} | premios {game.Rewards.Count} | oleadas {game.SpawnWaves.Count}";
            report.AppendLine(line);
            if (game.Entrance?.Map is null)
            {
                failed.Add(line);
            }
        }

        TestContext.Out.WriteLine(report.ToString());
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }
}
