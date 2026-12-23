// <copyright file="BotSocialSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Guild;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.GameLogic.Views.Guild;

/// <summary>
/// Bots which need each other: trade, party and guild.
/// </summary>
[TestFixture]
public class BotSocialSimulationTest
{
    private BotWorld _world = null!;

    [SetUp]
    public async Task SetUpAsync() => this._world = await BotWorld.CreateAsync().ConfigureAwait(false);

    [TearDown]
    public async Task TearDownAsync() => await this._world.DisposeAsync().ConfigureAwait(false);

    /// <summary>
    /// An item and zen change hands when both accept.
    /// </summary>
    [Test]
    public async Task TradeItemAndZenAsync()
    {
        var (seller, buyer, jewel) = await this.OpenTradeAsync().ConfigureAwait(false);
        await new TradeMoneyAction().TradeMoneyAsync(buyer.Player, 400_000).ConfigureAwait(false);

        var button = new TradeButtonAction();
        await button.TradeButtonChangedAsync(seller.Player, TradeButtonState.Checked).ConfigureAwait(false);
        Assert.That(buyer.Player.Inventory!.Items, Does.Not.Contain(jewel), "one side alone must not finish it");
        await button.TradeButtonChangedAsync(buyer.Player, TradeButtonState.Checked).ConfigureAwait(false);

        Assert.That(buyer.Player.Inventory!.Items.Count(i => i.Definition == jewel.Definition), Is.EqualTo(1));
        Assert.That(seller.Player.Inventory!.Items.Count(i => i.Definition == jewel.Definition), Is.Zero);
        Assert.That(seller.Player.Money, Is.EqualTo(400_000));
        Assert.That(buyer.Player.Money, Is.EqualTo(600_000));
        Assert.That(seller.Player.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));

