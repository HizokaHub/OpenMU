// <copyright file="MuNormalPets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// All pets at once: in the "MU normal" game, an Angel, Imp, Demon, Spirit of Guardian, Rudolf, Panda, Unicorn and
/// Skeleton work by being carried in the inventory, one of each kind, besides the pet in the pet slot. A mount only
/// works while it is ridden. All pets together add and take away at most a share of the damage.
/// </summary>
public static class MuNormalPets
{
    private const byte PetGroup = 13;

    // The own numbers of MU normal, the reduced ones of the MOBA, so that every pet counts when all work at once. They are not
    // read from the item definitions, because the MOBA rewrites those in memory, and because the new formulas don't read the
    // base damage of the Demon. The Dinorant is a mount: it only works from the pet slot. The Fenrir keeps its own options.
    private static readonly Dictionary<short, (double Damage, double Received, (AttributeDefinition Attribute, float Value, AggregateType Aggregate)[] Other)> Pets = new()
    {
        [0] = (1.0, 0.95, [(Stats.MaximumHealth, 75f, AggregateType.AddRaw)]), // Guardian Angel
        [1] = (1.05, 1.0, []), // Imp
        [3] = (1.06, 0.95, []), // Dinorant
        [64] = (1.08, 1.0, [(Stats.AttackSpeedAny, 5f, AggregateType.AddRaw)]), // Demon
        [65] = (1.0, 0.92, [(Stats.MaximumHealth, 75f, AggregateType.AddRaw)]), // Spirit of Guardian
        [67] = (1.0, 1.0, []), // Rudolf
        [80] = (1.0, 0.97, [(Stats.BonusExperienceRate, 0.08f, AggregateType.AddRaw)]), // Panda
        [106] = (1.0, 0.97, [(Stats.MoneyAmountRate, 1.08f, AggregateType.Multiplicate)]), // Unicorn
        [123] = (1.04, 1.0, [(Stats.BonusExperienceRate, 0.05f, AggregateType.AddRaw)]), // Skeleton
    };

    private const short Dinorant = 3;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameConfiguration, object> Configured = new();

