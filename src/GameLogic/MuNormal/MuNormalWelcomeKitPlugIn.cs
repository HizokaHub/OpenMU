// <copyright file="MuNormalWelcomeKitPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// In the "MU normal" game, a new character starts with the welcome kit (see <see cref="MuNormalKit"/>).
/// Without <see cref="MuNormalFeaturePlugIn"/>, it does nothing.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: welcome kit for new characters", Description = "A new character starts with a weapon, the first set of its class, 50 large complex and 50 large mana potions, and zen on the first character of the account.")]
[Guid("5C7E1A93-2D48-4B6F-8E05-9A3B7D4F1C62")]
public class MuNormalWelcomeKitPlugIn : ICharacterCreatedPlugIn
{
    /// <inheritdoc />
    public void CharacterCreated(Player player, Character createdCharacter)
    {
        if (player.IsMobaClone
            || player.GameContext.GetMuNormalRules() is not { GiveWelcomeKit: true } rules
            || player.Account is not { } account)
        {
            return;
        }

        var givesZen = account.Characters.Count <= 1 && MuNormalKit.TryClaimZen(rules.JournalDirectory, account.GetId());
        MuNormalKit.Give(player.PersistenceContext, player.GameContext.Configuration, createdCharacter, rules, givesZen);
    }
}
