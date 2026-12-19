// <copyright file="SecurityAndWindowTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;

/// <summary>
/// Tests for the bugs found in the windows which wait for an answer (vault, trade), 2026-12-19.
/// </summary>
[TestFixture]
public class SecurityAndWindowTests
{
    /// <summary>
    /// A negative amount (a huge unsigned number in the packet) must not move any money.
    /// </summary>
    /// <param name="amount">The amount.</param>
    [TestCase(-1)]
    [TestCase(-2_000_000_000)]
    [TestCase(0)]
    public async ValueTask VaultMoneyRejectsNegativeAmountsAsync(int amount)
    {
        var player = await CreatePlayerWithVaultAsync(1000, 500).ConfigureAwait(false);

        Assert.That(player.TryDepositVaultMoney(amount), Is.False);
        Assert.That(player.TryTakeVaultMoney(amount), Is.False);
        Assert.That(player.Money, Is.EqualTo(1000));
        Assert.That(player.Vault!.ItemStorage.Money, Is.EqualTo(500));
    }

    /// <summary>
    /// With the vault locked by its pin, no money can be taken out.
    /// </summary>
    [Test]
    public async ValueTask LockedVaultKeepsTheMoneyAsync()
    {
        var player = await CreatePlayerWithVaultAsync(0, 500).ConfigureAwait(false);
        player.IsVaultLocked = true;

        Assert.That(player.TryTakeVaultMoney(100), Is.False);
        Assert.That(player.Vault!.ItemStorage.Money, Is.EqualTo(500));
    }

    /// <summary>
    /// The offered money can be raised up to everything the player has, counting what is already offered.
    /// </summary>
    [Test]
    public async ValueTask TradeMoneyCanBeRaisedUpToTheTotalAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var partner = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Money = 1000;
        await new TradeRequestAction().RequestTradeAsync(player, partner).ConfigureAwait(false);
        await new TradeAcceptAction().HandleTradeAcceptAsync(partner, true).ConfigureAwait(false);

        var action = new TradeMoneyAction();
        await action.TradeMoneyAsync(player, 900).ConfigureAwait(false);
        await action.TradeMoneyAsync(player, 950).ConfigureAwait(false);

        Assert.That(player.TradingMoney, Is.EqualTo(950));
        Assert.That(player.Money, Is.EqualTo(50));
    }

    /// <summary>
    /// A requester which disconnects before the answer must not leave the other one waiting.
    /// </summary>
    [Test]
    public async ValueTask DisconnectCancelsARequestedTradeAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var partner = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await new TradeRequestAction().RequestTradeAsync(player, partner).ConfigureAwait(false);

        await partner.DisconnectAsync().ConfigureAwait(false);

        Assert.That(player.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
        Assert.That(player.TradingPartner, Is.Null);
    }

    private static async ValueTask<Player> CreatePlayerWithVaultAsync(int money, int vaultMoney)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.GameContext.Configuration.MaximumVaultMoney = int.MaxValue;
        player.Money = money;
        var vault = new Moq.Mock<ItemStorage>();
        vault.SetupAllProperties();
        vault.Setup(v => v.Items).Returns(new List<Item>());
        vault.Object.Money = vaultMoney;
        player.Vault = new Storage(15 * 8, vault.Object);
        return player;
    }
}
