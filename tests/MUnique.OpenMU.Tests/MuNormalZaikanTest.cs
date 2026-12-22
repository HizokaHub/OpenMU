// <copyright file="MuNormalZaikanTest.cs" company="MUnique">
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
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// Tests for the room of Zaikan and his prize, the talisman of luck.
/// </summary>
[TestFixture]
public class MuNormalZaikanTest
{
    /// <summary>
    /// He calls a wave at 75, 50 and 25 % of his life, with more helpers for more fighters.
    /// </summary>
    [Test]
    public void WavesOfHelpers()
    {
        Assert.That(MuNormalZaikanRoom.GetDueWaves(0.8), Is.EqualTo(0));
        Assert.That(MuNormalZaikanRoom.GetDueWaves(0.75), Is.EqualTo(1));
        Assert.That(MuNormalZaikanRoom.GetDueWaves(0.3), Is.EqualTo(2));
        Assert.That(MuNormalZaikanRoom.GetDueWaves(0.1), Is.EqualTo(3));
        Assert.That(MuNormalZaikanRoom.GetHelperCount(1), Is.EqualTo(4));
        Assert.That(MuNormalZaikanRoom.GetHelperCount(10), Is.EqualTo(7));
    }

    /// <summary>
    /// The fourth boss of the order is Zaikan, and his common version is gone from the maps.
    /// </summary>
    [Test]
    public void ZaikanIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalZaikanRoom.Order), Is.True);
        var zaikan = new Mock<MonsterDefinition>();
        zaikan.SetupAllProperties();
        zaikan.Object.Number = MuNormalZaikanRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(zaikan.Object), Is.True);
    }

    /// <summary>
    /// The update creates the talisman once, and it adds 15 points to an upgrade, up to 95 %.
    /// </summary>
    [Test]
    public async Task TalismanAddsSuccessToAnUpgradeAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalTalismanUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new MuNormalTalismanUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        var talisman = configuration.Items.Single(i => i.Group == 14 && i.Number == 53);
        Assert.That(talisman.Durability, Is.EqualTo(15));

        // The +10 combination has 60 %, the +15 combination 50 %.
        Assert.That(await RateAsync(10, false, 0).ConfigureAwait(false), Is.EqualTo((null as CraftingResult?, 60)));
        Assert.That(await RateAsync(10, false, 1).ConfigureAwait(false), Is.EqualTo((null as CraftingResult?, 75)));
        Assert.That(await RateAsync(15, false, 1).ConfigureAwait(false), Is.EqualTo((null as CraftingResult?, 65)));
        Assert.That(await RateAsync(10, true, 1).ConfigureAwait(false), Is.EqualTo((null as CraftingResult?, 95)));
        Assert.That((await RateAsync(10, false, 2).ConfigureAwait(false)).Error, Is.EqualTo(CraftingResult.TooManyItems));

        async ValueTask<(CraftingResult? Error, int Rate)> RateAsync(int targetLevel, bool luck, int talismans)
        {
            var settings = configuration.Monsters.SelectMany(m => m.ItemCraftings)
                .First(c => c.Name == $"+{targetLevel} Item Combination").SimpleCraftingSettings!;
            var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
            async ValueTask PutAsync(int slot, int group, int number, int level = 0, int durability = 1, bool withLuck = false)
            {
                var item = player.PersistenceContext.CreateNew<Item>();
                item.Definition = configuration.Items.First(i => i.Group == group && i.Number == number);
                item.Level = (byte)level;
                item.Durability = durability;
                if (withLuck)
                {
                    var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
                    link.ItemOption = configuration.ItemOptions.SelectMany(o => o.PossibleOptions).First(o => o.OptionType == DataModel.Configuration.Items.ItemOptionTypes.Luck);
                    item.ItemOptions.Add(link);
                }

                Assert.That(await player.TemporaryStorage!.AddItemAsync((byte)slot, item).ConfigureAwait(false), Is.True);
            }

            // A small shield (2x2), one chaos and the bless and soul jewels of the level, in the box of 8x4.
            await PutAsync(0, 6, 0, targetLevel - 1, 22, luck).ConfigureAwait(false);
            await PutAsync(2, 12, 15).ConfigureAwait(false);
            for (var i = 0; i < targetLevel - 9; i++)
            {
                await PutAsync(16 + i, 14, 13).ConfigureAwait(false);
                await PutAsync(24 + i, 14, 14).ConfigureAwait(false);
            }

            for (var i = 0; i < talismans; i++)
            {
                await PutAsync(3 + i, 14, 53, 0, 15).ConfigureAwait(false);
            }

            var error = new SimpleItemCraftingHandler(settings).TryGetRequiredItems(player, out _, out var rate);
            return (error, rate);
        }
    }
}
