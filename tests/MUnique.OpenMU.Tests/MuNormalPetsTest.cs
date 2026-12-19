// <copyright file="MuNormalPetsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the pets of the "MU normal" game, which all work at once.
/// </summary>
[TestFixture]
public class MuNormalPetsTest
{
    private const byte Imp = 1;
    private const byte Demon = 64;
    private const byte Spirit = 65;
    private const byte Angel = 0;

    /// <summary>
    /// All pets together add at most the configured share of damage, counting what the pet slot already gives.
    /// </summary>
    [Test]
    public async ValueTask PetsAddDamageUpToTheMaximumAsync()
    {
        var rules = new MuNormalConfiguration();
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await AddAsync(player, Imp, InventoryConstants.PetSlot, (Stats.AttackDamageIncrease, 1.3f)).ConfigureAwait(false);
        rules.PetDamageCap = 0.1;
        var inAttributes = player.Attributes![Stats.AttackDamageIncrease];
        Assert.That(inAttributes, Is.EqualTo(1.3f).Within(0.001f));

        await AddAsync(player, Demon, 20).ConfigureAwait(false);

        // The Imp (5 %) and the Demon (8 %) would give 13 %; the maximum is 10 %, whatever the pet slot puts into the attributes.
        Assert.That(inAttributes * MuNormalPets.GetDamageFactor(rules, player), Is.EqualTo(1.1).Within(0.001));
    }

    /// <summary>
    /// A carried pet counts without being equipped, one of each kind.
    /// </summary>
    [Test]
    public async ValueTask CarriedPetsCountOnceAsync()
    {
        var rules = new MuNormalConfiguration();
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await AddAsync(player, Angel, 20).ConfigureAwait(false);
        await AddAsync(player, Angel, 24).ConfigureAwait(false);

        Assert.That(MuNormalPets.GetCarriedPets(player), Has.Count.EqualTo(1));
        Assert.That(MuNormalPets.GetReceiveFactor(rules, player), Is.EqualTo(0.95).Within(0.001));

        await AddAsync(player, Spirit, 28).ConfigureAwait(false);

        Assert.That(MuNormalPets.GetReceiveFactor(rules, player), Is.EqualTo(0.95 * 0.92).Within(0.001));
    }

    /// <summary>
    /// The pet in the pet slot gets the numbers of MU normal, in memory, and only once.
    /// </summary>
    [Test]
    public void ConfiguredPetsGiveTheReducedNumbers()
    {
        var configuration = new Mock<GameConfiguration>();
        configuration.SetupAllProperties();
        var items = new List<ItemDefinition>();
        configuration.Setup(c => c.Items).Returns(items);
        configuration.Setup(c => c.Attributes).Returns(new List<AttributeDefinition>());
        var panda = NewPet(80);
        panda.BasePowerUpAttributes.Add(new ItemBasePowerUpDefinition { TargetAttribute = Stats.BonusExperienceRate, BaseValue = 0.5f, AggregateType = AggregateType.AddRaw });
        var angel = NewPet(0);
        angel.BasePowerUpAttributes.Add(new ItemBasePowerUpDefinition { TargetAttribute = Stats.DamageReceiveDecrement, BaseValue = 0.8f, AggregateType = AggregateType.Multiplicate });
        items.Add(panda);
        items.Add(angel);

        MuNormalPets.EnsureConfigured(configuration.Object);
        panda.BasePowerUpAttributes.First().BaseValue = 0.9f;
        MuNormalPets.EnsureConfigured(configuration.Object);

        Assert.That(angel.BasePowerUpAttributes.First().BaseValue, Is.EqualTo(0.95f));
        Assert.That(panda.BasePowerUpAttributes.First().BaseValue, Is.EqualTo(0.9f), "It must not run twice for the same configuration.");
    }

    private static ItemDefinition NewPet(short number)
    {
        var definition = new Mock<ItemDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.BasePowerUpAttributes).Returns(new List<ItemBasePowerUpDefinition>());
        definition.Object.Group = 13;
        definition.Object.Number = number;
        return definition.Object;
    }

    private static async ValueTask AddAsync(Player player, byte number, byte slot, params (AttributeDefinition Attribute, float Value)[] bonuses)
    {
        var slotType = new Mock<ItemSlotType>();
        slotType.Setup(s => s.ItemSlots).Returns(new List<int> { InventoryConstants.PetSlot });
        var definition = new Mock<ItemDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.ItemSlot).Returns(slotType.Object);
        definition.Setup(d => d.QualifiedCharacters).Returns(new List<CharacterClass> { player.SelectedCharacter!.CharacterClass! });
        definition.Setup(d => d.PossibleItemOptions).Returns(new List<ItemOptionDefinition>());
        definition.Setup(d => d.Requirements).Returns(new List<AttributeRequirement>());
        definition.Setup(d => d.PossibleItemSetGroups).Returns(new List<ItemSetGroup>());
        definition.Setup(d => d.BasePowerUpAttributes).Returns(bonuses
            .Select(b => new ItemBasePowerUpDefinition { TargetAttribute = b.Attribute, BaseValue = b.Value, AggregateType = AggregateType.Multiplicate })
            .ToList());
        definition.Object.Group = 13;
        definition.Object.Number = number;
        definition.Object.Width = 1;
        definition.Object.Height = 1;
        definition.Object.Durability = 255;

        var item = new Mock<Item>();
        item.SetupAllProperties();
        item.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        item.Setup(i => i.ItemSetGroups).Returns(new List<ItemOfItemSet>());
        item.Object.Definition = definition.Object;
        item.Object.Durability = 255;
        Assert.That(await player.Inventory!.AddItemAsync(slot, item.Object).ConfigureAwait(false), Is.True);
    }
}
