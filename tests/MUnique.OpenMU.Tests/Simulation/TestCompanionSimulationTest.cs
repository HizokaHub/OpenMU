// <copyright file="TestCompanionSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameLogic.Views.Trade;

/// <summary>
/// The second player which a person calls in the game with <c>/compa</c>.
/// </summary>
[TestFixture]
internal class TestCompanionSimulationTest
{
    private BotWorld _world = null!;

    [SetUp]
    public async Task SetUpAsync() => this._world = await BotWorld.CreateAsync().ConfigureAwait(false);

    [TearDown]
    public async Task TearDownAsync()
    {
        await TestCompanion.RemoveAsync(this._world.Context).ConfigureAwait(false);
        await this._world.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// It comes as a mirror of the caller, says yes to party and trade, hits until death and stands up again.
    /// </summary>
    [Test]
    public async Task CompanionDoesItsPartAsync()
    {
        var owner = await this._world.AddBotAsync("Dueno", strength: 100, vitality: 8000, agility: 8000).ConfigureAwait(false);
        var command = new TestCompanionChatCommandPlugIn();
        await command.HandleCommandAsync(owner.Player, "/compa").ConfigureAwait(false);

        var companion = TestCompanion.Of(this._world.Context)!;
        Assert.That(companion, Is.Not.Null, string.Join(" | ", owner.Messages));
        Assert.That(companion.CurrentMap, Is.SameAs(owner.Player.CurrentMap));
        Assert.That(companion.Attributes![GameLogic.Attributes.Stats.Level], Is.EqualTo(400));

        await new PartyRequestAction().HandlePartyRequestAsync(owner.Player, companion).ConfigureAwait(false);
        await Wait.UntilAsync(() => companion.Party is not null && companion.Party == owner.Player.Party, "no party").ConfigureAwait(false);

        owner.Player.SelectedCharacter!.Inventory!.Money = 0;
        await new TradeRequestAction().RequestTradeAsync(owner.Player, companion).ConfigureAwait(false);
        await Wait.UntilAsync(() => companion.TradingMoney > 0, "no offer: " + companion.PlayerState.CurrentState + " owner " + owner.Player.PlayerState.CurrentState + " partner " + companion.TradingPartner + " money " + companion.Money + " | " + string.Join(" | ", owner.Messages)).ConfigureAwait(false);
        await new TradeButtonAction().TradeButtonChangedAsync(owner.Player, TradeButtonState.Checked).ConfigureAwait(false);
        await Wait.UntilAsync(() => owner.Player.Money == 100_000, "no zen").ConfigureAwait(false);

        await command.HandleCommandAsync(owner.Player, "/compa pega").ConfigureAwait(false);
        await Wait.UntilAsync(() => !owner.Player.IsAlive, "it didn't kill: " + owner.Health + "/" + owner.MaximumHealth + " target " + companion.Target + " " + companion.PlayerState.CurrentState + " dist " + companion.GetDistanceTo(owner.Player) + " | " + string.Join(" | ", owner.Messages), 30).ConfigureAwait(false);

        // Hurt while it is quiet, it dies with the next blow.
        await owner.WaitRespawnAsync().ConfigureAwait(false);
        await command.HandleCommandAsync(owner.Player, "/compa quieto").ConfigureAwait(false);
        await owner.ApproachAsync(companion).ConfigureAwait(false);
        for (var i = 0; i < 20 && companion.Attributes![GameLogic.Attributes.Stats.CurrentHealth] > 1; i++)
        {
            await owner.AttackAsync(companion).ConfigureAwait(false);
            await Task.Delay(800).ConfigureAwait(false);
        }

        Assert.That(companion.Attributes![GameLogic.Attributes.Stats.CurrentHealth], Is.LessThanOrEqualTo(1), "still tough");

        // Calling it again replaces it with a new mirror, without doubles.
        await command.HandleCommandAsync(owner.Player, "/compa fuera").ConfigureAwait(false);
        await command.HandleCommandAsync(owner.Player, "/compa").ConfigureAwait(false);
        Assert.That(TestCompanion.Of(this._world.Context), Is.Not.Null.And.Not.SameAs(companion), string.Join(" | ", owner.Messages));
    }
}
