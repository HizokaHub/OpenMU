// <copyright file="MobaShopTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the MOBA shop catalog and prices against the real Season 6 configuration.
/// </summary>
[TestFixture]
public class MobaShopTests
{
    private const byte HasOptionFlag = 0x01;
    private const byte HasLuckFlag = 0x02;
    private const byte HasExcellentFlag = 0x08;
    private const int OptionsByteIndex = 4;
    private const int OptionByteIndex = 5;
    private const byte ExcellentMask = 0x3F;

    // Third-class representative of every champion family.
    private static readonly byte[] FamilyClassNumbers = { 3, 7, 11, 13, 17, 23, 25 };

    private GameConfiguration _gameConfiguration = null!;

    /// <summary>Loads the Season 6 configuration.</summary>
    [OneTimeSetUp]
    public async ValueTask SetupAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(3, true).ConfigureAwait(false);
        this._gameConfiguration = (await contextProvider.CreateNewConfigurationContext().GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    /// <summary>Every non-set catalog entry points to an existing item definition.</summary>
    [Test]
    public void CatalogItemsExist()
    {
        var missing = MobaShopCatalog.Entries
            .Where(e => e.Category is not (MobaShopCategory.Sets or MobaShopCategory.SetsSustain))
            .Where(e => !this._gameConfiguration.Items.Any(d => d.Group == e.Group && d.Number == e.Number))
            .Select(e => $"{e.Category} {e.Group},{e.Number}")
            .ToList();

        Assert.That(missing, Is.Empty);
    }

    /// <summary>Every family gets a recommended path of at least five steps, each on a page which exists and in an increasing order of tier.</summary>
    /// <param name="classNumber">The class number.</param>
    [TestCaseSource(nameof(FamilyClassNumbers))]
    public void EveryFamilyHasARecommendedPath(byte classNumber)
    {
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
        var steps = MobaShopGuide.StepsFor(this._gameConfiguration, characterClass);
        Assert.That(steps.Count, Is.GreaterThanOrEqualTo(5), characterClass.Name);
        Assert.That(steps.All(s => s.Page < MobaShopCatalog.Pages.Count && s.Price > 0), Is.True, characterClass.Name);
        Assert.That(steps.Select(s => (int)s.Tier), Is.Ordered, characterClass.Name);
    }

    /// <summary>The perfection jewel takes a tier 1 piece to the full stats of tier 3 and refuses what it cannot improve.</summary>
    [Test]
    public void ThePerfectionJewelMaximizesAnItem()
    {
        MobaBorrowedSets.EnsureConfigured(this._gameConfiguration);
        var entry = MobaShopCatalog.Entries.First(e => e.Category == MobaShopCategory.Weapons && e.Tier == MobaShopTier.T1 && e.Quantity == 1);
        var definition = this._gameConfiguration.Items.First(d => d.Group == entry.Group && d.Number == entry.Number);
        var item = MobaShop.CreateItem(definition, entry);
        var full = MobaShop.CreateItem(definition, entry with { Tier = MobaShopTier.T3 });
        Assert.That(MobaPerfection.TryMaximize(item), Is.Null);
        Assert.That(item.Level, Is.EqualTo(full.Level));
        Assert.That(item.ItemOptions.Count, Is.EqualTo(full.ItemOptions.Count));
        Assert.That(MobaPerfection.TryMaximize(item), Is.Not.Null, "already at the maximum");

        var potion = this._gameConfiguration.Items.First(d => d.Group == 14 && d.Number == 3);
        Assert.That(MobaPerfection.TryMaximize(new MUnique.OpenMU.GameLogic.TemporaryItem { Definition = potion }), Is.Not.Null);
    }

    /// <summary>The "if you buy it" numbers of a weapon, a set piece and a ring come out quickly and with values.</summary>
    [Test]
    public void ThePreviewOfAnItemIsFastAndHasNumbers()
    {
        var factory = new MUnique.OpenMU.GameLogic.ItemPowerUpFactory(NullLogger<MUnique.OpenMU.GameLogic.ItemPowerUpFactory>.Instance);
        var report = new List<string>();
        foreach (var category in new[] { MobaShopCategory.Weapons, MobaShopCategory.Sets, MobaShopCategory.Accessories })
        {
            var entry = MobaShopCatalog.Entries.First(e => e.Category == category && e.Tier == MobaShopTier.T2 && e.Quantity == 1);
            var definition = this._gameConfiguration.Items.First(d => d.Group == entry.Group && d.Number == entry.Number);
            var item = MobaShop.CreateItem(definition, entry);
            var slot = (byte)definition.ItemSlot!.ItemSlots.First();
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var delta = MobaShopPreview.DeltaOf(factory, item, slot);
            stopwatch.Stop();
            report.Add($"{category} {definition.Name} slot {slot}: {stopwatch.ElapsedMilliseconds} ms, " + string.Join(", ", delta.Where(d => Math.Abs(d.Value) > 0).Select(d => $"{d.Key}={d.Value:0.#}")));
            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(500), report.Last());
        }

        TestContext.Out.WriteLine(string.Join(Environment.NewLine, report));
        Assert.That(report.Any(r => r.Contains('=')), Is.True, string.Join(" | ", report));
    }

