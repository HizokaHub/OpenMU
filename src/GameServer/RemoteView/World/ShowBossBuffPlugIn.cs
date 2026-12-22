// <copyright file="ShowBossBuffPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the buffs of the bosses to the client, which draws their icons. Layout:
/// <code>
/// C1 08 D5 44  defense seconds, blessing seconds (2 bytes each, high first)
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: boss buffs", Description = "Shows the icons of the buffs of the bosses.")]
[Guid("8C1E4D27-3B9A-4F61-A0D5-72F4C9B8E316")]
public class ShowBossBuffPlugIn : IShowBossBuffPlugIn
{
    private const int Length = 8;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowBossBuffPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowBossBuffPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBossBuffAsync(int defenseSeconds, int blessingSeconds)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var seconds = Math.Clamp(defenseSeconds, 0, ushort.MaxValue);
        var blessing = Math.Clamp(blessingSeconds, 0, ushort.MaxValue);

        int Write()
        {
            var span = connection.Output.GetSpan(Length)[..Length];
            span[0] = 0xC1;
            span[1] = Length;
            span[2] = 0xD5;
            span[3] = 0x44;
            span[4] = (byte)(seconds >> 8);
            span[5] = (byte)seconds;
            span[6] = (byte)(blessing >> 8);
            span[7] = (byte)blessing;
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
