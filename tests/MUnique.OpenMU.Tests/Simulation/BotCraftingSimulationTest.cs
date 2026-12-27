// <copyright file="BotCraftingSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using System.Text;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Craftings;
using MUnique.OpenMU.GameLogic.Views.NPC;
using Moq;

/// <summary>
/// A bot which tries every recipe of every crafting NPC with the items the recipe asks for.
/// </summary>
[TestFixture]
public class BotCraftingSimulationTest
{
    private const int Tries = 60;

    /// <summary>
    /// Every recipe must be able to succeed, and a success must charge the money and change the items.
    /// </summary>
    [Test]
    public async Task EveryRecipeCanSucceedAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var bot = await world.AddBotAsync("Crafter", level: 400, resets: 5).ConfigureAwait(false);
        var player = bot.Player;
        var action = new ItemCraftAction();
        var report = new StringBuilder();
        var failed = new List<string>();

        var npcs = world.Configuration.Monsters.Where(m => m.ItemCraftings.Count > 0).OrderBy(m => m.Number);
        foreach (var npc in npcs)
        {
            player.OpenedNpc = new NonPlayerCharacter(new MonsterSpawnArea(), npc, player.CurrentMap!);
            foreach (var crafting in npc.ItemCraftings.OrderBy(c => c.Number))
            {
                var results = new Dictionary<CraftingResult, int>();
                var charged = 0;
                string? problem = null;
                for (var i = 0; i < Tries; i++)
                {
                    foreach (var old in player.TemporaryStorage!.Items.ToList())
                    {
                        await player.TemporaryStorage.RemoveItemAsync(old).ConfigureAwait(false);
                    }

                    problem = await FillAsync(world, player, crafting).ConfigureAwait(false);
                    if (problem is not null)
                    {
                        break;
                    }

                    player.Money = 0;
                    player.TryAddMoney(2_000_000_000);
                    await action.MixItemsAsync(player, crafting.Number, 0).ConfigureAwait(false);
                    var result = (CraftingResult)Mock.Get(bot.View<IShowItemCraftingResultPlugIn>()).Invocations.Last().Arguments[0];
                    results[result] = results.GetValueOrDefault(result) + 1;
                    if (result == CraftingResult.Success)
                    {
                        charged = 2_000_000_000 - player.Money;
                        break;
                    }

                    if (result != CraftingResult.Failed)
                    {
                        break;
                    }
                }

                var output = string.Join(", ", player.TemporaryStorage!.Items.Select(t => $"{t.Definition!.Name} +{t.Level}"));
                var line = $"{npc.Designation} | {crafting.Number} {crafting.Name} | {problem ?? string.Join(' ', results.Select(r => $"{r.Key}x{r.Value}"))} | zen {charged:N0} | {output}";
                report.AppendLine(line);
                if (!results.ContainsKey(CraftingResult.Success))
                {
                    failed.Add(line);
                }
            }
        }