    /// <summary>
    /// Puts the numbers of MU normal into the pet definitions, once, in memory (the database is not touched): the pet in the pet
    /// slot then gives the same experience, zen, life and attack speed as the same pet carried in the inventory. The Dinorant's speed and
    /// the flags of the pets stay. Call it before the attributes of a player are built.
    /// </summary>
    /// <param name="configuration">The game configuration.</param>
    public static void EnsureConfigured(GameConfiguration configuration)
    {
        lock (Configured)
        {
            if (Configured.TryGetValue(configuration, out _))
            {
                return;
            }

            void Set(short number, AttributeDefinition attribute, float value, AggregateType aggregate)
            {
                if (configuration.Items.FirstOrDefault(d => d.Group == PetGroup && d.Number == number) is { } definition
                    && definition.BasePowerUpAttributes.FirstOrDefault(p => p.TargetAttribute?.Id == attribute.Id) is { } existing)
                {
                    existing.BaseValue = value;
                    existing.AggregateType = aggregate;
                }
            }

            // The persistence collections only accept entries of the persistence model, so a bonus which a pet doesn't have yet
            // is made by re-targeting one of its (now useless) entries.
            void Repurpose(short number, AttributeDefinition donor, AttributeDefinition attribute, float value, AggregateType aggregate)
            {
                if (configuration.Items.FirstOrDefault(d => d.Group == PetGroup && d.Number == number) is { } definition
                    && configuration.Attributes.FirstOrDefault(a => a.Id == attribute.Id) is { } target
                    && definition.BasePowerUpAttributes.FirstOrDefault(p => p.TargetAttribute?.Id == donor.Id) is { } entry)
                {
                    entry.TargetAttribute = target;
                    entry.BaseValue = value;
                    entry.AggregateType = aggregate;
                }
            }

            void Clear(short number, params AttributeDefinition[] attributes)
            {
                if (configuration.Items.FirstOrDefault(d => d.Group == PetGroup && d.Number == number) is not { } definition)
                {
                    return;
                }

                foreach (var toRemove in definition.BasePowerUpAttributes.Where(p => attributes.Any(a => a.Id == p.TargetAttribute?.Id)).ToList())
                {
                    definition.BasePowerUpAttributes.Remove(toRemove);
                }
            }

            Set(0, Stats.DamageReceiveDecrement, 0.95f, AggregateType.Multiplicate);
            Set(0, Stats.MaximumHealth, 75f, AggregateType.AddRaw);
            Set(1, Stats.AttackDamageIncrease, 1.05f, AggregateType.Multiplicate);
            Set(Dinorant, Stats.AttackDamageIncrease, 1.06f, AggregateType.Multiplicate);
            Set(Dinorant, Stats.DamageReceiveDecrement, 0.95f, AggregateType.Multiplicate);
            Repurpose(64, Stats.MinimumPhysBaseDmg, Stats.AttackDamageIncrease, 1.08f, AggregateType.Multiplicate);
            Clear(64, Stats.MaximumPhysBaseDmg, Stats.MinimumWizBaseDmg, Stats.MaximumWizBaseDmg, Stats.MinimumCurseBaseDmg, Stats.MaximumCurseBaseDmg);
            Set(64, Stats.AttackSpeedAny, 5f, AggregateType.AddRaw);
            Set(65, Stats.DamageReceiveDecrement, 0.92f, AggregateType.Multiplicate);
            Set(65, Stats.MaximumHealth, 75f, AggregateType.AddRaw);
            Set(80, Stats.BonusExperienceRate, 0.08f, AggregateType.AddRaw);
            Repurpose(80, Stats.DefenseFinal, Stats.DamageReceiveDecrement, 0.97f, AggregateType.Multiplicate);
            Set(106, Stats.MoneyAmountRate, 1.08f, AggregateType.Multiplicate);
            Repurpose(106, Stats.DefenseFinal, Stats.DamageReceiveDecrement, 0.97f, AggregateType.Multiplicate);
            Repurpose(123, Stats.MinimumPhysBaseDmg, Stats.AttackDamageIncrease, 1.04f, AggregateType.Multiplicate);
            Clear(123, Stats.MaximumPhysBaseDmg, Stats.MinimumWizBaseDmg, Stats.MaximumWizBaseDmg, Stats.MinimumCurseBaseDmg, Stats.MaximumCurseBaseDmg, Stats.AttackSpeedAny);
            Set(123, Stats.BonusExperienceRate, 0.05f, AggregateType.AddRaw);

            Configured.Add(configuration, new object());
        }
    }

    /// <summary>
    /// Determines whether the item is a pet which works from the inventory.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsCarriedPet(Item item)
        => item.Definition is { Group: PetGroup } definition && definition.Number != Dinorant && Pets.ContainsKey(definition.Number);

    /// <summary>
    /// Gets the bonuses of a carried pet which are not damage or damage reduction.
    /// </summary>
    /// <param name="pet">The pet.</param>
    /// <returns>The bonuses.</returns>
    public static IReadOnlyList<(AttributeDefinition Attribute, float Value, AggregateType Aggregate)> GetOtherBonuses(Item pet)
        => IsCarriedPet(pet) ? Pets[pet.Definition!.Number].Other : [];

    /// <summary>
    /// Gets the pets which work from the inventory: one of each kind, not the kind which is in the pet slot.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The pets.</returns>
    public static IReadOnlyList<Item> GetCarriedPets(Player player)
        => player.Inventory is InventoryStorage inventory ? inventory.CarriedPets.Where(pet => pet.Durability > 0).ToList() : [];

