// <copyright file="TestCompanion.Controlled.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Pathfinding;

/// <content>
/// The bots which are driven by <see cref="TestBotControl"/>: any number of them, each a copy of a test character.
/// </content>
public sealed partial class TestCompanion
{
    /// <summary>
    /// Creates a bot which copies a saved test character and only does what it's ordered to.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="name">The name of the bot, 1 to 6 letters or digits.</param>
    /// <param name="ownerAccount">The test account which has the template character.</param>
    /// <param name="templateName">The name of the template character.</param>
    /// <param name="map">The map.</param>
    /// <param name="position">The position.</param>
    /// <returns>The bot.</returns>
    public static async ValueTask<TestCompanion> SpawnControlledAsync(IGameContext gameContext, string name, string ownerAccount, string templateName, GameMap map, Point position)
    {
        var bot = new TestCompanion(gameContext) { Controlled = true };
        var owner = await bot.PersistenceContext.GetAccountByLoginNameAsync(ownerAccount).ConfigureAwait(false);
        var model = owner?.Characters.FirstOrDefault(c => c.Name.Equals(templateName, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"la cuenta {ownerAccount} no tiene el personaje {templateName}");

        var loginName = "tb" + name.ToLowerInvariant();
        var account = await bot.PersistenceContext.GetAccountByLoginNameAsync(loginName).ConfigureAwait(false);
        if (account is null)
        {
            account = bot.PersistenceContext.CreateNew<Account>();
            account.LoginName = loginName;

            // Not a hash, so nobody can log into it.
            account.PasswordHash = Guid.NewGuid().ToString("N");
            account.SecurityCode = string.Empty;
            account.EMail = string.Empty;
            account.Vault = bot.PersistenceContext.CreateNew<ItemStorage>();
        }

        var characterName = "Bot" + name;
        var character = account.Characters.FirstOrDefault(c => c.Name == characterName);
        if (character is null)
        {
            character = bot.PersistenceContext.CreateNew<Character>();
            character.Name = characterName;
            character.CreateDate = DateTime.UtcNow;
            character.CharacterClass = model.CharacterClass;
            character.Inventory = bot.PersistenceContext.CreateNew<ItemStorage>();
            account.Characters.Add(character);
        }

        character.CurrentMap = map.Definition;
        character.PositionX = position.X;
        character.PositionY = position.Y;
        var equipped = model.Inventory!.Items.Where(i => i.ItemSlot <= InventoryConstants.LastEquippableItemSlotIndex).ToList();
        await bot.MirrorAsync(model, equipped, character).ConfigureAwait(false);
        await bot.PersistenceContext.SaveChangesAsync().ConfigureAwait(false);

        bot.Account = account;
        await bot.EnterAsync(character).ConfigureAwait(false);
        _ = bot.RunAsync(bot._stop.Token);
        return bot;
    }

    /// <summary>Takes a bot out of the game.</summary>
    /// <returns>A task.</returns>
    public async ValueTask LeaveAsync()
    {
        this.Target = null;
        await this._stop.CancelAsync().ConfigureAwait(false);
        await this.DisconnectAsync().ConfigureAwait(false);
    }

    /// <summary>Puts the bot somewhere else.</summary>
    /// <param name="map">The map.</param>
    /// <param name="position">The position.</param>
    /// <returns>A task.</returns>
    public async ValueTask PlaceAsync(GameMap map, Point position)
    {
        await this.TeleportToMapAsync(map, position).ConfigureAwait(false);
        await this.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
    }
}
