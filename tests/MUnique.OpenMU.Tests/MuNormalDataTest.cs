// <copyright file="MuNormalDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// Tests for the data updates of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalDataTest
{
    /// <summary>
    /// Verifies that the rules are not part of a new database, but can be applied as an update.
    /// </summary>
    [Test]
    public async Task BaseRulesUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);

        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var installed = await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false);
        Assert.That(installed.Any(u => u.Version == (int)UpdateVersion.MuNormalRules), Is.False);
        Assert.That(configuration.ExperienceRate, Is.EqualTo(1));

        var darkHorse = configuration.Items.First(i => i.Group == 13 && i.Number == 4);
        Assert.That(darkHorse.Requirements, Is.Not.Empty);

        await new MuNormalRulesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(darkHorse.Requirements, Is.Empty);
        Assert.That(configuration.ExperienceRate, Is.EqualTo(1000));
        Assert.That(configuration.ExperienceFormula, Does.StartWith("2 * ("));
        var table = new org.mariuszgromada.math.mxparser.Argument("level", 400);
        var formula = new org.mariuszgromada.math.mxparser.Expression(configuration.ExperienceFormula, table);
        Assert.That(formula.calculate(), Is.EqualTo(2 * ((10.0 * 408 * 399 * 399) + (1000.0 * 153 * 144 * 144))));
        Assert.That(configuration.MasterExperienceRate, Is.EqualTo(100));

        var reset = Read<ResetFeaturePlugIn, ResetConfiguration>(configuration);
        Assert.That(reset.ResetStats, Is.False);
        Assert.That(reset.PointsPerReset, Is.Zero);
        Assert.That(reset.LogOut, Is.False);
        Assert.That(ResetProgressionCalculator.Calculate(50, 0, reset).RequiredZen, Is.EqualTo(2_000_000));
        Assert.That(ResetProgressionCalculator.Calculate(50, 0, reset).PointsForReset, Is.Zero);
        Assert.That(Read<MuNormalFeaturePlugIn, MuNormalConfiguration>(configuration).MinimumResetsForMaster, Is.EqualTo(130));
    }

    /// <summary>
    /// Verifies the update of drops, jewels, combinations and the Kantata set.
    /// </summary>
    [Test]
    public async Task DropsUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalRulesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new MuNormalDropsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var lorencia = configuration.Maps.First(m => m.Number == 0 && m.Discriminator == 0);
        Assert.That(lorencia.DropItemGroups.Where(g => g.ItemType == SpecialItemType.Jewel).Select(g => g.Chance).Sum(), Is.EqualTo(0.0014).Within(0.000001));
        var swamp = configuration.Maps.First(m => m.Number == 56);
        Assert.That(swamp.DropItemGroups.Any(g => g.Description == "Gemstone"), Is.True);
        var landOfTrials = configuration.Maps.First(m => m.Number == 31);
        Assert.That(landOfTrials.DropItemGroups.Count(g => g.PossibleItems.Any(i => i.Group == 14 && i.Number == 31)), Is.EqualTo(1));
        Assert.That(configuration.ExcellentItemDropLevelDelta, Is.Zero);

        var upgrades = configuration.Monsters
            .SelectMany(m => m.ItemCraftings)
            .SelectMany(c => c.SimpleCraftingSettings?.RequiredItems ?? Enumerable.Empty<ItemCraftingRequiredItem>())
            .Count(r => r.FailResult == MixResult.ExcellentOrAncientKeptAtLevelSix);
        Assert.That(upgrades, Is.EqualTo(6));

        var kantata = configuration.ItemSetGroups.First(s => s.Name == "Kantata");
        var excellentChance = kantata.Options!.PossibleOptions.Single(o => o.PowerUpDefinition!.TargetAttribute == Stats.ExcellentDamageChance);
        Assert.That(excellentChance.PowerUpDefinition!.Boost!.ConstantValue.Value, Is.EqualTo(0.10f));
    }

    /// <summary>
    /// Verifies the update of the potions: two potions, stacks of 255, own drop groups and stores.
    /// </summary>
    [Test]
    public async Task PotionsUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalRulesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new MuNormalPotionsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var complex = configuration.Items.First(i => i.Group == 14 && i.Number == 40);
        Assert.That(complex.Durability, Is.EqualTo(255));
        Assert.That(configuration.Items.Where(i => i.Group == 14 && i.Number <= 6).Any(i => i.DropsFromMonsters), Is.False);

        var lorencia = configuration.Maps.First(m => m.Number == 0 && m.Discriminator == 0);
        Assert.That(lorencia.DropItemGroups.Any(g => g.PossibleItems.Contains(complex) && g.Chance == 0.02), Is.True);

        var sold = configuration.Monsters
            .SelectMany(m => m.MerchantStore?.Items ?? Enumerable.Empty<Item>())
            .Where(i => i.Definition is { Group: 14 } d && d.Number is <= 6 or >= 35 and <= 40)
            .ToList();
        Assert.That(sold, Is.Not.Empty);
        Assert.That(sold.All(i => i.Definition!.Number is 6 or 40), Is.True);
        Assert.That(MuNormalPotions.GetPrice(new MuNormalConfiguration(), sold.First(i => i.Durability == 100)), Is.EqualTo(500_000));
    }

    /// <summary>
    /// Verifies that the pet in the pet slot gets the same bonuses as the one carried in the inventory.
    /// </summary>
    [Test]
    public async Task PetsUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalPetsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        float Value(int number, MUnique.OpenMU.AttributeSystem.AttributeDefinition attribute)
            => configuration.Items.First(i => i.Group == 13 && i.Number == number).BasePowerUpAttributes.Single(p => p.TargetAttribute!.Id == attribute.Id).BaseValue;

        Assert.That(Value(80, Stats.BonusExperienceRate), Is.EqualTo(0.08f));
        Assert.That(Value(106, Stats.MoneyAmountRate), Is.EqualTo(1.08f));
        Assert.That(Value(64, Stats.AttackDamageIncrease), Is.EqualTo(1.08f));
        Assert.That(Value(3, Stats.AttackDamageIncrease), Is.EqualTo(1.06f));
        Assert.That(Value(0, Stats.MaximumHealth), Is.EqualTo(75f));
        var skeleton = configuration.Items.First(i => i.Group == 13 && i.Number == 123).BasePowerUpAttributes;
        Assert.That(skeleton.Any(p => p.TargetAttribute!.Id == Stats.MaximumPhysBaseDmg.Id), Is.False);
        Assert.That(skeleton.Any(p => p.TargetAttribute!.Id == Stats.IsPetSkeletonEquipped.Id), Is.True);
    }

    /// <summary>
    /// Verifies that the merchants sell only the first step of the equipment, and the skills of all classes.
    /// </summary>
    [Test]
    public async Task ShopsUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        static int Overlaps(MonsterDefinition npc)
        {
            var cells = npc.MerchantStore!.Items.SelectMany(i => Enumerable.Range(0, i.Definition!.Height).SelectMany(y => Enumerable.Range(0, i.Definition.Width).Select(x => i.ItemSlot + x + (y * 8)))).ToList();
            return cells.Count - cells.Distinct().Count();
        }

        var before = configuration.Monsters.Where(m => m.MerchantStore is { }).ToDictionary(m => m.Number, Overlaps);

        await new MuNormalShopsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var sold = configuration.Monsters.Where(m => m.MerchantStore is { }).SelectMany(m => m.MerchantStore!.Items).Select(i => i.Definition!).Distinct().ToList();
        Assert.That(sold.Any(d => d.Group is >= 7 and <= 11 && (d.Name.ToString() ?? string.Empty).StartsWith("Dragon ", StringComparison.Ordinal)), Is.False);
        Assert.That(sold.Any(d => d.Group is >= 7 and <= 11 && (d.Name.ToString() ?? string.Empty).StartsWith("Guardian ", StringComparison.Ordinal)), Is.False);
        Assert.That(sold.Any(d => d.Group is >= 7 and <= 11 && (d.Name.ToString() ?? string.Empty).StartsWith("Plate ", StringComparison.Ordinal)), Is.True);
        Assert.That(sold.Where(d => d.Group is >= 0 and <= 6).All(d => d.DropLevel <= 52), Is.True);

        // Skills of every class, but not the seven of level 220.
        bool Sold(byte group, short number) => sold.Any(d => d.Group == group && d.Number == number);
        Assert.That(Sold(15, 0), Is.True, "Poison");
        Assert.That(Sold(12, 21), Is.True, "Fire Burst of the Dark Lord");
        Assert.That(Sold(15, 30), Is.True, "Chain Drive of the Rage Fighter");
        Assert.That(Sold(15, 27), Is.True, "Innovation of the Summoner");
        Assert.That(Sold(12, 19), Is.True, "Death Stab of the Knight");
        Assert.That(Sold(12, 44), Is.False);
        Assert.That(Sold(15, 28), Is.False);

        // The update does not make any store overlap more than it did.
        foreach (var npc in configuration.Monsters.Where(m => m.MerchantStore is { }))
        {
            Assert.That(Overlaps(npc), Is.LessThanOrEqualTo(before[npc.Number]), "Store of " + npc.Number);
        }
    }

    /// <summary>
    /// Verifies the welcome kit of every base class.
    /// </summary>
    [Test]
    public async Task WelcomeKitAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var rules = new MuNormalConfiguration();

        foreach (var number in new byte[] { 0, 4, 8, 12, 16, 20, 24 })
        {
            var character = context.CreateNew<Character>();
            character.CharacterClass = configuration.CharacterClasses.First(c => c.Number == number);
            character.Inventory = context.CreateNew<ItemStorage>();
            character.KeyConfiguration = new byte[30];

            MuNormalKit.Give(context, configuration, character, rules, true);

            var items = character.Inventory.Items.ToList();
            var worn = items.Where(i => i.ItemSlot < 12).ToList();
            Assert.That(worn.Count(i => i.ItemSlot >= 2 && i.ItemSlot <= 6), Is.GreaterThanOrEqualTo(4), "Set of class " + number);
            Assert.That(worn.All(MuNormalKit.IsKitPiece), Is.True);
            Assert.That(worn.All(i => i.Definition!.QualifiedCharacters.Contains(character.CharacterClass)), Is.True, "Class " + number);
            Assert.That(worn.All(i => i.ItemOptions.Any(o => o.ItemOption!.OptionType == ItemOptionTypes.Luck)), Is.True);
            Assert.That(items.Count(i => i.ItemSlot >= 12), Is.EqualTo(2));
            Assert.That(items.Where(i => i.ItemSlot >= 12).All(i => i.Durability == 50 && !MuNormalKit.IsKitPiece(i)), Is.True);
            Assert.That(character.Inventory.Money, Is.EqualTo(100_000));
            Assert.That(character.KeyConfiguration[21], Is.EqualTo(40));
            Assert.That(character.KeyConfiguration[22], Is.EqualTo(6));
        }

        // Dark Wizard, Summoner and Rage Fighter get a weapon; the second character of an account gets no zen.
        var wizard = context.CreateNew<Character>();
        wizard.CharacterClass = configuration.CharacterClasses.First(c => c.Number == 0);
        wizard.Inventory = context.CreateNew<ItemStorage>();
        wizard.KeyConfiguration = new byte[30];
        MuNormalKit.Give(context, configuration, wizard, rules, false);
        Assert.That(wizard.Inventory.Items.Any(i => i.ItemSlot == 0 && i.Definition!.Group == 5), Is.True);
        Assert.That(wizard.Inventory.Money, Is.EqualTo(0));
    }

    /// <summary>
    /// Verifies that every base class has pieces to get from the rings of warrior.
    /// </summary>
    [Test]
    public async Task RingsOfWarriorHavePiecesForEveryClassAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var ring = configuration.Items.First(i => i.Group == 13 && i.Number == 20);

        foreach (var number in new byte[] { 0, 4, 8, 12, 16, 20, 24 })
        {
            var characterClass = configuration.CharacterClasses.First(c => c.Number == number);
            foreach (var group in ring.DropItems.Where(g => g.ItemType == SpecialItemType.RandomItem))
            {
                var pieces = group.PossibleItems.Count(i => i.QualifiedCharacters.Contains(characterClass));
                Assert.That(pieces, Is.GreaterThan(0), "Class " + number + ", " + group.Description);
            }
        }
    }

    /// <summary>
    /// Verifies the update of the social rules.
    /// </summary>
    [Test]
    public async Task SocialUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalSocialUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var wandering = configuration.Maps
            .SelectMany(m => m.MonsterSpawns)
            .Where(s => s.MonsterDefinition?.Number is 229 or 568)
            .ToList();
        Assert.That(wandering.Select(s => s.MonsterDefinition!.Number).Distinct().Count(), Is.EqualTo(2));
        Assert.That(wandering, Has.Count.EqualTo(2));
        Assert.That(wandering.All(s => s.SpawnTrigger == SpawnTrigger.Automatic), Is.True);
        Assert.That(configuration.GlobalBaseAttributeValues.Single(v => v.Definition!.Id == Stats.MaximumAllianceSize.Id).Value, Is.EqualTo(3));
        Assert.That(configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(PlayerLosesExperienceAfterDeathPlugIn).GUID).IsActive, Is.False);
    }

    /// <summary>
    /// Verifies that the hunting zones are placed on walkable fields.
    /// </summary>
    [Test]
    public async Task ZonesUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var dungeon = configuration.Maps.First(m => m.Number == 1);
        var dungeonMonsters = dungeon.MonsterSpawns.Sum(s => (int)s.Quantity);

        await new MuNormalZonesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(dungeon.MonsterSpawns.Sum(s => (int)s.Quantity) - dungeonMonsters, Is.EqualTo(66));

        var problems = new List<string>();
        foreach (var zone in MuNormalZonesUpdatePlugIn.Zones)
        {
            var map = configuration.Maps.First(m => m.Number == zone.Map && m.Discriminator == 0);
            var terrain = new GameMapTerrain(map);
            var walkable = 0;
            for (var x = zone.X - 3; x <= zone.X + 3; x++)
            {
                for (var y = zone.Y - 3; y <= zone.Y + 3; y++)
                {
                    walkable += terrain.WalkMap[x, y] && !terrain.SafezoneMap[x, y] ? 1 : 0;
                }
            }

            if (walkable < zone.Quantity)
            {
                problems.Add($"{map.Name} {zone.X},{zone.Y} {zone.Monster}: {walkable} free fields for {zone.Quantity} monsters");
            }
        }

        Assert.That(problems, Is.Empty);
    }

    /// <summary>
    /// Verifies the update of the event calendar and the travel levels.
    /// </summary>
    [Test]
    public async Task EventsUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        await new MuNormalEventsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var warps = configuration.WarpList.ToDictionary(w => w.Name.ValueInNeutralLanguage, w => w.LevelRequirement);
        Assert.That(warps["PeaceSwamp"], Is.EqualTo(340));
        Assert.That(warps["Vulcanus"], Is.EqualTo(400));

        var devilSquare = configuration.PlugInConfigurations
            .Single(c => c.TypeId == typeof(DevilSquareStartPlugIn).GUID);
        var timetable = System.Text.Json.Nodes.JsonNode.Parse(devilSquare.CustomConfiguration!)!["Timetable"]!.AsArray()
            .Select(node => node!.GetValue<string>())
            .ToList();
        Assert.That(timetable, Has.Count.EqualTo(12));
        Assert.That(timetable[0], Is.EqualTo("01:05:00"));
        Assert.That(timetable[^1], Is.EqualTo("23:05:00"));
    }

    /// <summary>
    /// Verifies that all updates of the MU normal game can be applied one after another, like in the admin panel.
    /// </summary>
    [Test]
    public async Task AllUpdatesInOrderAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        UpdatePlugInBase[] updates =
        [
            new MuNormalRulesUpdatePlugIn(),
            new MuNormalDropsUpdatePlugIn(),
            new MuNormalSocialUpdatePlugIn(),
            new MuNormalZonesUpdatePlugIn(),
            new MuNormalEventsUpdatePlugIn(),
        ];

        foreach (var update in updates)
        {
            await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        }

        Assert.That(await context.SaveChangesAsync().ConfigureAwait(false), Is.True);
        Assert.That(configuration.PlugInConfigurations.GroupBy(c => c.TypeId).All(g => g.Count() == 1), Is.True);
    }

    /// <summary>
    /// Verifies the chances of the levels of dropped items.
    /// </summary>
    [TestCase(0.0, 0)]
    [TestCase(0.39, 0)]
    [TestCase(0.40, 1)]
    [TestCase(0.66, 2)]
    [TestCase(0.84, 3)]
    [TestCase(0.999, 4)]
    public void DroppedItemLevel(double random, int expectedLevel)
    {
        Assert.That(new MuNormalConfiguration().GetDroppedItemLevel(random), Is.EqualTo((byte)expectedLevel));
    }

    private static TConfiguration Read<TPlugIn, TConfiguration>(GameConfiguration configuration)
        where TConfiguration : class
    {
        var plugIn = configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(TPlugIn).GUID);
        Assert.That(plugIn.IsActive, Is.True);
        return plugIn.GetConfiguration<TConfiguration>(null)!;
    }
}
