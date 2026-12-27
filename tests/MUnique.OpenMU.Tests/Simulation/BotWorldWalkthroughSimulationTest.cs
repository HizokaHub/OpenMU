// <copyright file="BotWorldWalkthroughSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using System.Text;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;

/// <summary>
/// A bot which visits every NPC, buys and sells in every shop and uses every jewel.
/// </summary>
[TestFixture]
public class BotWorldWalkthroughSimulationTest
{
    /// <summary>Every NPC with a window, a shop or a machine must stand on some map.</summary>
    [Test]
    public async Task EveryUsefulNpcStandsSomewhereAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var report = new StringBuilder();
        var missing = new List<string>();
        foreach (var npc in world.Configuration.Monsters
                     .Where(m => m.ItemCraftings.Count > 0 || m.MerchantStore is not null || m.NpcWindow != NpcWindow.Undefined)
                     .OrderBy(m => m.Number))
        {
            var maps = world.Configuration.Maps
                .Where(map => map.MonsterSpawns.Any(s => s.MonsterDefinition == npc && s.SpawnTrigger == SpawnTrigger.Automatic))
                .Select(map => map.Name.ValueInNeutralLanguage)
                .ToList();
            var line = $"{npc.Number} {npc.Designation} | ventana {npc.NpcWindow} | tienda {npc.MerchantStore?.Items.Count ?? 0} | recetas {npc.ItemCraftings.Count} | {(maps.Count == 0 ? "EN NINGUN MAPA" : string.Join(", ", maps))}";
            report.AppendLine(line);
            if (maps.Count == 0 && (npc.ItemCraftings.Count > 0 || npc.MerchantStore is not null))
            {
                missing.Add(line);
            }
        }

        // Elphis has to be in a place players can reach, on a free field.
        var aida = await world.Context.GetMapAsync(33).ConfigureAwait(false);
        Assert.That(aida!.Terrain.WalkMap[82, 13], Is.True, "Elphis would stand in a wall");
        Assert.That(world.Configuration.Maps.First(m => m.Number == 33).MonsterSpawns.Any(s => s.MonsterDefinition!.Number == 368), Is.True);

