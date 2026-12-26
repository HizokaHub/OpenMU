// <copyright file="TestCompanion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Duel;
using MUnique.OpenMU.GameLogic.PlayerActions.Guild;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A second player for testing what needs two people: a saved character which mirrors the one who calls it
/// (class, level, stats and gear), stands next to him, says yes to every request and hits when asked to.
/// </summary>
public sealed partial class TestCompanion : OfflinePlayer
{
    /// <summary>The login name of the companion's account.</summary>
    public const string AccountName = "compaprueb";

    /// <summary>The name of the companion's character.</summary>
    public const string CharacterName = "Compa";

    private const uint OfferedZen = 100_000;

    private const int BlowsToKill = 8;

    private static readonly ConcurrentDictionary<IGameContext, TestCompanion> Companions = new();

    private readonly CancellationTokenSource _stop = new();

    private bool _tradeOfferMade;

    private TestCompanion(IGameContext gameContext)
        : base(gameContext)
    {
    }

    /// <inheritdoc />
    public override bool RespawnAndContinue => true;

    /// <summary>Gets a value indicating whether the bot is driven by <see cref="TestBotControl"/>.</summary>
    public bool Controlled { get; private init; }

    /// <summary>Gets or sets the player which is attacked, if any.</summary>
    public Player? Target { get; set; }

    /// <summary>Gets the companion which is in the game, if any.</summary>
    /// <param name="gameContext">The game.</param>
    /// <returns>The companion.</returns>
    public static TestCompanion? Of(IGameContext gameContext) => Companions.GetValueOrDefault(gameContext);

    /// <summary>Removes the companion from the game.</summary>
    /// <param name="gameContext">The game.</param>
    /// <returns>A task.</returns>
    public static async ValueTask RemoveAsync(IGameContext gameContext)
    {
        if (Companions.TryRemove(gameContext, out var companion))
        {
            companion.Target = null;
            await companion._stop.CancelAsync().ConfigureAwait(false);
            await companion.DisconnectAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Puts a fresh companion next to the owner.
    /// </summary>
    /// <param name="owner">The player which is mirrored.</param>
    /// <returns>The companion, or <see langword="null"/> if it couldn't be created.</returns>
    public static async ValueTask<TestCompanion?> SpawnAsync(Player owner)
    {
        if (owner.SelectedCharacter is not { CharacterClass: not null } model || owner.Inventory is null)
        {
            return null;
        }

        var gameContext = owner.GameContext;
        await RemoveAsync(gameContext).ConfigureAwait(false);

        var companion = new TestCompanion(gameContext);
        var account = await companion.PersistenceContext.GetAccountByLoginNameAsync(AccountName).ConfigureAwait(false);
        if (account is null)
        {
            account = companion.PersistenceContext.CreateNew<Account>();
            account.LoginName = AccountName;

            // Not a hash, so nobody can log into it; and not a bot account, so the server's bots leave it alone.
            account.PasswordHash = Guid.NewGuid().ToString("N");
            account.SecurityCode = string.Empty;
            account.EMail = string.Empty;
            account.Vault = companion.PersistenceContext.CreateNew<ItemStorage>();
        }

        var character = account.Characters.FirstOrDefault(c => c.Name == CharacterName);
        if (character is null)
        {
            character = companion.PersistenceContext.CreateNew<Character>();
            character.Name = CharacterName;
            character.CreateDate = DateTime.UtcNow;
            character.CharacterClass = model.CharacterClass;
            character.Inventory = companion.PersistenceContext.CreateNew<ItemStorage>();
            account.Characters.Add(character);
        }

        character.CurrentMap = owner.SelectedCharacter!.CurrentMap;
        character.PositionX = (byte)owner.Position.X;
        character.PositionY = (byte)owner.Position.Y;
        await companion.MirrorAsync(model, owner.Inventory.EquippedItems.ToList(), character).ConfigureAwait(false);
        await companion.PersistenceContext.SaveChangesAsync().ConfigureAwait(false);

        companion.Account = account;
        await companion.EnterAsync(character).ConfigureAwait(false);
        Companions[gameContext] = companion;
        _ = companion.RunAsync(companion._stop.Token);
        return companion;
    }

    /// <summary>Brings the companion next to a player, on his map or boss room.</summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public async ValueTask ComeToAsync(Player player)
    {
        if (player.CurrentMap is not { } map)
        {
            return;
        }

        this.BoundMap = map.IsInstance ? map : null;
        await this.TeleportToMapAsync(map, Beside(map, player.Position)).ConfigureAwait(false);
        await this.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
    }

    /// <summary>Asks the player for a trade, as a player would do.</summary>
    /// <param name="player">The player.</param>
    /// <returns>True, if the request was sent.</returns>
    public ValueTask<bool> RequestTradeAsync(Player player) => new TradeRequestAction().RequestTradeAsync(this, player);

    /// <inheritdoc />
    protected override ICustomPlugInContainer<IViewPlugIn> CreateViewPlugInContainer()
        => new CompanionViews(base.CreateViewPlugInContainer());

    /// <inheritdoc />
    protected override void StartIntelligence()
    {
        // It only does what it's told to.
    }

    private static Point Beside(GameMap map, Point point)
    {
        (int X, int Y)[] offsets = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1)];
        foreach (var (x, y) in offsets)
        {
            var candidate = new Point((byte)Math.Clamp(point.X + x, 0, 255), (byte)Math.Clamp(point.Y + y, 0, 255));
            if (map.Terrain.WalkMap[candidate.X, candidate.Y])
            {
                return candidate;
            }
        }

        return point;
    }

