// <copyright file="ShowKundunPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tells the client which monster is the boss Kundun. Layout:
/// <code>
/// C1 06 D5 46  id high  id low
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: name of Kundun", Description = "Shows the boss Kundun with his name instead of the one of his illusion.")]
[Guid("2F9A6B13-7C58-4E0D-9A41-B3D6E8C25A74")]
public class ShowKundunPlugIn : IShowKundunPlugIn
{
    private const int Length = 6;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowKundunPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowKundunPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowKundunAsync(ushort monsterId)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        int Write()
        {
            var span = connection.Output.GetSpan(Length)[..Length];
            span[0] = 0xC1;
            span[1] = Length;
            span[2] = 0xD5;
            span[3] = 0x46;
            span[4] = (byte)(monsterId >> 8);
            span[5] = (byte)(monsterId & 0xFF);
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