    /// <summary>A set is sold once: no set repeats for a class (with other option mixes), and a set number is in the same tier for every class.</summary>
    [Test]
    public void EverySetIsSoldOnce()
    {
        var sets = MobaShopCatalog.Entries.Where(e => e.Category is MobaShopCategory.Sets or MobaShopCategory.SetsSustain && e.Families is { Length: > 0 }).ToList();
        var repeated = sets
            .GroupBy(e => (Family: e.Families![0], e.Group, e.Number))
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key.Family} set {g.Key.Number} piece {g.Key.Group} x{g.Count()}")
            .ToList();
        Assert.That(repeated, Is.Empty);

        var tiersOfASet = sets.GroupBy(e => e.Number).Where(g => g.Select(e => e.Tier).Distinct().Count() > 1).Select(g => $"set {g.Key}").ToList();
        Assert.That(tiersOfASet, Is.Empty);
    }

    /// <summary>The champion of every family can wear the armour of every set the shop lists for it (the Magic Gladiator has no helm, the Rage Fighter no pants in its own sets).</summary>
    /// <param name="classNumber">The class number.</param>
    [TestCaseSource(nameof(FamilyClassNumbers))]
    public void EveryListedSetCanBeWorn(byte classNumber)
    {
        MobaBorrowedSets.EnsureConfigured(this._gameConfiguration);
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
        var family = MobaPassives.FamilyOf(classNumber);
        var unwearable = MobaShopCatalog.Entries
            .Where(e => e.Category is MobaShopCategory.Sets or MobaShopCategory.SetsSustain && e.Families is { Length: > 0 } && e.Families[0] == family)
            .Where(e => e.Group == 8)
            .Where(e => this._gameConfiguration.Items.FirstOrDefault(d => d.Group == e.Group && d.Number == e.Number) is not { } definition || !definition.QualifiedCharacters.Contains(characterClass))
            .Select(e => $"{characterClass.Name}: set {e.Number} (armor) is not wearable")
            .ToList();

        Assert.That(unwearable, Is.Empty);
    }

    /// <summary>Every family sees items on every menu page, they all fit on the merchant grid and no page is nearly empty.</summary>
    /// <param name="classNumber">The class number.</param>
    [TestCaseSource(nameof(FamilyClassNumbers))]
    public void EveryPageHasItemsAndFits(byte classNumber)
    {
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
        for (var page = 0; page < MobaShopCatalog.Pages.Count; page++)
        {
            var items = MobaShop.BuildPageItems(this._gameConfiguration, characterClass, page, out var overflow);
            var cells = items.Sum(i => i.Definition!.Width * i.Definition.Height);
            var name = $"{characterClass.Name}: {MobaShopCatalog.Pages[page].Name}";
            TestContext.Out.WriteLine($"{name} -> {cells} celdas, overflow {overflow}");

            // Each category starts on its own row: the row ranges of the categories never overlap
            // and follow the page's category order.
            var rowRanges = items
                .GroupBy(i => MobaShopCatalog.Entries.First(e => MobaShopCatalog.Pages[page].Categories.Contains(e.Category) && e.Group == i.Definition!.Group && e.Number == i.Definition.Number).Category)
                .Select(g => (Category: g.Key, Min: g.Min(i => i.ItemSlot / MobaShop.GridColumns), Max: g.Max(i => (i.ItemSlot / MobaShop.GridColumns) + i.Definition!.Height - 1)))
                .OrderBy(r => MobaShopCatalog.Pages[page].Categories.ToList().IndexOf(r.Category))
                .ToList();
            TestContext.Out.WriteLine(name + " rows: " + string.Join("; ", rowRanges.Select(r => $"{r.Category} {r.Min}-{r.Max}")));
            for (var i = 1; i < rowRanges.Count && !MobaShopCatalog.Pages[page].PackTogether; i++)
            {
                Assert.That(rowRanges[i].Min, Is.GreaterThan(rowRanges[i - 1].Max), name + " categories overlap in rows");
            }

            Assert.Multiple(() =>
            {
                Assert.That(items, Is.Not.Empty, name);
                Assert.That(overflow, Is.Zero, name);
                Assert.That(cells, Is.GreaterThanOrEqualTo(10), name + " is nearly empty");
                Assert.That(items.Select(i => i.ItemSlot).Distinct().Count(), Is.EqualTo(items.Count), name + " slots");
            });
        }
    }

    /// <summary>Each tier of a slot costs 2.5 times the previous one (a 150 % gap): 100 / 250 / 625.</summary>
    [Test]
    public void TiersHaveAOneHundredFiftyPercentGap()
    {
        foreach (var family in new[] { MobaFamily.Wizard, MobaFamily.Knight, MobaFamily.Elf, MobaFamily.Summoner })
        {
            var weapons = MobaShopCatalog.Entries
                .Where(e => e.Category == MobaShopCategory.Weapons && e.Families!.Contains(family) && e.Variant == MobaShopVariant.Standard && e.Quantity == 1)
                .GroupBy(e => e.Tier)
                .ToDictionary(g => g.Key, g => MobaShop.PriceOfEntry(this._gameConfiguration, g.First()));
            Assert.Multiple(() =>
            {
                Assert.That(weapons[MobaShopTier.T2], Is.EqualTo(weapons[MobaShopTier.T1] * MobaShop.TierPriceRatio).Within(20), family.ToString());
                Assert.That(weapons[MobaShopTier.T3], Is.EqualTo(weapons[MobaShopTier.T1] * MobaShop.TierPriceRatio * MobaShop.TierPriceRatio).Within(50), family.ToString());
            });
        }
    }

    /// <summary>The Aegis barrier grows with the off-hand tier.</summary>
    [Test]
    public void AegisBarrierGrowsWithOffhandTier()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaCastEffects.AegisFractionOf(0), Is.EqualTo(0));
            Assert.That(MobaCastEffects.AegisFractionOf(1), Is.EqualTo(0.10));
            Assert.That(MobaCastEffects.AegisFractionOf(2), Is.EqualTo(0.15));
            Assert.That(MobaCastEffects.AegisFractionOf(3), Is.EqualTo(0.20));
        });
    }

    /// <summary>No shield gives a skill, neither bought nor dropped.</summary>
    [Test]
    public void ShieldsGiveNoSkill()
    {
        var withSkill = MobaShopCatalog.Entries
            .Where(e => e.Category == MobaShopCategory.Offhand && e.Group == 6)
            .Select(e => (Entry: e, Definition: this._gameConfiguration.Items.First(d => d.Group == e.Group && d.Number == e.Number)))
            .Where(c => MobaShop.CreateItem(c.Definition, c.Entry).HasSkill
                        || MobaShop.CreateRolledItem(c.Definition, 9, 2, true, 1, true, MobaShopVariant.Standard).HasSkill)
            .Select(c => c.Definition.Name.ToString())
            .ToList();

        Assert.That(withSkill, Is.Empty);
    }

    /// <summary>Every book of the catalog carries a skill its classes can cast, and the pieces are sold with it.</summary>
    [Test]
    public void EveryBookCarriesACastableSkill()
    {
        var problems = new List<string>();
        foreach (var entry in MobaShopCatalog.Entries.Where(e => e.Category == MobaShopCategory.Offhand && e.Group != 6))
        {
            var definition = this._gameConfiguration.Items.First(d => d.Group == entry.Group && d.Number == entry.Number);
            if (definition.Skill is not { } skill)
            {
                problems.Add($"{definition.Name}: no skill");
                continue;
            }

            var missing = definition.QualifiedCharacters.Where(c => !skill.QualifiedCharacters.Contains(c)).Select(c => c.Name).ToList();
            if (missing.Count > 0)
            {
                problems.Add($"{definition.Name}: skill {skill.Number} not castable by {string.Join(", ", missing)}");
            }
        }

        Assert.That(problems, Is.Empty);
    }

    /// <summary>Shop shields carry 1 / 2 / 2 MOBA options by tier (no gold at tier 3), and a dropped shield rolls 1 or 2 of them.</summary>
    [Test]
    public void ShieldOptionsGrowWithTierAndDropsRollOne()
    {
        MobaItemTraits.EnsureShopShieldOptions(this._gameConfiguration);
        var table = MobaItemTraits.ShieldOptionTable;
        var legendary = table.First(o => o.ItemType == (6 * 512) + 14);   // Wizard tier 2, cooldown
        var grandSoul = table.First(o => o.ItemType == (6 * 512) + 15);   // Wizard tier 3, resistance
        var guardian = table.First(o => o.ItemType == (6 * 512) + 20);    // Wizard tier 3, cooldown
        Assert.Multiple(() =>
        {
            Assert.That(legendary.Options, Is.EqualTo(new[] { ((byte)3, (byte)15) }));
            Assert.That(grandSoul.Options, Is.EqualTo(new[] { ((byte)2, (byte)20) }));
            Assert.That(guardian.Options, Is.EqualTo(new[] { ((byte)3, (byte)25) }), "one option by role");
        });

        // A rolled drop (level 9, not a shop level) gets 1 or 2 distinct options.
        var definition = this._gameConfiguration.Items.First(d => d.Group == 6 && d.Number == 20);
        var counts = new HashSet<int>();
        for (var level = 0; level < 13; level++)
        {
            var item = MobaShop.CreateRolledItem(definition, level, 2, true, level % 4, true, MobaShopVariant.Standard);
            MobaItemTraits.AssignDropOptions(item, MobaShopTier.T3);
            var options = MobaItemTraits.ShieldOptionTable.First(o => o.ItemType == (6 * 512) + 20 && o.Level == item.Level && o.ExcellentCount == MobaShop.ExcellentCountOf(item)).Options;
            counts.Add(options.Count);
            Assert.That(options.Count, Is.InRange(1, 2));
            Assert.That(options.Select(o => o.Kind).Distinct().Count(), Is.EqualTo(options.Count));
        }
    }

    /// <summary>Every family that can carry an off-hand item sees two per tier (the Summoner one book), resistance and cooldown; Elf and Rage Fighter see none.</summary>
    [Test]
    public void OffhandItemsExistPerTierForShieldClasses()
    {
        foreach (var family in new[] { MobaFamily.Wizard, MobaFamily.Knight, MobaFamily.MagicGladiator, MobaFamily.DarkLord, MobaFamily.Summoner })
        {
            var tiers = MobaShopCatalog.Entries.Where(e => e.Category == MobaShopCategory.Offhand && e.Families!.Contains(family)).Select(e => e.Tier).OrderBy(t => t).ToArray();
            var expected = family == MobaFamily.Summoner
                ? new[] { MobaShopTier.T1, MobaShopTier.T2, MobaShopTier.T3 }
                : new[] { MobaShopTier.T1, MobaShopTier.T1, MobaShopTier.T2, MobaShopTier.T2, MobaShopTier.T3, MobaShopTier.T3 };
            Assert.That(tiers, Is.EqualTo(expected), family.ToString());
        }

        Assert.That(MobaShopCatalog.Entries.Where(e => e.Category == MobaShopCategory.Offhand && (e.Families!.Contains(MobaFamily.Elf) || e.Families.Contains(MobaFamily.RageFighter))), Is.Empty);
    }

    /// <summary>Higher tiers of the same category cost more.</summary>
    [Test]
    public void HigherTiersCostMore()
    {
        var grandMaster = this._gameConfiguration.CharacterClasses.First(c => c.Number == 3);
        var weapons = MobaShop.BuildCategoryItems(this._gameConfiguration, grandMaster, MobaShopCategory.Weapons, out _);
        var prices = weapons.Select(MobaShop.PriceOf).ToList();

        Assert.That(prices, Is.Ordered.Ascending);
        Assert.That(prices.First(), Is.GreaterThan(0));
    }

    /// <summary>
    /// The client looks prices up by the properties it reads from the item packet; the
    /// serialized item must carry exactly the upgrades the shop gave the item.
    /// </summary>
    [Test]
    public void SerializedItemsMatchPriceKey()
    {
        var serializer = new ItemSerializerExtended();
        var buffer = new byte[serializer.NeededSpace];
        foreach (var classNumber in FamilyClassNumbers)
        {
            var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
            for (var category = 0; category < MobaShopCatalog.Pages.Count; category++)
            {
                foreach (var item in MobaShop.BuildPageItems(this._gameConfiguration, characterClass, category, out _))
                {
                    serializer.SerializeItem(buffer, item);
                    var flags = buffer[OptionsByteIndex];
                    var hasOption = (flags & HasOptionFlag) != 0;
                    var optionLevel = hasOption ? buffer[OptionByteIndex] & 0xF : 0;
                    var excellentByte = (flags & HasExcellentFlag) != 0 ? buffer[OptionByteIndex + (hasOption ? 1 : 0)] : 0;
                    var excellentCount = System.Numerics.BitOperations.PopCount((uint)(excellentByte & ExcellentMask));

                    var expectedOption = item.ItemOptions.FirstOrDefault(o => o.ItemOption?.OptionType == ItemOptionTypes.Option)?.Level ?? 0;
                    var expectedExcellent = MobaShop.ExcellentCountOf(item);
                    var expectedLuck = item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck);
                    var name = $"{characterClass.Name} {category} {item.Definition!.Name}";
                    Assert.Multiple(() =>
                    {
                        Assert.That(buffer[2], Is.EqualTo(item.IsTrainablePet() ? 0 : item.Level), name + " level");
                        Assert.That(optionLevel, Is.EqualTo(expectedOption), name + " option");
                        Assert.That((flags & HasLuckFlag) != 0, Is.EqualTo(expectedLuck), name + " luck");
                        Assert.That(excellentCount, Is.EqualTo(expectedExcellent), name + " excellent");
                    });
                }
            }
        }
    }

    /// <summary>
    /// Weapons (2026-11-12): every tier offers different weapons (three; the Rage Fighter two in tiers 2 and 3), each with its own role (variant), and the
    /// options of the roles of one tier differ.
    /// </summary>
    /// <param name="classNumber">The class number.</param>
    [TestCaseSource(nameof(FamilyClassNumbers))]
    public void EveryTierOffersDifferentWeaponsWithDifferentRoles(byte classNumber)
    {
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
        var family = MobaPassives.FamilyOf(characterClass.Number);
        foreach (var tier in new[] { MobaShopTier.T1, MobaShopTier.T2, MobaShopTier.T3 })
        {
            var entries = MobaShopCatalog.Entries
                .Where(e => e.Category == MobaShopCategory.Weapons && e.Tier == tier && e.Quantity == 1 && e.Families is { Length: > 0 } f && f[0] == family)
                .ToList();
            var expected = family == MobaFamily.RageFighter && tier != MobaShopTier.T1 ? 2 : 3;
            Assert.Multiple(() =>
            {
                Assert.That(entries, Has.Count.EqualTo(expected), $"{characterClass.Name} {tier}");
                Assert.That(entries.Select(e => (e.Group, e.Number)).Distinct().Count(), Is.EqualTo(entries.Count), $"{characterClass.Name} {tier}: weapons repeat");
                Assert.That(entries.Select(e => e.Variant).Distinct().Count(), Is.EqualTo(entries.Count), $"{characterClass.Name} {tier}: roles repeat");
                Assert.That(entries.First().Variant, Is.EqualTo(MobaShopVariant.Standard), $"{characterClass.Name} {tier}: the first one is the balanced one");
            });
        }
    }

    /// <summary>
    /// Wings are sold full option and without variants: one entry per wing and tier. The exception to the level is the first cape of the Dark Lord and of the
    /// Rage Fighter, which MU gives as the same item as their second one.
    /// </summary>
    /// <param name="classNumber">The class number.</param>
    [TestCaseSource(nameof(FamilyClassNumbers))]
    public void WingsAreFullOptionWithoutVariants(byte classNumber)
    {
        var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
        var wings = MobaShop.BuildCategoryItems(this._gameConfiguration, characterClass, MobaShopCategory.Wings, out _);
        Assert.That(wings.GroupBy(w => (w.Definition!.Group, w.Definition.Number, w.Level)).All(g => g.Count() == 1), Is.True, $"{characterClass.Name}: repeated wing");
        foreach (var wing in wings)
        {
            var name = $"{characterClass.Name} {wing.Definition!.Name}";
            Assert.Multiple(() =>
            {
                var listed = MobaShopCatalog.EntryOf(wing.Definition.Group, wing.Definition.Number, wing.Level)!;
                Assert.That(wing.Level, Is.EqualTo(listed.Level ?? wing.Definition.MaximumItemLevel), name + " level");
                Assert.That(wing.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck), Is.True, name + " luck");
                Assert.That(wing.ItemOptions.First(o => o.ItemOption?.OptionType == ItemOptionTypes.Option).Level, Is.EqualTo(4), name + " option");
                Assert.That(wing.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Wing), Is.LessThanOrEqualTo(1), name + " wing option");
            });
        }
    }

    /// <summary>The two capes which are one item in MU count as two tiers, each with the price of its tier.</summary>
    /// <param name="group">The item group of the cape.</param>
    /// <param name="number">The item number of the cape.</param>
    [TestCase(13, 30)]
    [TestCase(12, 49)]
    public void SecondCapeCountsAndCostsAsTierTwo(int group, int number)
    {
        var capes = MobaShopCatalog.Entries.Where(e => e.Group == group && e.Number == number).OrderBy(e => e.Tier).ToList();
        var maximum = this._gameConfiguration.Items.First(d => d.Group == group && d.Number == number).MaximumItemLevel;
        var first = MobaShop.PriceOfEntry(this._gameConfiguration, capes[0]);
        var second = MobaShop.PriceOfEntry(this._gameConfiguration, capes[1]);

        Assert.Multiple(() =>
        {
            Assert.That(capes.Select(e => e.Tier), Is.EqualTo(new[] { MobaShopTier.T1, MobaShopTier.T2 }));
            Assert.That(MobaShopCatalog.EntryOf(group, number, MobaShopCatalog.FirstCapeLevel)!.Tier, Is.EqualTo(MobaShopTier.T1));
            Assert.That(MobaShopCatalog.EntryOf(group, number, maximum)!.Tier, Is.EqualTo(MobaShopTier.T2));
            Assert.That(second, Is.EqualTo(first * MobaShop.TierPriceRatio).Within(10));
        });
    }

    /// <summary>Dumps how many of the 120 grid cells each category page uses, per class family.</summary>
    [Test]
    [Explicit("Report only")]
    public void CellsPerPageReport()
    {
        var lines = new List<string>();
        foreach (var classNumber in FamilyClassNumbers)
        {
            var characterClass = this._gameConfiguration.CharacterClasses.First(c => c.Number == classNumber);
            var parts = Enumerable.Range(0, MobaShopCatalog.Pages.Count).Select(page =>
            {
                var items = MobaShop.BuildPageItems(this._gameConfiguration, characterClass, page, out var overflow);
                return $"{MobaShopCatalog.Pages[page].Name}={items.Sum(i => i.Definition!.Width * i.Definition.Height)}(+{overflow} overflow)";
            });
            lines.Add($"{characterClass.Name}: {string.Join("  ", parts)}");
        }

        System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "moba-cells.txt"), lines);
    }
}