        // After a finished trade, a refused one must not pay the zen a second time.
        await new TradeRequestAction().RequestTradeAsync(buyer.Player, seller.Player).ConfigureAwait(false);
        await new TradeAcceptAction().HandleTradeAcceptAsync(seller.Player, false).ConfigureAwait(false);
        Assert.That(buyer.Player.Money, Is.EqualTo(600_000));
        Assert.That(seller.Player.Money, Is.EqualTo(400_000));
    }

    /// <summary>
    /// A cancel, a death or a disconnection in the middle of a trade give everything back.
    /// </summary>
    [TestCase("cancel")]
    [TestCase("death")]
    [TestCase("disconnect")]
    public async Task InterruptedTradeGivesEverythingBackAsync(string how)
    {
        var (seller, buyer, jewel) = await this.OpenTradeAsync().ConfigureAwait(false);
        var buyerZen = buyer.Player.SelectedCharacter!.Inventory!;
        await new TradeMoneyAction().TradeMoneyAsync(buyer.Player, 400_000).ConfigureAwait(false);
        await new TradeButtonAction().TradeButtonChangedAsync(seller.Player, TradeButtonState.Checked).ConfigureAwait(false);

        switch (how)
        {
            case "cancel":
                await new TradeCancelAction().CancelTradeAsync(buyer.Player).ConfigureAwait(false);
                break;
            case "death":
                await buyer.Player.ApplyBleedingDamageAsync(seller.Player, 10_000_000).ConfigureAwait(false);
                Assert.That(buyer.Player.IsAlive, Is.False);
                break;
            default:
                await buyer.Player.DisconnectAsync().ConfigureAwait(false);
                break;
        }

        await Wait.UntilAsync(() => seller.Player.PlayerState.CurrentState == PlayerState.EnteredWorld, "the trade stayed open").ConfigureAwait(false);
        Assert.That(seller.Player.Inventory!.Items, Does.Contain(jewel));
        // The character, not the player: after a disconnection the player has no character anymore.
        // Who dies by the hand of a player loses 3 % of his zen to him, as always.
        var lost = how == "death" ? 30_000 : 0;
        Assert.That(buyerZen.Money, Is.EqualTo(1_000_000 - lost));
        Assert.That(seller.Player.Money, Is.EqualTo(lost));

        if (how == "cancel")
        {
            // A later trade which is refused must not pay anything again.
            await new TradeRequestAction().RequestTradeAsync(seller.Player, buyer.Player).ConfigureAwait(false);
            await new TradeAcceptAction().HandleTradeAcceptAsync(buyer.Player, false).ConfigureAwait(false);
            Assert.That(buyer.Player.Money, Is.EqualTo(1_000_000));
        }
    }

    /// <summary>
    /// Party: invite, refuse, accept, five at most, shared experience, expel.
    /// </summary>
    [Test]
    public async Task PartyAsync()
    {
        var bots = new List<Bot>();
        for (var i = 0; i < 6; i++)
        {
            bots.Add(await this._world.AddBotAsync("Grupo" + i, level: 100).ConfigureAwait(false));
        }

        var request = new PartyRequestAction();
        var response = new PartyResponseAction();
        await request.HandlePartyRequestAsync(bots[0].Player, bots[1].Player).ConfigureAwait(false);
        await response.HandleResponseAsync(bots[1].Player, false).ConfigureAwait(false);
        Assert.That(bots[0].Player.Party, Is.Null, "refused");

        foreach (var bot in bots.Skip(1))
        {
            await request.HandlePartyRequestAsync(bots[0].Player, bot.Player).ConfigureAwait(false);
            await response.HandleResponseAsync(bot.Player, true).ConfigureAwait(false);
        }

        var party = bots[0].Player.Party!;
        Assert.That(party.PartyList, Has.Count.EqualTo(5));
        Assert.That(bots[5].Player.Party, Is.Null, "the sixth doesn't fit");

        var map = bots[0].Player.CurrentMap!;
        var monster = map.GetAttackablesInRange(new(128, 128), 255).OfType<Monster>().First(m => m.IsAlive && m.Definition.ObjectKind == DataModel.Configuration.NpcObjectKind.Monster);
        foreach (var bot in bots.Take(5))
        {
            await bot.ApproachAsync(monster).ConfigureAwait(false);
        }

        var before = bots.Take(5).Select(b => b.Player.SelectedCharacter!.Experience).ToList();
        await monster.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        await Wait.UntilAsync(() => bots.Take(5).Select((b, i) => b.Player.SelectedCharacter!.Experience > before[i]).All(x => x), "not everyone got experience").ConfigureAwait(false);

        await new PartyKickAction().KickPlayerAsync(bots[0].Player, 4).ConfigureAwait(false);
        Assert.That(party.PartyList, Has.Count.EqualTo(4));
        await new PartyKickAction().KickPlayerAsync(bots[1].Player, 1).ConfigureAwait(false);
        Assert.That(party.PartyList, Has.Count.EqualTo(3), "a member can leave by himself");
    }

    /// <summary>
    /// Guild of the MU normal game: price and level, join, roles, expel, notice of hostility without PK.
    /// </summary>
    [Test]
    public async Task GuildAsync()
    {
        var poor = await this._world.AddBotAsync("Pobre", level: 50).ConfigureAwait(false);
        await new GuildCreateAction().CreateGuildAsync(poor.Player, "Nada", new byte[32]).ConfigureAwait(false);
        Assert.That(await this._world.GuildServer.GuildExistsAsync("Nada").ConfigureAwait(false), Is.False, "level 50 and no zen");

        var master = await this.FoundAsync("Lider", "Lobos").ConfigureAwait(false);
        Assert.That(master.Player.Money, Is.EqualTo(1_000_000), "the guild costs 5 million");

        var officer = await this.JoinAsync(master, "Oficial").ConfigureAwait(false);
        var member = await this.JoinAsync(master, "Soldado").ConfigureAwait(false);
        var roles = new GuildRoleAssignAction();
        await roles.AssignRoleAsync(master.Player, "Oficial", GuildPosition.BattleMaster).ConfigureAwait(false);
        await Wait.UntilAsync(() => officer.Player.GuildStatus?.Position == GuildPosition.BattleMaster, "no role: " + string.Join(" | ", master.Messages)).ConfigureAwait(false);

        // An officer invites and expels a soldier; a soldier expels nobody.
        var recruit = await this.JoinAsync(officer, "Recluta").ConfigureAwait(false);
        var kick = new GuildKickPlayerAction();
        await kick.KickPlayerAsync(member.Player, "Recluta", "1111").ConfigureAwait(false);
        Assert.That(recruit.Player.GuildStatus, Is.Not.Null, "a soldier expelled");
        await kick.KickPlayerAsync(officer.Player, "Recluta", "1111").ConfigureAwait(false);
        await Wait.UntilAsync(() => recruit.Player.GuildStatus is null, "the officer couldn't expel").ConfigureAwait(false);
        await kick.KickPlayerAsync(officer.Player, "Lider", "1111").ConfigureAwait(false);
        Assert.That(master.Player.GuildStatus, Is.Not.Null, "the master was expelled");

        // A member leaves by himself.
        await kick.KickPlayerAsync(member.Player, "Soldado", "1111").ConfigureAwait(false);
        await Wait.UntilAsync(() => member.Player.GuildStatus is null, "couldn't leave").ConfigureAwait(false);

        // Hostility: killing the rival gives no PK.
        var rival = await this.FoundAsync("Jefe2", "Osos").ConfigureAwait(false);
        var relations = new GuildRelationshipChangeAction();
        await rival.ApproachAsync(master.Player).ConfigureAwait(false);
        await relations.RequestAsync(master.Player, rival.Player.Id, GuildRelationshipType.Hostility, GuildRelationshipRequestType.Join).ConfigureAwait(false);
        await relations.ProcessResponseAsync(rival.Player, GuildRelationshipType.Hostility, GuildRelationshipRequestType.Join, true).ConfigureAwait(false);
        await Wait.UntilAsync(
            () => this._world.Context.AreGuildsRival(master.Player.GuildStatus!.GuildId, rival.Player.GuildStatus!.GuildId),
            "no hostility: " + string.Join(" | ", master.Messages)).ConfigureAwait(false);
        await master.KillAsync(rival).ConfigureAwait(false);
        Assert.That(rival.Player.IsAlive, Is.False);
        Assert.That(master.State, Is.LessThanOrEqualTo(HeroState.Normal), "killing a rival gave PK");
    }

    /// <summary>
    /// Guild war: both masters agree, and a kill in the war gives no PK.
    /// </summary>
    [Test]
    public async Task GuildWarGivesNoPkAsync()
    {
        var one = await this.FoundAsync("Capitan1", "Rojos").ConfigureAwait(false);
        var two = await this.FoundAsync("Capitan2", "Azules").ConfigureAwait(false);
        await new GuildWarRequestAction().RequestWarAsync(one.Player, "Azules").ConfigureAwait(false);
        await new GuildWarAnswerAction().ProcessAnswerAsync(two.Player, true).ConfigureAwait(false);
        Assert.That(one.Player.GuildWarContext, Is.Not.Null, "no war: " + string.Join(" | ", one.Messages));

        await one.KillAsync(two).ConfigureAwait(false);
        Assert.That(two.Player.IsAlive, Is.False);
        Assert.That(one.State, Is.LessThanOrEqualTo(HeroState.Normal), "a kill in a guild war gave PK");
    }

    private async Task<(Bot Seller, Bot Buyer, Item Jewel)> OpenTradeAsync()
    {
        var seller = await this._world.AddBotAsync("Vende").ConfigureAwait(false);
        var buyer = await this._world.AddBotAsync("Compra").ConfigureAwait(false);
        buyer.Player.TryAddMoney(1_000_000);
        var jewel = seller.Player.PersistenceContext.CreateNew<Item>();
        jewel.Definition = this._world.Configuration.Items.First(i => i.Group == 14 && i.Number == 13);
        jewel.Durability = 1;
        Assert.That(await seller.Player.Inventory!.AddItemAsync(12, jewel).ConfigureAwait(false), Is.True);

        Assert.That(await new TradeRequestAction().RequestTradeAsync(seller.Player, buyer.Player).ConfigureAwait(false), Is.True);
        await new TradeAcceptAction().HandleTradeAcceptAsync(buyer.Player, true).ConfigureAwait(false);
        await new MoveItemAction().MoveItemAsync(seller.Player, 12, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        Assert.That(seller.Player.TemporaryStorage!.Items, Does.Contain(jewel));
        return (seller, buyer, jewel);
    }

    private async Task<Bot> FoundAsync(string name, string guild)
    {
        var master = await this._world.AddBotAsync(name).ConfigureAwait(false);
        master.Player.TryAddMoney(6_000_000);
        await new GuildCreateAction().CreateGuildAsync(master.Player, guild, new byte[32]).ConfigureAwait(false);
        await Wait.UntilAsync(() => master.Player.GuildStatus is not null, "no guild: " + string.Join(" | ", master.Messages)).ConfigureAwait(false);
        return master;
    }

    private async Task<Bot> JoinAsync(Bot inviter, string name)
    {
        var bot = await this._world.AddBotAsync(name, level: 100).ConfigureAwait(false);
        await bot.ApproachAsync(inviter.Player).ConfigureAwait(false);
        await new GuildRequestAction().RequestGuildAsync(bot.Player, inviter.Player.Id).ConfigureAwait(false);
        await new GuildRequestAnswerAction().AnswerRequestAsync(inviter.Player, true).ConfigureAwait(false);
        await Wait.UntilAsync(() => bot.Player.GuildStatus is not null, $"{name} didn't join: " + string.Join(" | ", bot.Messages)).ConfigureAwait(false);
        return bot;
    }
}
