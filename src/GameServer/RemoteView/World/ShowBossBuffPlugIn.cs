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
/// Sends the buff of a boss to the client, which draws its icon. Layout:
/// <code>
/// C1 06 D5 44  seconds (2 bytes, high first)
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: boss buffs", Description = "Shows the icon of the defense buff of the Hydra.")]
[Guid("8C1E4D27-3B9A-4F61-A0D5-72F4C9B8E316")]
public class ShowBossBuffPlugIn : IShowBossBuffPlugIn
{
    private const int Length = 6;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowBossBuffPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowBossBuffPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBossBuffAsync(int defenseSeconds)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var seconds = Math.Clamp(defenseSeconds, 0, ushort.MaxValue);

        int Write()
        {
            var span = connection.Output.GetSpan(Length)[..Length];
            span[0] = 0xC1;
            span[1] = Length;
            span[2] = 0xD5;
            span[3] = 0x44;
            span[4] = (byte)(seconds >> 8);
            span[5] = (byte)seconds;
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
