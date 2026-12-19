// <copyright file="InventoryRequestPacketHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Character;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Packet handler for the request of the whole inventory (0xF3, 0x10 identifier). The client asks for it when what it shows does not
/// match what the server answered; without an answer the difference stayed until the next login.
/// </summary>
[PlugIn]
[Display(Name = "Inventory request", Description = "Sends the inventory again when the client asks for it.")]
[Guid("1D7A6C52-3B9E-4F0A-9C21-6E5B8A4D2F17")]
[BelongsToGroup(CharacterGroupHandlerPlugIn.GroupKey)]
internal class InventoryRequestPacketHandlerPlugIn : ISubPacketHandlerPlugIn
{
    /// <inheritdoc/>
    public bool IsEncryptionExpected => false;

    /// <inheritdoc/>
    public byte Key => 0x10;

    /// <inheritdoc />
    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        if (player.SelectedCharacter is null || player.Inventory is null)
        {
            return;
        }

        await player.InvokeViewPlugInAsync<IUpdateInventoryListPlugIn>(p => p.UpdateInventoryListAsync()).ConfigureAwait(false);
        await MobaPets.RefreshAppearanceAsync(player).ConfigureAwait(false);
    }
}
