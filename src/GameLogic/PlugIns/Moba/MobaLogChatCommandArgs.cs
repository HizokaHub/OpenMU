// <copyright file="MobaLogChatCommandArgs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>Arguments of <c>/mobalog</c>.</summary>
public class MobaLogChatCommandArgs : ArgumentsBase
{
    /// <summary>Gets or sets the mode: "completo", "resumen" or "auto". Without it, the current mode is shown.</summary>
    [Argument("mode", false)]
    public string? Mode { get; set; }
}
