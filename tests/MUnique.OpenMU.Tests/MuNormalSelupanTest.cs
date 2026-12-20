// <copyright file="MuNormalSelupanTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.Views.NPC;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// Tests for the room of Selupan and his prize, the protective amulet.
/// </summary>
[TestFixture]
public class MuNormalSelupanTest
{
    /// <summary>
    /// The eggs give one to three spiders, the phases follow his life, and a pool poisons after its warning.
    /// </summary>
    [Test]
    public void EggsPhasesAndPools()
    {
        Assert.That(MuNormalSelupanRoom.SpidersFor(0.0), Is.EqualTo(1));
        Assert.That(MuNormalSelupanRoom.SpidersFor(0.5), Is.EqualTo(2));
        Assert.That(MuNormalSelupanRoom.SpidersFor(0.9), Is.EqualTo(3));
        Assert.That(MuNormalSelupanRoom.GetPhase(0.9), Is.EqualTo((true, false)));
        Assert.That(MuNormalSelupanRoom.GetPhase(0.5), Is.EqualTo((false, true)));
        Assert.That(MuNormalSelupanRoom.GetPhase(0.2), Is.EqualTo((true, true)));

        var now = DateTime.UtcNow;
        var pools = new MuNormalPoisonPools();
        pools.Add(new Point(10, 10), now);
        Assert.That(pools.IsPoisoned(new Point(11, 9), now), Is.False);
        Assert.That(pools.IsPoisoned(new Point(11, 9), now + MuNormalPoisonPools.Warning), Is.True);
        Assert.That(pools.IsPoisoned(new Point(12, 10), now + MuNormalPoisonPools.Warning), Is.False);
        Assert.That(pools.Show(now + MuNormalPoisonPools.Warning + MuNormalPoisonPools.Duration), Is.Empty);
    }

    /// <summary>
    /// The seventh boss of the order is Selupan; he and his eggs are gone from the common nest.
    /// </summary>
    [Test]
    public void SelupanIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalSelupanRoom.Order), Is.True);
        foreach (var number in new short[] { 459, 460, 461, 462 })
        {
            var monster = new Mock<MonsterDefinition>();
            monster.SetupAllProperties();
            monster.Object.Number = number;
            Assert.That(MuNormalBosses.IsReplacedByRoom(monster.Object), Is.True);
        }
    }

    /// <summary>
    /// The amulet keeps the item of a failed upgrade, and doesn't go together with the talisman or a second one.
    /// </summary>
    [Test]
    public async Task AmuletProtectsAnUpgradeAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        await new MuNormalTalismanUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var alone = await MixAsync(1, 0).ConfigureAwait(false);
        Assert.That(alone.Error, Is.Null);
        Assert.That(alone.Rate, Is.EqualTo(60));

        // The item of level 9 is kept, the jewels aren't.
        Assert.That(alone.FailResultOfItem, Is.EqualTo(MixResult.StaysAsIs));
        Assert.That((await MixAsync(0, 0).ConfigureAwait(false)).FailResultOfItem, Is.Not.EqualTo(MixResult.StaysAsIs));
        Assert.That((await MixAsync(1, 1).ConfigureAwait(false)).Error, Is.EqualTo(CraftingResult.TooManyItems));
        Assert.That((await MixAsync(2, 0).ConfigureAwait(false)).Error, Is.EqualTo(CraftingResult.TooManyItems));

        async ValueTask<(CraftingResult? Error, int Rate, MixResult? FailResultOfItem)> MixAsync(int amulets, int talismans)
        {
            var settings = configuration.Monsters.SelectMany(m => m.ItemCraftings)
                .First(c => c.Name == "+10 Item Combination").SimpleCraftingSettings!;
            var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
            async ValueTask PutAsync(int slot, int group, int number, int level = 0, int durability = 1)
            {
                var item = player.PersistenceContext.CreateNew<Item>();
                item.Definition = configuration.Items.First(i => i.Group == group && i.Number == number);
                item.Level = (byte)level;
                item.Durability = durability;
                Assert.That(await player.TemporaryStorage!.AddItemAsync((byte)slot, item).ConfigureAwait(false), Is.True);
            }

            await PutAsync(0, 6, 0, 9, 22).ConfigureAwait(false);
            await PutAsync(2, 12, 15).ConfigureAwait(false);
            await PutAsync(16, 14, 13).ConfigureAwait(false);
            await PutAsync(24, 14, 14).ConfigureAwait(false);
            for (var i = 0; i < amulets; i++)
            {
                await PutAsync(3 + i, 14, 53, MuNormalAmulet.Level, 15).ConfigureAwait(false);
            }

            for (var i = 0; i < talismans; i++)
            {
                await PutAsync(6 + i, 14, 53, 0, 15).ConfigureAwait(false);
            }

            var error = new SimpleItemCraftingHandler(settings).TryGetRequiredItems(player, out var items, out var rate);
            var upgraded = items?.FirstOrDefault(i => i.Items.Any(x => x.Level == 9));
            return (error, rate, upgraded?.ItemRequirement.FailResult);
        }
    }
}
