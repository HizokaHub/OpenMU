// <copyright file="MobaPracticeChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// GM command <c>/mobapractica &lt;listo|class|fin&gt; [quieto]</c>: a practice fight against a duel bot of the caller's champion level, which records how the person
/// attacks (see <see cref="MobaPractice"/>).
/// </summary>
[Guid("5D0B7E2C-94A1-4F63-8C1E-3B7A2D9F60E5")]
[PlugIn]
[Display(Name = "MOBA: practice fight (GM)", Description = "'/mobapractica <listo|clase|fin> [quieto]' - ready your champion, fight a duel bot of your level and record your blows.")]
[ChatCommandHelp(Command, "GM test: practice fight against a duel bot of your level which records your blows: /mobapractica <listo|clase|fin> [quieto]", typeof(MobaPracticeChatCommandArgs), CharacterStatus.GameMaster)]
public class MobaPracticeChatCommandPlugIn : ChatCommandPlugInBase<MobaPracticeChatCommandArgs>
{
    private const string Command = "/mobapractica";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, MobaPracticeChatCommandArgs arguments)
    {
        var first = arguments.Class?.Trim().ToLowerInvariant();
        if (first == "fin")
        {
            await player.ShowBlueMessageAsync(MobaPractice.Stop(player) ? "[practica] Cortando..." : "[practica] No hay ninguna práctica corriendo.").ConfigureAwait(false);
            return;
        }

        if (!player.IsMobaClone)
        {
            await player.ShowBlueMessageAsync("[practica] Primero entra a la arena con /moba.").ConfigureAwait(false);
            return;
        }

        if (first == "listo")
        {
            var wanted = int.TryParse(arguments.Mode, out var parsed) ? parsed : MobaPractice.DefaultLevel;
            var (ready, text) = await MobaPractice.ReadyAsync(player, wanted).ConfigureAwait(false);
            await player.ShowBlueMessageAsync("[practica] " + text).ConfigureAwait(false);
            if (ready)
            {
                // The client builds the gear and the skill bar it shows when it enters the world.
                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                await player.DisconnectAsync().ConfigureAwait(false);
            }

            return;
        }

        if (MobaBotChatCommandPlugIn.ResolveClassNumber(first) is not { } classNumber)
        {
            await player.ShowBlueMessageAsync("[practica] Uso: /mobapractica listo  |  /mobapractica gm|bk|he|mg|dl|sum|rf [quieto]  |  fin").ConfigureAwait(false);
            return;
        }

        var still = string.Equals(arguments.Mode?.Trim(), "quieto", StringComparison.OrdinalIgnoreCase);
        var message = await MobaPractice.StartAsync(player, classNumber, player.MobaLevel, still).ConfigureAwait(false);
        await player.ShowBlueMessageAsync("[practica] " + message).ConfigureAwait(false);
    }
}
