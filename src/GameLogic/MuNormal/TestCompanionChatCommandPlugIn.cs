// <copyright file="TestCompanionChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlayerActions.Duel;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Dev command <c>/compa [order]</c>: drives the <see cref="TestCompanion"/> and says what to look at.
/// </summary>
[Guid("3E7B1C52-9A4D-4F0E-B6A1-72D8C5E94F13")]
[PlugIn]
[Display(Name = "Test companion", Description = "Dev command '/compa [ven|pega|quieto|grupo|trato|duelo|fuera]'.")]
[ChatCommandHelp(Command, "A second player for tests: /compa [ven|pega|quieto|grupo|trato|duelo|fuera]", null, CharacterStatus.GameMaster)]
public class TestCompanionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/compa";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var order = command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault()?.ToLowerInvariant();
        if (order == "fuera")
        {
            await TestCompanion.RemoveAsync(player.GameContext).ConfigureAwait(false);
            await SayAsync(player, "Compa salió del juego.").ConfigureAwait(false);
            return;
        }

        if (player.IsMobaClone)
        {
            await SayAsync(player, "Compa es para el MU normal: sal de la partida primero.").ConfigureAwait(false);
            return;
        }

        var companion = TestCompanion.Of(player.GameContext);
        if (companion is null || order is null)
        {
            companion = await TestCompanion.SpawnAsync(player).ConfigureAwait(false);
            if (companion is null)
            {
                await SayAsync(player, "No pude crear a Compa.").ConfigureAwait(false);
                return;
            }

            await SayAsync(player, "Compa está a tu lado, igual a ti. Órdenes: ven, pega, quieto, grupo, trato, duelo, fuera.").ConfigureAwait(false);
            await SayAsync(player, "Revisa: que se vea su nombre y su equipo.").ConfigureAwait(false);
            if (order is null or "ven")
            {
                return;
            }
        }

        switch (order)
        {
            case "ven":
                await companion.ComeToAsync(player).ConfigureAwait(false);
                break;
            case "pega":
                // Party members can't hurt each other.
                if (companion.Party is { } party)
                {
                    await party.KickMySelfAsync(companion).ConfigureAwait(false);
                }

                companion.Target = player;
                await SayAsync(player, "Te va a pegar hasta matarte. Revisa: nombre de Compa en color PK; si le pegas tú, es defensa propia.").ConfigureAwait(false);
                break;
            case "quieto":
                companion.Target = null;
                await SayAsync(player, "Compa quieto. Si lo matas, revisa tu color de PK y el aviso.").ConfigureAwait(false);
                break;
            case "grupo":
                await new PartyRequestAction().HandlePartyRequestAsync(companion, player).ConfigureAwait(false);
                await SayAsync(player, "Te invitó al grupo. Revisa: la ventana, la lista del grupo y la experiencia compartida.").ConfigureAwait(false);
                break;
            case "trato":
                await companion.ComeToAsync(player).ConfigureAwait(false);
                if (await companion.RequestTradeAsync(player).ConfigureAwait(false))
                {
                    await SayAsync(player, "Te pidió intercambio. Pone 100.000 zen y acepta cuando aceptes. Revisa: zen antes y después, y cancelar.").ConfigureAwait(false);
                }
                else
                {
                    await SayAsync(player, "No pudo pedir el intercambio.").ConfigureAwait(false);
                }

                break;
            case "duelo":
                await new DuelActions().HandleDuelRequestAsync(companion, player).ConfigureAwait(false);
                await SayAsync(player, "Te retó a duelo (hay nivel y zona mínimos). Revisa: arena, marcador y vuelta.").ConfigureAwait(false);
                break;
            default:
                await SayAsync(player, "Órdenes: ven, pega, quieto, grupo, trato, duelo, fuera.").ConfigureAwait(false);
                break;
        }
    }

    private static ValueTask SayAsync(Player player, string text) => player.ShowBlueMessageAsync("[compa] " + text);
}
