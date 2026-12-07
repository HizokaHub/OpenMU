// <copyright file="MobaLogChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Dev command <c>/mobalog [completo|resumen|auto]</c>: how much of the detailed trace is written (see <see cref="MobaLog"/>).
/// Without argument it tells the current mode.
/// </summary>
[Guid("A3D57C1E-8B24-4F9A-9C61-2E7F40D8B5A9")]
[PlugIn]
[Display(Name = "MOBA: detail of the log", Description = "Dev command '/mobalog [completo|resumen|auto]'.")]
[ChatCommandHelp(Command, "Detail of the MOBA log: /mobalog [completo|resumen|auto]", typeof(MobaLogChatCommandArgs), CharacterStatus.GameMaster)]
public class MobaLogChatCommandPlugIn : ChatCommandPlugInBase<MobaLogChatCommandArgs>
{
    private const string Command = "/mobalog";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, MobaLogChatCommandArgs arguments)
    {
        MobaLogMode? mode = arguments.Mode?.ToLowerInvariant() switch
        {
            "completo" => MobaLogMode.Full,
            "resumen" => MobaLogMode.Summary,
            "auto" => MobaLogMode.Auto,
            _ => null,
        };

        if (mode is { } chosen)
        {
            MobaLog.Mode = chosen;
            player.Logger.LogInformation("[MOBA-LOG] mode set to {Mode}.", chosen);
        }

        var text = MobaLog.Mode switch
        {
            MobaLogMode.Full => "completo",
            MobaLogMode.Summary => "resumen",
            _ => $"auto (resumen con mas de {MobaLog.LargeMatchChampions} campeones)",
        };
        await player.ShowBlueMessageAsync($"[mobalog] Registro: {text}.").ConfigureAwait(false);
    }
}
