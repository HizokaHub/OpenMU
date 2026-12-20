// <copyright file="ShowBossFlightPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tells the client that a boss flies or stands on the ground. Layout:
/// <code>
/// C1 07 D5 3A  flying (0 or 1)  id high  id low
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: flight of a boss", Description = "Shows that the Red Dragon takes off and lands.")]
[Guid("8C41D6E2-3B95-4F07-A1D8-62E9B0C57F13")]
public class ShowBossFlightPlugIn : IShowBossFlightPlugIn
{
    private const int Length = 7;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowBossFlightPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowBossFlightPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBossFlightAsync(ushort monsterId, bool isFlying)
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
            span[3] = 0x3A;
            span[4] = (byte)(isFlying ? 1 : 0);
            span[5] = (byte)(monsterId >> 8);
            span[6] = (byte)(monsterId & 0xFF);
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