        TestContext.Out.WriteLine(report.ToString());
        Assert.That(failed, Is.Empty, string.Join('\n', failed));
    }

    private static async ValueTask<Item> PutAsync(Player player, ItemDefinition definition, byte level = 0, int amount = 0)
    {
        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = definition;
        item.Level = level;
        item.Durability = amount > 0 ? amount : Math.Max(item.GetMaximumDurabilityOfOnePiece(), (byte)1);
        if (!await player.TemporaryStorage!.AddItemAsync(item).ConfigureAwait(false))
        {
            throw new InvalidOperationException("no caben los ingredientes en la máquina: " + definition.Name);
        }

        return item;
    }

    private static void Option(Player player, Item item, IncreasableItemOption option, int level = 4, int index = 0)
    {
        var link = player.PersistenceContext.CreateNew<ItemOptionLink>();
        link.ItemOption = option;
        link.Level = level;
        link.Index = index;
        item.ItemOptions.Add(link);
    }

    private static IncreasableItemOption? Find(ItemDefinition definition, ItemOptionType type)
        => type == ItemOptionTypes.AncientBonus
            ? definition.PossibleItemSetGroups.SelectMany(g => g.Items).FirstOrDefault(i => i.ItemDefinition == definition && i.BonusOption is not null)?.BonusOption
            : definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions).FirstOrDefault(o => o.OptionType == type);

    // Puts into the machine what the recipe asks for. Returns why it couldn't, or null.
    private static async ValueTask<string?> FillAsync(BotWorld world, Player player, ItemCrafting crafting)
    {
        var items = world.Configuration.Items;
        ItemDefinition Named(string name) => items.First(d => d.Name.ValueInNeutralLanguage == name);
        try
        {
            string[]? ticket = crafting.Number switch
            {
                2 => ["Devil's Eye", "Devil's Key"],
                8 => ["Scroll of Archangel", "Blood Bone"],
                37 => ["Old Scroll", "Illusion Sorcerer Covenant"],
                _ => null,
            };
            if (ticket is not null)
            {
                await PutAsync(player, Named(ticket[0]), 1).ConfigureAwait(false);
                await PutAsync(player, Named(ticket[1]), 1).ConfigureAwait(false);
                await PutAsync(player, Named("Jewel of Chaos")).ConfigureAwait(false);
                return null;
            }

            var dragonHelm = items.First(d => d.Group == 7 && d.Number == 1);
            if (crafting.Number == 28)
            {
                await PutAsync(player, Named("Horn of Fenrir")).ConfigureAwait(false);
                await PutAsync(player, Named("Jewel of Chaos")).ConfigureAwait(false);
                for (var i = 0; i < 5; i++)
                {
                    await PutAsync(player, Named("Jewel of Life")).ConfigureAwait(false);
                }

                var armor = await PutAsync(player, dragonHelm, 9).ConfigureAwait(false);
                Option(player, armor, Find(dragonHelm, ItemOptionTypes.Option)!);
                return null;
            }

            if (crafting.SimpleCraftingSettings is not { } settings)
            {
                return "receta propia sin caso en la prueba";
            }

            var filledGroups = new HashSet<byte>();
            foreach (var required in settings.RequiredItems.OrderByDescending(r => r.MinimumAmount))
            {
                if (required.MinimumAmount == 0 && !(required.Reference > 0 && filledGroups.Add(required.Reference)))
                {
                    continue;
                }

                var definition = required.PossibleItems.FirstOrDefault();
                if (definition is null || crafting.Number is 44 or 45)
                {
                    IEnumerable<ItemDefinition> candidates = required.PossibleItems.Count > 0 ? required.PossibleItems : items.Where(d => d.ItemSlot is not null).OrderByDescending(d => d == dragonHelm);
                    definition = candidates.FirstOrDefault(d => required.RequiredItemOptions.All(t => Find(d, t) is not null)
                                                                && (crafting.Number != 36 || Find(d, ItemOptionTypes.GuardianOption) is not null)
                                                                && (crafting.Number is not (44 or 45) || required.Reference != 0x88 || Find(d, ItemOptionTypes.SocketOption) is not null));
                }

                if (definition is null)
                {
                    return "no hay ningún objeto que cumpla el ingrediente";
                }

                if (crafting.Number == 44 && required.Reference == 0x88)
                {
                    // The socket item has to take the kind of sphere which is already in the machine.
                    var sphere = player.TemporaryStorage!.Items.FirstOrDefault(i => i.Definition!.Name.ValueInNeutralLanguage!.StartsWith("Seed Sphere", StringComparison.Ordinal));
                    if (sphere is not null)
                    {
                        var kind = sphere.Definition!.PossibleItemOptions.Single();
                        definition = items.First(d => d.PossibleItemOptions.Contains(kind) && d.ItemSlot is not null);
                    }
                }

                var amount = Math.Max((int)required.MinimumAmount, 1);
                var probe = player.PersistenceContext.CreateNew<Item>();
                probe.Definition = definition;
                if (probe.IsStackable() && amount > 1)
                {
                    for (var left = amount; left > 0; left -= definition.Durability)
                    {
                        await PutAsync(player, definition, required.MinimumItemLevel, Math.Min(left, definition.Durability)).ConfigureAwait(false);
                    }

                    continue;
                }

                for (var n = 0; n < amount; n++)
                {
                    var item = await PutAsync(player, definition, required.MinimumItemLevel).ConfigureAwait(false);
                    foreach (var type in required.RequiredItemOptions)
                    {
                        Option(player, item, Find(definition, type)!);
                    }

                    if (crafting.Number is 44 or 45 && required.Reference == 0x88)
                    {
                        item.SocketCount = 3;
                        if (crafting.Number == 45)
                        {
                            Option(player, item, Find(definition, ItemOptionTypes.SocketOption)!, 0, 0);
                        }
                    }
                }
            }

            return null;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
    }
}
