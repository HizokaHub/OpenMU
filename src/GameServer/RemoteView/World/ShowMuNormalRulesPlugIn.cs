// <copyright file="ShowMuNormalRulesPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.World;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the rules of the "MU normal" game to the client. Layout:
/// <code>
/// C1 05 D5 47  flags (1 = skills don't ask for energy)
/// </code>
/// </summary>
[PlugIn]
[Display(Name = "MU normal: rules of the client", Description = "Tells the client the rules of the MU normal game.")]
[Guid("D4A7E019-5C8B-4F26-9A13-7E2D6B8C50F4")]
public class ShowMuNormalRulesPlugIn : IShowMuNormalRulesPlugIn
{
    private const int Length = 5;

    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="ShowMuNormalRulesPlugIn"/> class.</summary>
    /// <param name="player">The player.</param>
    public ShowMuNormalRulesPlugIn(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowMuNormalRulesAsync()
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
            span[3] = 0x47;
            span[4] = 1;
            return Length;
        }

        await connection.SendAsync(Write).ConfigureAwait(false);
    }
}