    private async ValueTask MirrorAsync(Character model, IReadOnlyCollection<Item> equipped, Character character)
    {
        character.CharacterClass = model.CharacterClass;
        character.Experience = model.Experience;
        character.MasterExperience = model.MasterExperience;
        character.State = HeroState.Normal;
        character.StateRemainingSeconds = 0;
        character.PlayerKillCount = 0;

        foreach (var old in character.Attributes.ToList())
        {
            character.Attributes.Remove(old);
            await this.PersistenceContext.DeleteAsync(old).ConfigureAwait(false);
        }

        foreach (var attribute in model.Attributes)
        {
            var definition = this.GameContext.Configuration.Attributes.First(a => a == attribute.Definition);
            character.Attributes.Add(this.PersistenceContext.CreateNew<StatAttribute>(definition, attribute.Value));
        }

        var inventory = character.Inventory!;
        inventory.Money = Math.Max(inventory.Money, 1_000_000);

        // Only what is worn gets replaced; whatever was traded to it stays in its bag.
        foreach (var old in inventory.Items.Where(i => i.ItemSlot <= InventoryConstants.LastEquippableItemSlotIndex).ToList())
        {
            inventory.Items.Remove(old);
            await this.PersistenceContext.DeleteAsync(old).ConfigureAwait(false);
        }

        foreach (var worn in equipped)
        {
            var copy = this.PersistenceContext.CreateNew<Item>();
            copy.AssignValues(worn);
            copy.ItemSlot = worn.ItemSlot;
            inventory.Items.Add(copy);
        }

        foreach (var old in character.LearnedSkills.ToList())
        {
            character.LearnedSkills.Remove(old);
            await this.PersistenceContext.DeleteAsync(old).ConfigureAwait(false);
        }

        foreach (var learned in model.LearnedSkills.Where(s => s.Skill is not null).ToList())
        {
            var entry = this.PersistenceContext.CreateNew<SkillEntry>();
            entry.Skill = this.GameContext.Configuration.Skills.First(s => s.Number == learned.Skill!.Number);
            entry.Level = learned.Level;
            character.LearnedSkills.Add(entry);
        }
    }

