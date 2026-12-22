// <copyright file="MuNormalShopsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The shops of the "MU normal" game: the merchants sell only the equipment of the first step, and the skills of all classes.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("B4AFA059-7518-4A7D-BC27-FC02D2389D78")]
public class MuNormalShopsUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: shops";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "The merchants sell only the equipment of the first step (Leather to Plate, Pad to Sphinx, Vine to Spirit and their weapons), with luck and +4, and the skills of all classes except the seven of level 220. Only for the MU normal server.";

    /// <summary>
    /// The highest drop level of a weapon or shield which the merchants still sell (Bronze Shield).
    /// </summary>
    internal const int MaximumWeaponDropLevel = 52;

    private const int StoreColumns = 8;

    private const int StoreRows = 15;

    private const byte OrbGroup = 12;

    private const byte ScrollGroup = 15;

    private const byte FirstWeaponGroup = 0;

    private const byte LastWeaponGroup = 6;

    private const byte FirstArmorGroup = 7;

    private const byte LastArmorGroup = 11;

    // The first set of each class: the other sets (Dragon, Legendary, Guardian, Red Wing...) fall or are bought from players.
    private static readonly string[] FirstStepSets =
    [
        "Leather", "Bronze", "Scale", "Brass", "Plate",
        "Pad", "Bone", "Sphinx",
        "Vine", "Silk", "Wind", "Spirit",
        "Mistery",
    ];

    // The seven skills of level 220: they fall or are bought from players.
    private static readonly (byte Group, short Number)[] NotSold =
    [
        (OrbGroup, 44), (OrbGroup, 45), (OrbGroup, 46), (OrbGroup, 47), (OrbGroup, 48), (ScrollGroup, 28), (ScrollGroup, 29),
    ];

    // Where each kind of skill is sold: the monster number of the merchant.
    private const short Pasi = 254;

    private const short Lala = 242;

    private const short Marce = 417;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalShops;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 18, 21, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Determines whether the merchants keep selling this item.
    /// </summary>
    /// <param name="definition">The item definition.</param>
    /// <returns><c>true</c>, if it is equipment of the first step, or no equipment at all.</returns>
    internal static bool IsSold(ItemDefinition definition)
    {
        if (definition.Group is >= FirstArmorGroup and <= LastArmorGroup)
        {
            return FirstStepSets.Any(set => (definition.Name.ToString() ?? string.Empty).StartsWith(set + " ", StringComparison.Ordinal));
        }

        if (definition.Group is >= FirstWeaponGroup and <= LastWeaponGroup)
        {
            return definition.DropLevel <= MaximumWeaponDropLevel;
        }

        return true;
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var stores = gameConfiguration.Monsters.Where(m => m.MerchantStore is { }).ToList();
        foreach (var store in stores.Select(m => m.MerchantStore!).Distinct())
        {
            foreach (var item in store.Items.Where(i => i.Definition is { } d && !IsSold(d)).ToList())
            {
                store.Items.Remove(item);
            }
        }

        var skills = gameConfiguration.Items
            .Where(i => i.Skill is { } && i.Group is OrbGroup or ScrollGroup && i.DropsFromMonsters && !NotSold.Contains((i.Group, i.Number)))
            .OrderBy(i => i.Group)
            .ThenBy(i => i.Number)
            .ToList();
        foreach (var definition in skills)
        {
            var merchant = stores.FirstOrDefault(m => m.Number == MerchantOf(definition));
            if (merchant?.MerchantStore is not { } store
                || store.Items.Any(i => i.Definition == definition))
            {
                continue;
            }

            if (FindFreeSlot(store, definition) is not { } slot)
            {
                continue;
            }

            var item = context.CreateNew<Item>();
            item.Definition = definition;
            item.Durability = 1;
            item.ItemSlot = slot;
            store.Items.Add(item);
        }

        return ValueTask.CompletedTask;
    }

    // The elf sells her orbs; the Summoner, the Dark Lord and the Rage Fighter buy at the scroll merchant; the rest at the mage.
    private static short MerchantOf(ItemDefinition definition)
    {
        var classes = definition.QualifiedCharacters.Select(c => c.Name.ToString() ?? string.Empty).ToList();
        bool Has(string name) => classes.Any(c => c.Contains(name, StringComparison.Ordinal));
        if (Has("Summoner") || Has("Lord Emperor") || Has("Fist Master") || Has("Rage Fighter"))
        {
            return Marce;
        }

        return Has("Elf") && !Has("Knight") && !Has("Wizard") ? Lala : Pasi;
    }

    private static byte? FindFreeSlot(ItemStorage store, ItemDefinition definition)
    {
        var used = new bool[StoreColumns * StoreRows];
        foreach (var other in store.Items.Where(i => i.Definition is { }))
        {
            for (var y = 0; y < other.Definition!.Height; y++)
            {
                for (var x = 0; x < other.Definition.Width; x++)
                {
                    var cell = other.ItemSlot + x + (y * StoreColumns);
                    if (cell < used.Length)
                    {
                        used[cell] = true;
                    }
                }
            }
        }

        for (var row = 0; row + definition.Height <= StoreRows; row++)
        {
            for (var column = 0; column + definition.Width <= StoreColumns; column++)
            {
                var fits = true;
                for (var y = 0; y < definition.Height && fits; y++)
                {
                    for (var x = 0; x < definition.Width && fits; x++)
                    {
                        fits = !used[((row + y) * StoreColumns) + column + x];
                    }
                }

                if (fits)
                {
                    return (byte)((row * StoreColumns) + column);
                }
            }
        }

        return null;
    }
}
