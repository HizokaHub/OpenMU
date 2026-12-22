// <copyright file="ChatMessageGuildProcessor.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Chat;

using System.ComponentModel;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;

/// <summary>
/// A chat message processor which sends the message to the guild.
/// </summary>
public class ChatMessageGuildProcessor : BannableChatMessageBaseProcessor
{
    /// <inheritdoc />
    public override async ValueTask SubclassProcessMessageAsync(Player sender, (string Message, string PlayerName) content)
    {
        var eventArgs = new CancelEventArgs();
        sender.GameContext.PlugInManager.GetPlugInPoint<IChatMessageReceivedPlugIn>()?.ChatMessageReceived(sender, content.Message, eventArgs);
        if (eventArgs.Cancel)
        {
            return;
        }

        if (!(sender.GuildStatus != null && (sender.GameContext as IGameServerContext)?.EventPublisher is { } publisher))
        {
            return;
        }

        // MU normal: "@>text" is the notice of the guild, which only the guild master and the assistant write.
        var text = content.Message.TrimStart('@');
        if (text.StartsWith('>') && MuNormal.MuNormalGuildRoles.GetRules(sender) is not null)
        {
            var notice = text[1..].Trim();
            if (!MuNormal.MuNormalGuildRoles.CanWriteNotice(sender.GuildStatus.Position))
            {
                await sender.ShowBlueMessageAsync("Solo el l\u00edder y el subl\u00edder pueden escribir el aviso del gremio.").ConfigureAwait(false);
            }
            else if (notice.Length > 0 && sender.GameContext is IGameServerContext serverContext)
            {
                await serverContext.ForEachGuildPlayerAsync(sender.GuildStatus.GuildId, player => player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(notice, Interfaces.MessageType.GoldenCenter)).AsTask()).ConfigureAwait(false);
            }

            return;
        }

        await publisher.GuildMessageAsync(sender.GuildStatus.GuildId, sender.SelectedCharacter!.Name, content.Message).ConfigureAwait(false);
    }
}