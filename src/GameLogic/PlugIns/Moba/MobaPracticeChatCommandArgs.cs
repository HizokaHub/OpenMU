// <copyright file="MobaPracticeChatCommandArgs.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>Arguments for <c>/mobapractica &lt;listo|class|fin&gt; [quieto]</c>.</summary>
public class MobaPracticeChatCommandArgs : ArgumentsBase
{
    /// <summary>Gets or sets the class alias of the rival ("gm", "bk", ...), <c>listo</c> or <c>fin</c>.</summary>
    [Argument("class", false)]
    public string? Class { get; set; }

    /// <summary>Gets or sets <c>quieto</c> for a rival which fights without moving, or the level for <c>listo</c>.</summary>
    [Argument("mode", false)]
    public string? Mode { get; set; }
}
