// <copyright file="ShowBossBannerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using System.Text;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the banner of the boss rooms to the client. Layout:
/// <code>
/// C1 len D5 43  state(u8)  seconds(u16 LE)  title(UTF-8)
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: boss banner", Description = "Shows the banner which offers the boss rooms.")]
[Guid("B7D2A6C4-1F83-4E59-9C0A-5D6E2F81A3B7")]
public class ShowBossBannerPlugIn : IShowBossBannerPlugIn
{
    private const int HeaderLength = 7;
    private const int MaxTitleBytes = 60;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowBossBannerPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowBossBannerPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBossBannerAsync(BossBannerState state, int seconds, string title)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(title);
        var titleLength = Math.Min(bytes.Length, MaxTitleBytes);
        var time = (ushort)Math.Clamp(seconds, 0, ushort.MaxValue);
        var length = HeaderLength + titleLength;

        int Write()
        {
            var span = connection.Output.GetSpan(length)[..length];
            span[0] = 0xC1;
            span[1] = (byte)length;
            span[2] = 0xD5;
            span[3] = 0x43;
            span[4] = (byte)state;
            span[5] = (byte)(time & 0xFF);
            span[6] = (byte)((time >> 8) & 0xFF);
            bytes.AsSpan(0, titleLength).CopyTo(span[HeaderLength..]);
            return length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
