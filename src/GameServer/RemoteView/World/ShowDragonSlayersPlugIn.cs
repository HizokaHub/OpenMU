// <copyright file="ShowDragonSlayersPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tells the client which players have the title of the dragon slayer. Layout:
/// <code>
/// C1 len D5 3B  count  { id high  id low } ...
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: dragon slayers", Description = "Shows the red aura and the title of the dragon slayers.")]
[Guid("5D2E7A91-B4C3-4E68-9F10-3A7C85D2E614")]
public class ShowDragonSlayersPlugIn : IShowDragonSlayersPlugIn
{
    private const int HeaderLength = 5;
    private const int EntryLength = 2;

    /// <summary>The most players in one packet: the length of the packet is a byte.</summary>
    public const int MaximumPlayers = 100;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowDragonSlayersPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowDragonSlayersPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowDragonSlayersAsync(IReadOnlyList<ushort> playerIds)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var count = Math.Min(playerIds.Count, MaximumPlayers);
        var length = HeaderLength + (count * EntryLength);

        int Write()
        {
            var span = connection.Output.GetSpan(length)[..length];
            span[0] = 0xC1;
            span[1] = (byte)length;
            span[2] = 0xD5;
            span[3] = 0x3B;
            span[4] = (byte)count;
            for (var i = 0; i < count; i++)
            {
                span[HeaderLength + (i * EntryLength)] = (byte)(playerIds[i] >> 8);
                span[HeaderLength + (i * EntryLength) + 1] = (byte)(playerIds[i] & 0xFF);
            }

            return length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
