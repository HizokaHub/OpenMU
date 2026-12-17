// <copyright file="MuNormalDarkRavenPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// In the "MU normal" game, a new Dark Lord starts with a Dark Raven, which does a part of his damage.
/// Without <see cref="MuNormalFeaturePlugIn"/>, it does nothing.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: Dark Raven for new Dark Lords", Description = "A new Dark Lord starts with a Dark Raven of level 0.")]
[Guid("0B6E9A47-1C52-4D8F-A3B9-7F14D6C28E35")]
public class MuNormalDarkRavenPlugIn : ICharacterCreatedPlugIn
{
    private const byte DarkLordClassNumber = 16;
    private const byte PetGroup = 13;
    private const short DarkRavenNumber = 5;
    private const byte PetDurability = 255;

    /// <inheritdoc />
    public void CharacterCreated(Player player, Character createdCharacter)
    {
        if (createdCharacter.CharacterClass?.Number != DarkLordClassNumber
            || player.GameContext.GetMuNormalRules() is not { GiveDarkRavenToNewDarkLords: true }
            || createdCharacter.Inventory is not { } inventory
            || inventory.Items.Any(item => item.ItemSlot == InventoryConstants.RightHandSlot)
            || player.GameContext.Configuration.Items.FirstOrDefault(d => d.Group == PetGroup && d.Number == DarkRavenNumber) is not { } definition)
        {
            return;
        }

        var raven = player.PersistenceContext.CreateNew<Item>();
        raven.Definition = definition;
        raven.Durability = PetDurability;
        raven.ItemSlot = InventoryConstants.RightHandSlot;
        inventory.Items.Add(raven);
    }
}
