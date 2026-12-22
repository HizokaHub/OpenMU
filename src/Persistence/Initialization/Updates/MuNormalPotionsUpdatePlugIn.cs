// <copyright file="MuNormalPotionsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The potions of the "MU normal" game: only the large complex potion and the large mana potion.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("7B1D4C92-5E3A-4F68-9D07-2C86A4E1B359")]
public class MuNormalPotionsUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: potions";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Only large complex and large mana potions: they stack to 255, fall in stacks of 5 and are the only ones the merchants sell. Apply after \"MU normal: base rules\". Only for the MU normal server.";

    private const byte MaximumStack = 255;

    private static readonly Guid RandomItemDropGroupId = new("00000200-0002-0000-0000-000000000000");

    // Apple, healing, mana, shield and complex potions.
    private static readonly short[] PotionNumbers = [0, 1, 2, 3, 4, 5, 6, 35, 36, 37, 38, 39, 40];

    private static readonly byte[] StoreStacks = [1, 10, 100, MaximumStack];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalPotions;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 17, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var definition in gameConfiguration.Items.Where(IsAnyPotion))
        {
            definition.DropsFromMonsters = false;
        }

        var complex = gameConfiguration.Items.First(i => i.Group == MuNormalPotions.Group && i.Number == MuNormalPotions.LargeComplex);
        var mana = gameConfiguration.Items.First(i => i.Group == MuNormalPotions.Group && i.Number == MuNormalPotions.LargeMana);
        foreach (var potion in new[] { complex, mana })
        {
            potion.Durability = MaximumStack;

            // The drop group decides the monsters, not the level of the potion.
            potion.DropLevel = 0;
        }

        AddDrop(context, gameConfiguration, 1009, "Large Complex Potion", complex, 0.02);
        AddDrop(context, gameConfiguration, 1010, "Large Mana Potion", mana, 0.01);
        UpdateStores(context, gameConfiguration, complex, mana);

        return ValueTask.CompletedTask;
    }

    private static bool IsAnyPotion(ItemDefinition definition)
        => definition.Group == MuNormalPotions.Group && PotionNumbers.Contains(definition.Number);

    private static void AddDrop(IContext context, GameConfiguration gameConfiguration, short id, string name, ItemDefinition potion, double chance)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.SetGuid(id);
        group.ItemType = SpecialItemType.RandomItem;
        group.Chance = chance;
        group.Description = name;
        group.PossibleItems.Add(potion);
        gameConfiguration.DropItemGroups.Add(group);
        foreach (var map in gameConfiguration.Maps.Where(m => m.DropItemGroups.Any(g => g.GetId() == RandomItemDropGroupId)))
        {
            map.DropItemGroups.Add(group);
        }
    }

    private static void UpdateStores(IContext context, GameConfiguration gameConfiguration, ItemDefinition complex, ItemDefinition mana)
    {
        foreach (var store in gameConfiguration.Monsters.Select(m => m.MerchantStore).OfType<ItemStorage>().Distinct())
        {
            var potions = store.Items.Where(i => i.Definition is { } definition && IsAnyPotion(definition)).ToList();
            var freeSlots = new Queue<byte>(potions.Select(i => i.ItemSlot).OrderBy(slot => slot));
            potions.ForEach(item => store.Items.Remove(item));

            foreach (var stack in StoreStacks)
            {
                foreach (var definition in new[] { complex, mana })
                {
                    if (freeSlots.Count == 0)
                    {
                        break;
                    }

                    var item = context.CreateNew<Item>();
                    item.Definition = definition;
                    item.Durability = stack;
                    item.ItemSlot = freeSlots.Dequeue();
                    store.Items.Add(item);
                }
            }
        }
    }
}
