// <copyright file="ShowBossVaultPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the vault of the boss prizes to the client. Layout:
/// <code>
/// C1 len D5 45  total(u16 LE)  count  { group, number(u16 LE), level, hours(u16 LE) } * count
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: vault of boss prizes", Description = "Shows the window of the vault of the boss prizes.")]
[Guid("6C0E9B42-3A57-4D81-B2F6-84D1A7C95E30")]
public class ShowBossVaultPlugIn : IShowBossVaultPlugIn
{
    private const int HeaderLength = 7;

    private const int EntryLength = 6;

    private const int MaximumEntries = (byte.MaxValue - HeaderLength) / EntryLength;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowBossVaultPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowBossVaultPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowBossVaultAsync(IReadOnlyList<MuNormalBossVault.Prize> prizes)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var total = (ushort)Math.Min(prizes.Count, ushort.MaxValue);
        var count = Math.Min(prizes.Count, MaximumEntries);
        var length = HeaderLength + (count * EntryLength);

        int Write()
        {
            var span = connection.Output.GetSpan(length)[..length];
            span[0] = 0xC1;
            span[1] = (byte)length;
            span[2] = 0xD5;
            span[3] = 0x45;
            span[4] = (byte)(total & 0xFF);
            span[5] = (byte)(total >> 8);
            span[6] = (byte)count;
            for (var i = 0; i < count; i++)
            {
                var prize = prizes[i];
                var offset = HeaderLength + (i * EntryLength);
                var hours = (ushort)Math.Clamp(prize.LastsHours, 0, ushort.MaxValue);
                span[offset] = prize.Group;
                span[offset + 1] = (byte)(prize.Number & 0xFF);
                span[offset + 2] = (byte)((prize.Number >> 8) & 0xFF);
                span[offset + 3] = prize.Level;
                span[offset + 4] = (byte)(hours & 0xFF);
                span[offset + 5] = (byte)(hours >> 8);
            }

            return length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
