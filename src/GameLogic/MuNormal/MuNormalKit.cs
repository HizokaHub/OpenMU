// <copyright file="MuNormalKit.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.IO;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Persistence;

/// <summary>
/// The welcome kit of the "MU normal" game: a new character starts with a weapon, the first set of its class (with luck and the
/// +4 option), 50 large complex potions, 50 large mana potions and, on the first character of an account, zen. The pieces of the kit
/// have no stat requirements, and they can't be sold, dropped or traded.
/// </summary>
public static class MuNormalKit
{
    /// <summary>
    /// The mark of the pieces of the kit. Items which aren't pets don't use the pet experience of the item, so it carries the mark.
    /// </summary>
    public const int Mark = 1_000_001;

    private const byte PetGroup = 13;

    private const byte PotionGroup = 14;

    private static readonly byte[] ArmorGroups = [7, 8, 9, 10, 11];

    private static readonly byte[] ArmorSlots = [InventoryConstants.HelmSlot, InventoryConstants.ArmorSlot, InventoryConstants.PantsSlot, InventoryConstants.GlovesSlot, InventoryConstants.BootsSlot];

    // The set of each base class (Dark Wizard 0, Dark Knight 4, Fairy Elf 8, Magic Gladiator 12, Dark Lord 16, Summoner 20, Rage Fighter 24).
    // The Magic Gladiator has no helm and the Rage Fighter no gloves among the sets of the first step: those pieces are left out.
    private static readonly Dictionary<byte, string> SetOfClass = new()
    {
        [0] = "Pad",
        [4] = "Leather",
        [8] = "Vine",
        [12] = "Leather",
        [16] = "Leather",
        [20] = "Mistery",
        [24] = "Leather",
    };

    // The weapons which the classes don't get from the base data: (group, number, left hand slot, right hand slot, count).
    private static readonly Dictionary<byte, (byte Group, short Number, int Count)> WeaponOfClass = new()
    {
        [0] = (5, 0, 1), // Dark Wizard: Skull Staff
        [20] = (5, 14, 1), // Summoner: Mistery Stick
        [24] = (0, 32, 2), // Rage Fighter: two Sacred Gloves
    };

    /// <summary>
    /// The number of times the Ring of Warrior rolls again to get a piece of the class of the player.
    /// </summary>
    public const int RingAttempts = 200;

    private const string ZenRecordFile = "kit-zen.txt";

    private static readonly object ZenRecordLock = new();

    private const short RingNumber = 20;

    /// <summary>
    /// Determines whether the opened item is a Ring of Warrior whose piece has to fit the class of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="ring">The opened item.</param>
    /// <returns><c>true</c>, if the piece has to fit the class.</returns>
    public static bool RingGivesPiecesOfTheClass(Player player, Item ring)
        => !player.IsMobaClone
           && ring.Level > 0
           && ring.Definition is { Group: PetGroup, Number: RingNumber }
           && player.GameContext.GetMuNormalRules() is { RingGivesPiecesOfTheClass: true };

    /// <summary>
    /// Determines whether the item is a piece of the kit.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if it is.</returns>
    public static bool IsBound(Item item) => IsKitPiece(item) || MuNormalTimedItems.IsTimed(item);

    /// <summary>
    /// Determines whether the item is a piece of the welcome kit.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns><c>true</c>, if so.</returns>
    public static bool IsKitPiece(Item item)
        => item.PetExperience == Mark && item.Definition is { PetExperienceFormula: null };

    /// <summary>
    /// Gives the kit to a new character.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="character">The new character.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="isFirstCharacterOfAccount">Is it the first character of its account?</param>
    public static void Give(IContext context, GameConfiguration configuration, Character character, MuNormalConfiguration rules, bool isFirstCharacterOfAccount)
    {
        if (character.CharacterClass is not { } characterClass || character.Inventory is not { } inventory)
        {
            return;
        }

        var classNumber = characterClass.Number;
        var occupied = inventory.Items.Select(i => i.ItemSlot).ToHashSet();

        if (SetOfClass.TryGetValue(classNumber, out var setName))
        {
            for (var i = 0; i < ArmorGroups.Length; i++)
            {
                var definition = configuration.Items.FirstOrDefault(d => d.Group == ArmorGroups[i]
                                                                          && (d.Name.ToString() ?? string.Empty).StartsWith(setName + " ", StringComparison.Ordinal)
                                                                          && d.QualifiedCharacters.Contains(characterClass));
                if (definition is not null && occupied.Add(ArmorSlots[i]))
                {
                    inventory.Items.Add(CreatePiece(context, definition, ArmorSlots[i]));
                }
            }
        }

        if (WeaponOfClass.TryGetValue(classNumber, out var weapon)
            && configuration.Items.FirstOrDefault(d => d.Group == weapon.Group && d.Number == weapon.Number) is { } weaponDefinition)
        {
            for (var i = 0; i < weapon.Count; i++)
            {
                var slot = (byte)i;
                if (occupied.Add(slot))
                {
                    inventory.Items.Add(CreatePiece(context, weaponDefinition, slot));
                }
            }
        }

        var firstSlot = InventoryConstants.EquippableSlotsCount;
        foreach (var (number, slotOffset) in new[] { (MuNormalPotions.LargeComplex, 0), (MuNormalPotions.LargeMana, 1) })
        {
            if (configuration.Items.FirstOrDefault(d => d.Group == PotionGroup && d.Number == number) is { } potion
                && occupied.Add((byte)(firstSlot + slotOffset)))
            {
                var item = context.CreateNew<Item>();
                item.Definition = potion;
                item.Durability = rules.WelcomeKitPotions;
                item.ItemSlot = (byte)(firstSlot + slotOffset);
                inventory.Items.Add(item);
            }
        }

        if (isFirstCharacterOfAccount)
        {
            inventory.Money += rules.WelcomeKitZen;
        }

        // The quick keys Q and W use the two potions of the kit.
        if (character.KeyConfiguration is { Length: > 22 } keys)
        {
            keys[21] = (byte)MuNormalPotions.LargeComplex;
            keys[22] = (byte)MuNormalPotions.LargeMana;
        }
    }

    /// <summary>
    /// Notes that the account got the zen of the kit. Deleting every character and creating a new one must not give it again.
    /// </summary>
    /// <param name="directory">The directory of the records of the game; without one there is no memory of it.</param>
    /// <param name="accountId">The account.</param>
    /// <returns><c>true</c>, if the account did not have it yet.</returns>
    public static bool TryClaimZen(string? directory, Guid accountId)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return true;
        }

        var line = accountId.ToString("N");
        try
        {
            lock (ZenRecordLock)
            {
                var path = Path.Combine(directory, ZenRecordFile);
                if (File.Exists(path) && File.ReadLines(path).Contains(line))
                {
                    return false;
                }

                Directory.CreateDirectory(directory);
                File.AppendAllText(path, line + Environment.NewLine);
                return true;
            }
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static Item CreatePiece(IContext context, ItemDefinition definition, byte slot)
    {
        var item = context.CreateNew<Item>();
        item.Definition = definition;
        item.Durability = definition.Durability;
        item.ItemSlot = slot;
        item.PetExperience = Mark;
        foreach (var type in new[] { ItemOptionTypes.Luck, ItemOptionTypes.Option })
        {
            var option = definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions).FirstOrDefault(o => o.OptionType == type);
            if (option is null)
            {
                continue;
            }

            var link = context.CreateNew<ItemOptionLink>();
            link.ItemOption = option;
            link.Level = type == ItemOptionTypes.Option ? 1 : 0;
            item.ItemOptions.Add(link);
        }

        return item;
    }
}
