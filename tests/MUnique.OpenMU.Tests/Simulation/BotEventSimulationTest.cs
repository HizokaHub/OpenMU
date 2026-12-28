// <copyright file="BotEventSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// Bots which open an event, enter it with their ticket and wait until it throws them out again.
/// </summary>
[TestFixture]
public class BotEventSimulationTest
{
    /// <summary>
    /// Gets every level of the three events.
    /// </summary>
    private static IEnumerable<TestCaseData> AllLevels =>
        from type in new[] { MiniGameType.DevilSquare, MiniGameType.BloodCastle, MiniGameType.ChaosCastle }
        from gameLevel in Enumerable.Range(1, type == MiniGameType.BloodCastle ? 8 : 7)
        select new TestCaseData(type, gameLevel);

    /// <summary>
    /// The whole round of an event: it opens, lets in with the ticket, starts, ends and sends back.
    /// </summary>
    [TestCaseSource(nameof(AllLevels))]
    public async Task EnterAndLeaveAsync(MiniGameType type, int gameLevel)
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var definition = world.Configuration.MiniGameDefinitions.FirstOrDefault(d => d.Type == type && d.GameLevel == gameLevel && !d.RequiresMasterClass);
        definition ??= world.Configuration.MiniGameDefinitions.First(d => d.Type == type && d.GameLevel == gameLevel);
        var level = Math.Min(400, definition.MaximumCharacterLevel > 0 ? definition.MaximumCharacterLevel : 400);
        var bot = await world.AddBotAsync("Eventer", level: level, classNumber: (byte)(definition.RequiresMasterClass ? 7 : 4)).ConfigureAwait(false);
        var second = await world.AddBotAsync("Eventee", level: level, classNumber: (byte)(definition.RequiresMasterClass ? 7 : 4)).ConfigureAwait(false);
        definition.EnterDuration = TimeSpan.FromSeconds(2);
        definition.GameDuration = TimeSpan.FromSeconds(45);
        definition.ExitDuration = TimeSpan.FromSeconds(2);

        var starter = world.Context.PlugInManager.GetStrategy<MiniGameType, IPeriodicMiniGameStartPlugIn>(type);
        Assert.That(starter, Is.Not.Null, "the event has no start plugin");
        if (starter is ISupportDefaultCustomConfiguration configurable)
        {
            var configuration = configurable.CreateDefaultConfig();
            configuration.GetType().GetProperty("PreStartMessageDelay")?.SetValue(configuration, TimeSpan.Zero);
            starter.GetType().GetProperty("Configuration")!.SetValue(starter, configuration);
        }

        starter!.ForceStart();
        for (var i = 0; i < 4; i++)
        {
            await ((IPeriodicTaskPlugIn)starter).ExecuteTaskAsync(world.Context).ConfigureAwait(false);
            await Task.Delay(100).ConfigureAwait(false);
        }

        var before = bot.Player.CurrentMap!.Definition.Number;
        foreach (var who in new[] { bot, second })
        {
            var ticket = who.Player.PersistenceContext.CreateNew<Item>();
            ticket.Definition = definition.TicketItem;
            ticket.Level = (byte)definition.TicketItemLevel;
            ticket.Durability = 1;
            await who.Player.Inventory!.AddItemAsync(20, ticket).ConfigureAwait(false);
            who.Player.TryAddMoney(5_000_000);
            await new EnterMiniGameAction().TryEnterMiniGameAsync(who.Player, type, gameLevel, 20).ConfigureAwait(false);
            await who.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        }

        var answer = string.Join(" / ", Mock.Get(bot.View<IShowMiniGameEnterResultPlugIn>()).Invocations.Select(c => c.Arguments[^1]));
        Assert.That(bot.Player.CurrentMiniGame, Is.Not.Null, "not inside; answer: " + answer);
        Assert.That(bot.Player.CurrentMap!.Definition, Is.EqualTo(definition.Entrance!.Map));
        Assert.That(bot.Player.Inventory!.GetItem(20), Is.Null, "the ticket wasn't used up");
        TestContext.Out.WriteLine($"{definition.Name}: entró; respuesta {answer}");

        var game = bot.Player.CurrentMiniGame!;
        await Wait.UntilAsync(() => game.State == MiniGameState.Playing, "it never started; state " + game.State, 120).ConfigureAwait(false);
        await Task.Delay(8_000).ConfigureAwait(false);
        TestContext.Out.WriteLine($"empezó, monstruos cerca: {bot.Player.CurrentMap!.GetAttackablesInRange(bot.Player.Position, 60).OfType<MUnique.OpenMU.GameLogic.NPC.Monster>().Count()}");

        await Wait.UntilAsync(() => bot.Player.CurrentMap?.Definition != definition.Entrance.Map, "it never sent the player back", 150).ConfigureAwait(false);
        TestContext.Out.WriteLine($"volvió a {bot.Player.CurrentMap?.Definition.Name}; antes estaba en el mapa {before}");
    }
}
