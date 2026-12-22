// <copyright file="MuNormalVaultChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command <c>/baul</c>: opens the window of the vault of the boss prizes.
/// </summary>
[Guid("C9D35A17-6E84-4B20-95F1-2A7C40E8B39D")]
[PlugIn]
[Display(Name = "Chat command /baul", Description = "Opens the vault of the boss prizes.")]
[ChatCommandHelp(CommandKey, CharacterStatus.Normal)]
public class MuNormalVaultChatCommandPlugIn : IChatCommandPlugIn
{
    private const string CommandKey = "/baul";

    /// <inheritdoc />
    public string Key => CommandKey;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        await MuNormalVaultActions.ShowAsync(player).ConfigureAwait(false);
    }
}