        // Thompson and the wandering merchants aren't placed by the original data either.
        missing.RemoveAll(l => l.StartsWith("231 ", StringComparison.Ordinal) || l.StartsWith("248 ", StringComparison.Ordinal) || l.StartsWith("250 ", StringComparison.Ordinal));
        TestContext.Out.WriteLine(report.ToString());
        Assert.That(missing, Is.Empty, string.Join('\n', missing));
    }

    /// <summary>Every item of every shop can be bought and sold back.</summary>
    [Test]
    public async Task EveryShopSellsAndBuysAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var bot = await world.AddBotAsync("Buyer").ConfigureAwait(false);
        var player = bot.Player;
        var buy = new BuyNpcItemAction();
        var sell = new SellItemToNpcAction();
        var failed = new List<string>();
        var bought = 0;
        foreach (var npc in world.Configuration.Monsters.Where(m => m.MerchantStore is not null).OrderBy(m => m.Number))
        {
            player.OpenedNpc = new NonPlayerCharacter(new MonsterSpawnArea(), npc, player.CurrentMap!);
            foreach (var goods in npc.MerchantStore!.Items.OrderBy(i => i.ItemSlot))
            {
                player.Money = 0;
                player.TryAddMoney(2_000_000_000);
                var before = player.Inventory!.Items.ToList();
                await buy.BuyItemAsync(player, goods.ItemSlot).ConfigureAwait(false);
                var item = player.Inventory.Items.Except(before).FirstOrDefault()
                           ?? player.Inventory.Items.FirstOrDefault(i => i.Definition == goods.Definition);
                if (item is null)
                {
                    failed.Add($"{npc.Designation}: no se pudo comprar {goods.Definition!.Name} +{goods.Level}");
                    continue;
                }

                bought++;
                var price = 2_000_000_000 - player.Money;
                player.Money = 0;
                if (!await sell.SellItemAsync(player, item.ItemSlot).ConfigureAwait(false))
                {
                    failed.Add($"{npc.Designation}: no se pudo vender {goods.Definition!.Name}");
                    await player.Inventory.RemoveItemAsync(item).ConfigureAwait(false);
                }
                else if (price > 0 && player.Money >= price)
                {
                    failed.Add($"{npc.Designation}: {goods.Definition!.Name} se compra a {price} y se vende a {player.Money} (se gana zen)");
                }
            }
        }

        TestContext.Out.WriteLine($"comprados {bought}\n{string.Join('\n', failed)}");
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    /// <summary>Every jewel does its work on an item of the bag.</summary>
    [Test]
    public async Task EveryJewelWorksAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var bot = await world.AddBotAsync("Jeweler").ConfigureAwait(false);
        var player = bot.Player;
        var consume = new ItemConsumeAction();
        var report = new StringBuilder();
        var failed = new List<string>();
        ItemDefinition Named(string name) => world.Configuration.Items.First(d => d.Name.ValueInNeutralLanguage == name);

        async Task<Item> PutAsync(ItemDefinition definition, byte slot, byte level = 0)
        {
            var item = player.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Level = level;
            item.Durability = Math.Max(item.GetMaximumDurabilityOfOnePiece(), (byte)1);
            Assert.That(await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false), Is.True, "slot " + slot);
            return item;
        }

        async Task TryAsync(string what, string jewel, ItemDefinition target, byte level, Func<Item, bool> worked, Action<Item>? prepare = null)
        {
            var success = false;
            string state = string.Empty;
            for (var i = 0; i < 80 && !success; i++)
            {
                foreach (var old in player.Inventory!.Items.ToList())
                {
                    await player.Inventory.RemoveItemAsync(old).ConfigureAwait(false);
                }

                var targetItem = await PutAsync(target, 30, level).ConfigureAwait(false);
                prepare?.Invoke(targetItem);
                await PutAsync(Named(jewel), 20).ConfigureAwait(false);
                await consume.HandleConsumeRequestAsync(player, 20, 30, FruitUsage.Undefined).ConfigureAwait(false);
                success = worked(targetItem);
                state = $"+{targetItem.Level} [{string.Join(", ", targetItem.ItemOptions.Select(o => $"{o.ItemOption?.OptionType?.Name} {o.Level}"))}]";
            }

            var line = $"{what}: {(success ? "OK" : "NO FUNCIONA")} {target.Name} {state}";
            report.AppendLine(line);
            if (!success)
            {
                failed.Add(line);
            }
        }

        var helm = world.Configuration.Items.First(d => d.Group == 7 && d.Number == 1);
        var sword = world.Configuration.Items.First(d => d.Group == 0 && d.Number == 1);
        bool Has(Item item, ItemOptionType type) => item.ItemOptions.Any(o => o.ItemOption?.OptionType == type);

        await TryAsync("Bless sube +0 a +1", "Jewel of Bless", helm, 0, i => i.Level == 1).ConfigureAwait(false);
        await TryAsync("Soul sube +6 a +7", "Jewel of Soul", helm, 6, i => i.Level == 7).ConfigureAwait(false);
        await TryAsync("Life agrega opcion", "Jewel of Life", sword, 0, i => Has(i, ItemOptionTypes.Option)).ConfigureAwait(false);
        await TryAsync("Harmony agrega opcion", "Jewel of Harmony", helm, 9, i => Has(i, ItemOptionTypes.HarmonyOption)).ConfigureAwait(false);
        await TryAsync(
            "Refine stone sube Harmony",
            "Higher refine stone",
            helm,
            13,
            i => i.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.HarmonyOption && o.Level > o.ItemOption.LevelDependentOptions.Min(l => l.Level)),
            item =>
            {
                var option = item.Definition!.PossibleItemOptions.SelectMany(o => o.PossibleOptions).First(o => o.OptionType == ItemOptionTypes.HarmonyOption && o.LevelDependentOptions.Count > 2);
                var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
                link.ItemOption = option;
                link.Level = option.LevelDependentOptions.Min(l => l.Level);
                item.ItemOptions.Add(link);
            }).ConfigureAwait(false);

        TestContext.Out.WriteLine(report.ToString());
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    /// <summary>A character resets at level 400, pays for it and can do it again; without zen it can't.</summary>
    [Test]
    public async Task ResetWorksAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var bot = await world.AddBotAsync("Resetter", level: 400).ConfigureAwait(false);
        var player = bot.Player;
        var action = new MUnique.OpenMU.GameLogic.Resets.ResetCharacterAction(player);

        await action.ResetCharacterAsync().ConfigureAwait(false);
        Assert.That((int)player.Attributes![Stats.Level], Is.EqualTo(400), "without zen there is no reset; " + string.Join(" / ", bot.Messages));

        player.TryAddMoney(5_000_000);
        await action.ResetCharacterAsync().ConfigureAwait(false);
        TestContext.Out.WriteLine($"nivel {player.Attributes[Stats.Level]} resets {player.Attributes[Stats.Resets]} zen {player.Money} fuerza {player.Attributes[Stats.BaseStrength]} puntos {player.SelectedCharacter!.LevelUpPoints}; {string.Join(" / ", bot.Messages)}");
        Assert.That((int)player.Attributes[Stats.Level], Is.EqualTo(10));
        Assert.That((int)player.Attributes[Stats.Resets], Is.EqualTo(1));
        Assert.That(player.Money, Is.EqualTo(4_000_000));
    }
}
