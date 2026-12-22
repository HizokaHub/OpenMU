// <copyright file="MuNormalThirdClassQuestTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// The quest "Evidence of Strength" of the 3rd class from start to end on the real data: the own Hell Maine and Dark
/// Phoenix appear, die and drop their item only for the owner, and the quest can be completed with them.
/// </summary>
[TestFixture]
public class MuNormalThirdClassQuestTest
{
    /// <summary>
    /// Takes the quest, kills both own bosses, picks up the items and completes it.
    /// </summary>
    [Test]
    public async Task FromStartToEndAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        await new MuNormalRulesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        configuration.RecoveryInterval = int.MaxValue;

        var mapInitializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);
        var plugInManager = new PlugInManager(configuration.PlugInConfigurations.Where(p => p.TypeId == typeof(MuNormalFeaturePlugIn).GUID).ToList(), new NullLoggerFactory(), null, null);
        var gameContext = new GameContext(configuration, contextProvider, mapInitializer, new NullLoggerFactory(), plugInManager, NullDropGenerator.Instance, new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;
        var rules = gameContext.GetMuNormalRules();
        Assert.That(rules, Is.Not.Null);

        var player = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        var character = player.SelectedCharacter!;
        Mock.Get(character).Setup(c => c.QuestStates).Returns(new List<CharacterQuestState>());
        await gameContext.AddPlayerAsync(player).ConfigureAwait(false);
        player.Attributes![Stats.Level] = 400;
        player.TryAddMoney(10_000_000);

        var devin = configuration.Monsters.First(m => m.Number == 406);
        var quest = devin.Quests.First(q => q.Name == "Evidence of Strength");
        player.OpenedNpc = new NonPlayerCharacter(new MonsterSpawnArea(), devin, await gameContext.GetMapAsync(0).ConfigureAwait(false) ?? throw new InvalidOperationException());
        await new QuestStartAction().StartQuestAsync(player, quest.Group, quest.Number).ConfigureAwait(false);
        Assert.That(player.GetQuestState(quest.Group, quest.Number)?.ActiveQuest, Is.SameAs(quest));
        Assert.That(player.Money, Is.EqualTo(5_000_000));

        foreach (var (monsterNumber, mapNumber) in new[] { (MuNormalHellMaineRoom.Monster, MuNormalHellMaineRoom.MapNumber), (MuNormalDarkPhoenixRoom.Monster, MuNormalDarkPhoenixRoom.MapNumber) })
        {
            var required = quest.RequiredItems.First(r => r.DropItemGroup?.Monster?.Number == monsterNumber).Item!;
            var map = await EnterAsync(gameContext, player, mapNumber).ConfigureAwait(false);

            await MuNormalQuestBosses.TickAsync(gameContext, rules!).ConfigureAwait(false);
            var boss = map.GetAttackablesInRange(new(128, 128), 255).OfType<Monster>().Single(m => m.QuestOwner == player);
            Assert.That(boss.Definition.Number, Is.EqualTo(monsterNumber));

            await boss.ApplyBleedingDamageAsync(player, int.MaxValue).ConfigureAwait(false);
            var drop = await WaitForDropAsync(map, required).ConfigureAwait(false);

            player.Position = drop.Position;
            await new PickupItemAction().PickupItemAsync(player, drop.Id).ConfigureAwait(false);
            Assert.That(player.Inventory!.Items.Count(i => i.Definition == required), Is.EqualTo(1));

            // With the item he gets no further own boss.
            await MuNormalQuestBosses.TickAsync(gameContext, rules!).ConfigureAwait(false);
        }

        // The third item comes from a common monster.
        var completion = new QuestCompletionAction();
        await completion.CompleteQuestAsync(player, quest.Group, quest.Number).ConfigureAwait(false);
        Assert.That(player.GetQuestState(quest.Group, quest.Number)?.ActiveQuest, Is.SameAs(quest));

        var flame = player.PersistenceContext.CreateNew<Item>();
        flame.Definition = quest.RequiredItems.First(r => r.DropItemGroup?.Monster is null || r.DropItemGroup.Monster.Number is not (MuNormalHellMaineRoom.Monster or MuNormalDarkPhoenixRoom.Monster)).Item;
        flame.Durability = 1;
        Assert.That(await player.Inventory!.AddItemAsync(flame).ConfigureAwait(false), Is.True);

        var points = character.LevelUpPoints;
        await completion.CompleteQuestAsync(player, quest.Group, quest.Number).ConfigureAwait(false);
        Assert.That(player.GetQuestState(quest.Group)?.LastFinishedQuest, Is.SameAs(quest));
        Assert.That(character.LevelUpPoints, Is.EqualTo(points + 20));
        Assert.That(player.Inventory.Items, Is.Empty);
    }

    private static async ValueTask<GameMap> EnterAsync(IGameContext gameContext, Player player, ushort mapNumber)
    {
        var map = await gameContext.GetMapAsync(mapNumber).ConfigureAwait(false) ?? throw new InvalidOperationException();
        if (player.CurrentMap is { } current)
        {
            await current.RemoveAsync(player).ConfigureAwait(false);
        }

        player.SelectedCharacter!.CurrentMap = map.Definition;
        player.CurrentMap = map;
        await map.AddAsync(player).ConfigureAwait(false);
        player.IsAlive = true;
        return map;
    }

    private static async ValueTask<DroppedItem> WaitForDropAsync(GameMap map, ItemDefinition item)
    {
        for (var i = 0; i < 50; i++)
        {
            if (map.GetDropsInRange(new(128, 128), 255).OfType<DroppedItem>().FirstOrDefault(d => d.Item.Definition == item) is { } drop)
            {
                return drop;
            }

            await Task.Delay(100).ConfigureAwait(false);
        }

        throw new AssertionException($"{item.Name} was not dropped.");
    }
}
