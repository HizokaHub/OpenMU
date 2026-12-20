// <copyright file="ShowGroundFirePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the fire on the ground to the client. Layout:
/// <code>
/// C1 len D5 39  count  { x, y, radius, flags: 1 = burning, 2 = water, 4 = poison } * count
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: fire on the ground", Description = "Shows the fire of the Balrog on the ground.")]
[Guid("2F7C5A90-6D18-4B3E-9C47-81E0A6B3D25F")]
public class ShowGroundFirePlugIn : IShowGroundFirePlugIn
{
    private const int HeaderLength = 5;

    private const int PatchLength = 4;

    private const int MaximumPatches = (byte.MaxValue - HeaderLength) / PatchLength;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowGroundFirePlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowGroundFirePlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowGroundFireAsync(IReadOnlyList<GroundFire> patches)
    {
        if (this._player.Connection is not { Connected: true } connection)
        {
            return;
        }

        var count = Math.Min(patches.Count, MaximumPatches);
        var length = HeaderLength + (count * PatchLength);

        int Write()
        {
            var span = connection.Output.GetSpan(length)[..length];
            span[0] = 0xC1;
            span[1] = (byte)length;
            span[2] = 0xD5;
            span[3] = 0x39;
            span[4] = (byte)count;
            for (var i = 0; i < count; i++)
            {
                var offset = HeaderLength + (i * PatchLength);
                span[offset] = patches[i].X;
                span[offset + 1] = patches[i].Y;
                span[offset + 2] = patches[i].Radius;
                span[offset + 3] = (byte)((patches[i].IsBurning ? 1 : 0) | (patches[i].IsWater ? 2 : 0) | (patches[i].IsPoison ? 4 : 0));
            }

            return length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