    /// <summary>
    /// Searches the pets which work from the given inventory. The inventory keeps the result, because a hit must not
    /// go through all items while another thread moves them.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="inventory">The inventory of the player.</param>
    /// <returns>The pets.</returns>
    public static IReadOnlyList<Item> FindCarriedPets(Player player, IStorage inventory)
    {
        var worn = inventory.GetItem(InventoryConstants.PetSlot);
        return inventory.Items
            .Where(item => IsCarriedPet(item)
                           && item.Durability > 0
                           && item.ItemSlot > InventoryConstants.LastEquippableItemSlotIndex
                           && item.ItemSlot < InventoryConstants.FirstStoreItemSlotIndex
                           && item.Definition!.Number != worn?.Definition?.Number
                           && item.Definition.QualifiedCharacters.Contains(player.SelectedCharacter!.CharacterClass!))
            .GroupBy(item => item.Definition!.Number)
            .Select(group => group.First())
            .ToList();
    }

    public static double GetDamageFactor(MuNormalConfiguration rules, Player player)
    {
        var inSlot = 1.0;
        var all = 1.0;
        if (player.Inventory?.GetItem(InventoryConstants.PetSlot) is { Durability: > 0, Definition: not null } worn)
        {
            // What the pet slot already put into the attributes; the carried pets use the own numbers of MU normal.
            inSlot = GetAttributeFactor(worn, Stats.AttackDamageIncrease);
            all = Pets.TryGetValue(worn.Definition.Number, out var own) ? own.Damage : inSlot;
            if (worn.ItemOptions.Any(link => link.ItemOption?.OptionType == ItemOptionTypes.GoldFenrir))
            {
                all *= 1 + rules.GoldenFenrirDamage;
            }
        }

        foreach (var pet in GetCarriedPets(player))
        {
            all *= Pets[pet.Definition!.Number].Damage;
        }

        return Math.Min(all, 1 + rules.PetDamageCap) / inSlot;
    }

    /// <summary>
    /// Gets the factor for the damage which the player receives, beyond what the pet slot already put into his attributes.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="player">The attacked player.</param>
    /// <returns>The factor.</returns>
    public static double GetReceiveFactor(MuNormalConfiguration rules, Player player)
    {
        var inSlot = 1.0;
        var all = 1.0;
        if (player.Inventory?.GetItem(InventoryConstants.PetSlot) is { Durability: > 0, Definition: not null } worn)
        {
            // The Dark Horse reduces the damage through its own attribute.
            inSlot = GetAttributeFactor(worn, Stats.DamageReceiveDecrement) * (1 + player.Attributes![Stats.DamageReceiveHorseDecrement]);
            all = Pets.TryGetValue(worn.Definition.Number, out var own) ? own.Received : inSlot;
        }

        var mountOrSlot = all;
        foreach (var pet in GetCarriedPets(player))
        {
            all *= Pets[pet.Definition!.Number].Received;
        }

        // The carried pets don't go past the maximum; a mount which alone takes away more keeps it.
        all = Math.Max(all, Math.Min(mountOrSlot, 1 - rules.PetReductionCap));
        return inSlot <= 0 ? 1 : all / inSlot;
    }

    // What the pet multiplies into the attribute, by its base values and its options.
    private static double GetAttributeFactor(Item pet, AttributeDefinition attribute)
    {
        var factor = 1.0;
        foreach (var powerUp in pet.Definition!.BasePowerUpAttributes)
        {
            if (powerUp.TargetAttribute == attribute && powerUp.AggregateType == AggregateType.Multiplicate)
            {
                factor *= powerUp.BaseValue;
            }
        }

        foreach (var link in pet.ItemOptions)
        {
            if (link.ItemOption?.PowerUpDefinition is { } option
                && option.TargetAttribute == attribute
                && option.Boost?.ConstantValue is { AggregateType: AggregateType.Multiplicate } value)
            {
                factor *= value.Value;
            }
        }

        return factor;
    }
}
