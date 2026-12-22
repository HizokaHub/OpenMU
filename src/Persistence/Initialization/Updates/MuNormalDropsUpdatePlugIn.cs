// <copyright file="MuNormalDropsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The drops of the "MU normal" game: normal and excellent items, jewels, Loch's Feather,
/// the failure of the +10 to +15 combinations and a fix of the Kantata set.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("3E8A1F65-7D24-4B09-A6C3-94F2B05E7D18")]
public class MuNormalDropsUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: drops and jewels";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Drop rates of items and jewels, excellent items kept at +6 when a +10 to +15 combination fails and the Kantata set fix. Apply after \"MU normal: base rules\". Only for the MU normal server.";

    private const int JewelOfGuardianNumber = 31;
    private const int GemstoneNumber = 41;
    private const short IcarusNumber = 10;
    private const short LandOfTrialsNumber = 31;

    private static readonly Guid JewelDropGroupId = new("00000200-0004-0000-0000-000000000000");
    private static readonly Guid RandomItemDropGroupId = new("00000200-0002-0000-0000-000000000000");
    private static readonly Guid ExcellentDropGroupId = new("00000200-0003-0000-0000-000000000000");

    /// <summary>
    /// The maps of the gemstones: Karutan, Swamp of Calmness, LaCleon and Vulcanus.
    /// </summary>
    private static readonly short[] GemstoneMaps = [80, 81, 56, 57, 63];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalDrops;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 13, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        UpdateItemDrops(gameConfiguration);
        UpdateJewelDrops(context, gameConfiguration);
        UpdateFeatherDrop(gameConfiguration);
        AddAncientDrop(context, gameConfiguration);
        UpdateCombinations(gameConfiguration);
        FixKantata(gameConfiguration);

        return ValueTask.CompletedTask;
    }

    private static void UpdateItemDrops(GameConfiguration gameConfiguration)
    {
        var randomItems = gameConfiguration.DropItemGroups.First(g => g.GetId() == RandomItemDropGroupId);
        randomItems.Chance = 0.03;
        randomItems.Description = "The common drop item group for random items (3 % drop chance)";

        var excellentItems = gameConfiguration.DropItemGroups.First(g => g.GetId() == ExcellentDropGroupId);
        excellentItems.Chance = 0.0004;
        excellentItems.Description = "The common drop item group for random excellent items (0.04 % drop chance)";

        // Every item can drop as excellent item, not only the ones far below the monster level.
        gameConfiguration.ExcellentItemDropLevelDelta = 0;

        // One out of ten excellent items has a second option.
        foreach (var definition in gameConfiguration.ItemOptions.Where(d => d.AddsRandomly && d.PossibleOptions.Any(o => object.Equals(o.OptionType, ItemOptionTypes.Excellent))))
        {
            definition.AddChance = 0.1f;
        }
    }

    private static void UpdateJewelDrops(IContext context, GameConfiguration gameConfiguration)
    {
        ItemDefinition Item(int group, int number) => gameConfiguration.Items.First(i => i.Group == group && i.Number == number);

        var chaos = Item(12, 15);
        chaos.MaximumDropLevel = null;
        Item(14, JewelOfGuardianNumber).DropLevel = Item(14, 14).DropLevel;
        Item(14, GemstoneNumber).DropLevel = Item(14, 22).DropLevel;

        var maps = gameConfiguration.Maps.Where(m => m.DropItemGroups.Any(g => g.GetId() == JewelDropGroupId)).ToList();
        var jewels = new (short Id, string Name, ItemDefinition Item, double Chance, short[]? Maps)[]
        {
            (1001, "Jewel of Bless", Item(14, 13), 0.0003, null),
            (1002, "Jewel of Soul", Item(14, 14), 0.0003, null),
            (1003, "Jewel of Life", Item(14, 16), 0.0002, null),
            (1004, "Jewel of Chaos", chaos, 0.00015, null),
            (1005, "Jewel of Creation", Item(14, 22), 0.00035, null),
            (1006, "Jewel of Guardian", Item(14, JewelOfGuardianNumber), 0.0001, null),
            (1007, "Gemstone", Item(14, GemstoneNumber), 0.00035, GemstoneMaps),
        };

        foreach (var jewel in jewels)
        {
            var group = context.CreateNew<DropItemGroup>();
            group.SetGuid(jewel.Id);
            group.ItemType = SpecialItemType.Jewel;
            group.Chance = jewel.Chance;
            group.Description = jewel.Name;
            group.PossibleItems.Add(jewel.Item);
            gameConfiguration.DropItemGroups.Add(group);
            foreach (var map in maps.Where(m => jewel.Maps is null || jewel.Maps.Contains(m.Number)))
            {
                map.DropItemGroups.Add(group);
            }
        }

        // The old group with all jewels and some other items is not used anymore.
        var oldGroup = gameConfiguration.DropItemGroups.First(g => g.GetId() == JewelDropGroupId);
        foreach (var map in maps)
        {
            map.DropItemGroups.Remove(oldGroup);
        }

        // The guardian jewel has the same chance in the Land of Trials as everywhere else.
        foreach (var map in gameConfiguration.Maps.Where(m => m.Number == LandOfTrialsNumber))
        {
            var guardianGroups = map.DropItemGroups
                .Where(g => g.Description == "Jewel of Guardian" && g.PossibleItems.Count == 1 && g.Chance > 0.0001)
                .ToList();
            guardianGroups.ForEach(g => map.DropItemGroups.Remove(g));
        }
    }

    private static void UpdateFeatherDrop(GameConfiguration gameConfiguration)
    {
        foreach (var map in gameConfiguration.Maps.Where(m => m.Number == IcarusNumber))
        {
            foreach (var group in map.DropItemGroups.Where(g => g.Description == "Loch's Feather"))
            {
                group.Chance = 0.005;
            }
        }
    }

    private static void AddAncientDrop(IContext context, GameConfiguration gameConfiguration)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.SetGuid(1008);
        group.ItemType = SpecialItemType.Ancient;
        group.Chance = 0.00001;
        group.Description = "Ancient item of the Land of Trials";
        gameConfiguration.DropItemGroups.Add(group);
        foreach (var map in gameConfiguration.Maps.Where(m => m.Number == LandOfTrialsNumber))
        {
            map.DropItemGroups.Add(group);
        }
    }

    private static void UpdateCombinations(GameConfiguration gameConfiguration)
    {
        var upgrades = gameConfiguration.Monsters
            .SelectMany(m => m.ItemCraftings)
            .Where(c => c.Name.ValueInNeutralLanguage.EndsWith("Item Combination", StringComparison.Ordinal)
                        && c.Name.ValueInNeutralLanguage.StartsWith('+'))
            .SelectMany(c => c.SimpleCraftingSettings?.RequiredItems ?? Enumerable.Empty<ItemCraftingRequiredItem>())
            .Where(r => r.Reference == 1 && r.FailResult == MixResult.Disappear);

        foreach (var requiredItem in upgrades)
        {
            requiredItem.FailResult = MixResult.ExcellentOrAncientKeptAtLevelSix;
        }
    }

    private static void FixKantata(GameConfiguration gameConfiguration)
    {
        // The excellent damage chance of this set was 1000 % instead of 10 %.
        var options = gameConfiguration.ItemSetGroups
            .Where(s => s.Name == "Kantata")
            .SelectMany(s => s.Options?.PossibleOptions ?? Enumerable.Empty<IncreasableItemOption>());
        foreach (var option in options)
        {
            if (object.Equals(option.PowerUpDefinition?.TargetAttribute, Stats.ExcellentDamageChance)
                && option.PowerUpDefinition?.Boost?.ConstantValue is { Value: > 1 } value)
            {
                value.Value = 0.10f;
            }
        }
    }
}