    private async ValueTask EnterAsync(Character character)
    {
        await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.LoginScreen).ConfigureAwait(false);
        await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.Authenticated).ConfigureAwait(false);
        await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.CharacterSelection).ConfigureAwait(false);
        await this.GameContext.AddPlayerAsync(this).ConfigureAwait(false);
        await this.SetSelectedCharacterAsync(character).ConfigureAwait(false);
        await this.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        this.HuntingOrigin = this.Position;
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(700, cancellationToken).ConfigureAwait(false);
                await this.AnswerAsync().ConfigureAwait(false);
                await this.StrikeAsync().ConfigureAwait(false);
                if (!this.Controlled)
                {
                    this.GiveInIfHurt();
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "The test companion failed.");
            }
        }
    }

    /// <summary>
    /// A mirror with the gear of an equipped player takes hundreds of blows to die. Once somebody hurt it while it
    /// isn't fighting itself, the next blow kills it.
    /// </summary>
    private void GiveInIfHurt()
    {
        if (this.Target is null && this.IsAlive && this.Attributes is { } attributes
            && (attributes[Stats.CurrentHealth] < attributes[Stats.MaximumHealth] || attributes[Stats.CurrentShield] < attributes[Stats.MaximumShield]))
        {
            attributes[Stats.CurrentShield] = 0;
            attributes[Stats.CurrentHealth] = 1;
        }
    }

    /// <summary>Says yes to whatever another player asked for.</summary>
    private async ValueTask AnswerAsync()
    {
        if (this.LastPartyRequester is not null)
        {
            await new PartyResponseAction().HandleResponseAsync(this, true).ConfigureAwait(false);
        }

        if (this.LastGuildRequester is not null)
        {
            await new GuildRequestAnswerAction().AnswerRequestAsync(this, true).ConfigureAwait(false);
        }

        if (this.DuelRoom is { State: DuelState.DuelRequested } room && room.Opponent == this)
        {
            await new DuelActions().HandleDuelResponseAsync(this, room.Requester, true).ConfigureAwait(false);
        }

        if (this.PlayerState.CurrentState == GameLogic.PlayerState.TradeRequested && this.TradingPartner is { } partner
            && partner.TradingPartner == this && !this._tradeOfferMade)
        {
            await new TradeAcceptAction().HandleTradeAcceptAsync(this, true).ConfigureAwait(false);
        }

        if (this.PlayerState.CurrentState == GameLogic.PlayerState.TradeOpened)
        {
            if (!this._tradeOfferMade)
            {
                this._tradeOfferMade = true;
                await new TradeMoneyAction().TradeMoneyAsync(this, OfferedZen).ConfigureAwait(false);
            }
            else if (this.TradingPartner is Player { PlayerState.CurrentState: var state } && state == GameLogic.PlayerState.TradeButtonPressed)
            {
                await new TradeButtonAction().TradeButtonChangedAsync(this, TradeButtonState.Checked).ConfigureAwait(false);
            }
        }
        else if (this.PlayerState.CurrentState == GameLogic.PlayerState.EnteredWorld)
        {
            this._tradeOfferMade = false;
        }
    }

    private async ValueTask StrikeAsync()
    {
        if (this.Target is not { } target || !this.IsAlive || this.PlayerState.CurrentState != GameLogic.PlayerState.EnteredWorld)
        {
            return;
        }

        if (!target.IsAlive)
        {
            // One death is enough to see what happens.
            this.Target = null;
            return;
        }

        if (target.CurrentMap != this.CurrentMap || target.GetDistanceTo(this) > 3)
        {
            await this.ComeToAsync(target).ConfigureAwait(false);
        }

        await new HitAction().HitAsync(this, target, 0x78, this.GetDirectionTo(target)).ConfigureAwait(false);

        // A mirror without skills only tickles an equipped player who regenerates: each blow also takes a fixed part
        // of the life, so that the death which is to be tested comes in a few seconds.
        if (target.IsAlive && !target.IsAtSafezone())
        {
            await target.ApplyBleedingDamageAsync(this, (uint)((target.Attributes![Stats.MaximumHealth] + target.Attributes[Stats.MaximumShield]) / BlowsToKill)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The views of an offline player, plus the ones without which the game refuses to trade with it.
    /// </summary>
    private sealed class CompanionViews(ICustomPlugInContainer<IViewPlugIn> offline)
        : ICustomPlugInContainer<IViewPlugIn>, IShowTradeRequestPlugIn, IShowTradeRequestAnswerPlugIn
    {
        public T? GetPlugIn<T>()
            where T : class, IViewPlugIn
            => this as T ?? offline.GetPlugIn<T>();

        public ValueTask ShowTradeRequestAsync(ITrader requester) => ValueTask.CompletedTask;

        public ValueTask ShowTradeRequestAnswerAsync(bool tradeAccepted) => ValueTask.CompletedTask;
    }
}
