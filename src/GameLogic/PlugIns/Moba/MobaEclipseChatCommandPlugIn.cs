// <copyright file="MobaEclipseChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// GM command <c>/mobaeclipse</c>: a match on the new arena (map 201), on its own copy of the map. Like
/// <c>/moba force</c> it reconnects the client as a champion; bots come with <c>/mobafight</c> once inside.
/// </summary>
[Guid("9C4F1A52-6B0E-4D83-A7E5-2F18C6D0B394")]
[PlugIn]
[Display(Name = "MOBA: enter the new arena command", Description = "GM command '/mobaeclipse' - enter a match on the new arena (map 201).")]
[ChatCommandHelp(Command, "Enter a match on the new arena (map 201) as a champion. Reconnects the client. Then /mobafight adds bots.", null, CharacterStatus.GameMaster)]
public class MobaEclipseChatCommandPlugIn : ChatCommandPlugInBase<EmptyChatCommandArgs>
{
    private const string Command = "/mobaeclipse";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, EmptyChatCommandArgs arguments)
    {
        if (player.Account is not { } account || player.SelectedCharacter is not { } real)
        {
            return;
        }

        if (MobaMatchRegistry.IsInMatch(account.GetId()))
        {
            await player.ShowBlueMessageAsync("[MOBA] Ya estás en una partida. Usa /mobaleave para salir.").ConfigureAwait(false);
            return;
        }

        var arena = await player.GameContext.CreateInstanceMapAsync(MobaMapVariant.EclipseNumber).ConfigureAwait(false);
        if (arena is null)
        {
            await player.ShowBlueMessageAsync("[MOBA] El mapa 201 no está instalado: aplica la actualización \"MOBA: Eclipse arena\" y reinicia.").ConfigureAwait(false);
            return;
        }

        await MobaArenaBoot.EnsureAsync(arena, player.GameContext).ConfigureAwait(false);
        var clone = await MobaCloneFactory.BuildCloneAsync(player, real, mapNumber: MobaMapVariant.EclipseNumber).ConfigureAwait(false);

        // Detached and not saved, for the same reason as in /moba.
        MobaCloneFactory.DetachClone(player, clone);
        player.SuppressPersistence = true;

        var accountId = account.GetId();
        MobaMatchRegistry.Enter(accountId, clone);
        if (MobaMatchRegistry.TryGetState(accountId, out var state) && state is not null)
        {
            state.Team = MobaTeam.Blue;
            state.Arena = arena;
        }

        await player.ShowBlueMessageAsync("[MOBA] Arena del Eclipse: reconectando con tu campeón...").ConfigureAwait(false);
        await player.DisconnectAsync().ConfigureAwait(false);
    }
}
