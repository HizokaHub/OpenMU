// <copyright file="BotWorld.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.GuildServer;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// A whole game in memory with the real data of the "MU normal" game, in which scripted players ("bots") play:
/// they fight bosses and each other, trade, form guilds and parties. Nothing touches the database or the server.
/// </summary>
internal sealed class BotWorld : IAsyncDisposable
{
    private readonly Dictionary<string, Bot> _bots = new();

    private BotWorld(GameServerContext context, GameConfiguration configuration, IGuildServer guildServer, MuNormalConfiguration rules)
    {
        this.Context = context;
        this.Configuration = configuration;
        this.GuildServer = guildServer;
        this.Rules = rules;
    }

    public GameServerContext Context { get; }

    public GameConfiguration Configuration { get; }

    public IGuildServer GuildServer { get; }

    public MuNormalConfiguration Rules { get; }

    public static async Task<BotWorld> CreateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var definition = (await context.GetAsync<GameServerDefinition>().ConfigureAwait(false)).First();
        definition.GameConfiguration = configuration;

        UpdatePlugInBase[] updates =
        [
            new MuNormalRulesUpdatePlugIn(),
            new MuNormalZonesUpdatePlugIn(),
            new MuNormalDropsUpdatePlugIn(),
            new MuNormalPotionsUpdatePlugIn(),
            new MuNormalShopsUpdatePlugIn(),
            new MuNormalSocialUpdatePlugIn(),
            new MuNormalEventsUpdatePlugIn(),
            new MuNormalTalismanUpdatePlugIn(),
            new MuNormalHarmonyNpcUpdatePlugIn(),
        ];
        foreach (var update in updates)
        {
            await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        }

        var plugInManager = new PlugInManager(
            configuration.PlugInConfigurations.Where(p => p.TypeId == typeof(MuNormalFeaturePlugIn).GUID || p.TypeId == typeof(MUnique.OpenMU.GameLogic.Resets.ResetFeaturePlugIn).GUID).ToList(),
            new NullLoggerFactory(),
            null,
            null);
        var mapInitializer = new MapInitializer(configuration, new NullLogger<MapInitializer>(), NullDropGenerator.Instance, null);

        BotWorld? world = null;
        var gameServer = new Mock<IGameServer>();
        gameServer.Setup(s => s.AssignGuildToPlayerAsync(It.IsAny<string>(), It.IsAny<GuildMemberStatus>()))
            .Callback((string name, GuildMemberStatus status) =>
            {
                if (world!._bots.TryGetValue(name, out var bot))
                {
                    bot.Player.GuildStatus = status;

                    // As the real server does, so that the guild finds its members (chat, war).
                    world.Context.RegisterGuildMemberAsync(bot.Player).AsTask().GetAwaiter().GetResult();
                }
            });
        gameServer.Setup(s => s.GuildPlayerKickedAsync(It.IsAny<string>()))
            .Callback((string name) =>
            {
                if (world!._bots.TryGetValue(name, out var bot))
                {
                    bot.Player.GuildStatus = null;
                }
            });
        // What the real game server does when the guild server tells it about hostile guilds.
        gameServer.Setup(s => s.GuildHostilityChangedAsync(It.IsAny<uint>(), It.IsAny<IReadOnlyList<uint>>(), It.IsAny<uint>(), It.IsAny<IReadOnlyList<uint>>(), It.IsAny<bool>()))
            .Callback((uint a, IReadOnlyList<uint> alliesA, uint b, IReadOnlyList<uint> alliesB, bool created) => world!.Context.UpdateGuildHostility(a, alliesA, b, alliesB, created));
        var guildServer = new OpenMU.GuildServer.GuildServer(
            new GuildChangeToGameServerPublisher(new Dictionary<int, IGameServer> { { definition.ServerID, gameServer.Object } }),
            contextProvider,
            new NullLogger<OpenMU.GuildServer.GuildServer>());

        var gameContext = new GameServerContext(
            definition,
            guildServer,
            new Mock<IEventPublisher>().Object,
            new Mock<ILoginServer>().Object,
            new Mock<IFriendServer>().Object,
            contextProvider,
            mapInitializer,
            new NullLoggerFactory(),
            plugInManager,
            NullDropGenerator.Instance,
            new ConfigurationChangeMediator());
        mapInitializer.PlugInManager = gameContext.PlugInManager;
        mapInitializer.PathFinderPool = gameContext.PathFinderPool;

        var rules = gameContext.GetMuNormalRules() ?? throw new InvalidOperationException("The rules of the MU normal game are off.");

        // No files and no bosses by the clock: the tests open their rooms themselves.
        rules.JournalDirectory = string.Empty;
        rules.BossRooms = false;
        world = new BotWorld(gameContext, configuration, guildServer, rules);
        return world;
    }

    /// <summary>
    /// Creates a bot with a real character class and puts it into the world.
    /// </summary>
    public async Task<Bot> AddBotAsync(string name, int level = 400, int resets = 0, int strength = 8000, int vitality = 3000, int agility = 500, byte classNumber = 4, ushort mapNumber = 0, Point? position = null)
    {
        var player = new BotPlayer(this.Context);
        var account = player.PersistenceContext.CreateNew<Account>();
        account.LoginName = "acc_" + name;
        account.SecurityCode = "1111";
        account.Vault = player.PersistenceContext.CreateNew<ItemStorage>();
        player.Account = account;

        var characterClass = this.Configuration.CharacterClasses.First(c => c.Number == classNumber);
        var character = player.PersistenceContext.CreateNew<Character>();
        character.Id = Guid.NewGuid();
        character.Name = name;
        character.CharacterClass = characterClass;
        foreach (var attribute in characterClass.StatAttributes)
        {
            var value = attribute.BaseValue;
            if (attribute.Attribute == Stats.Level)
            {
                value = level;
            }
            else if (attribute.Attribute == Stats.Resets)
            {
                value = resets;
            }
            else if (attribute.Attribute == Stats.BaseStrength)
            {
                value = strength;
            }
            else if (attribute.Attribute == Stats.BaseAgility)
            {
                value = agility;
            }
            else if (attribute.Attribute == Stats.BaseVitality)
            {
                value = vitality;
            }

            character.Attributes.Add(player.PersistenceContext.CreateNew<StatAttribute>(attribute.Attribute, value));
        }

        var map = this.Configuration.Maps.First(m => m.Number == mapNumber);
        var spot = position ?? await this.FieldAsync(mapNumber).ConfigureAwait(false);
        character.CurrentMap = map;
        character.PositionX = spot.X;
        character.PositionY = spot.Y;
        character.Inventory = player.PersistenceContext.CreateNew<ItemStorage>();
        account.Characters.Add(character);

        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await this.Context.AddPlayerAsync(player).ConfigureAwait(false);
        await player.SetSelectedCharacterAsync(character).ConfigureAwait(false);
        await player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);

        var bot = new Bot(this, player);
        this._bots[name] = bot;
        bot.Heal();
        return bot;
    }

    /// <summary>A free point outside of the towns, where players can hit each other.</summary>
    public async Task<Point> FieldAsync(ushort mapNumber)
    {
        var map = await this.Context.GetMapAsync(mapNumber).ConfigureAwait(false) ?? throw new InvalidOperationException("No map " + mapNumber);
        for (var x = 150; x < 250; x++)
        {
            for (var y = 150; y < 250; y++)
            {
                if (map.Terrain.WalkMap[x, y] && map.Terrain.WalkMap[x + 1, y] && !map.Terrain.SafezoneMap[x, y] && !map.Terrain.SafezoneMap[x + 1, y])
                {
                    return new Point((byte)x, (byte)y);
                }
            }
        }

        throw new InvalidOperationException("No field on map " + mapNumber);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var bot in this._bots.Values)
        {
            await bot.Player.DisposeAsync().ConfigureAwait(false);
        }

        await this.Context.DisposeAsync().ConfigureAwait(false);
    }

    private sealed class BotPlayer : Player
    {
        public BotPlayer(IGameContext gameContext)
            : base(gameContext)
        {
        }

        protected override ICustomPlugInContainer<IViewPlugIn> CreateViewPlugInContainer() => new MockViewPlugInContainer();
    }
}

/// <summary>
/// One scripted player.
/// </summary>
internal sealed class Bot
{
    private readonly BotWorld _world;

    public Bot(BotWorld world, Player player)
    {
        this._world = world;
        this.Player = player;
    }

    public Player Player { get; }

    public string Name => this.Player.Name;

    public HeroState State => this.Player.SelectedCharacter!.State;

    public int Health => (int)this.Player.Attributes![Stats.CurrentHealth];

    public int MaximumHealth => (int)this.Player.Attributes![Stats.MaximumHealth];

    /// <summary>Gets all messages which the game showed to this bot.</summary>
    public IReadOnlyList<string> Messages => Mock.Get(this.View<MUnique.OpenMU.GameLogic.Views.IShowMessagePlugIn>()).Invocations
        .SelectMany(i => i.Arguments.OfType<string>())
        .ToList();

    public T View<T>()
        where T : class, IViewPlugIn
        => this.Player.ViewPlugIns.GetPlugIn<T>()!;

    public int Calls<T>()
        where T : class, IViewPlugIn
        => Mock.Get(this.View<T>()).Invocations.Count;

    public void Heal()
    {
        var attributes = this.Player.Attributes!;
        attributes[Stats.CurrentHealth] = attributes[Stats.MaximumHealth];
        attributes[Stats.CurrentShield] = attributes[Stats.MaximumShield];
        attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
    }

    /// <summary>Walks into a map the way the client does: warp, then "I loaded it".</summary>
    public async Task GoToAsync(GameMap map, Point point)
    {
        await this.Player.TeleportToMapAsync(map, point).ConfigureAwait(false);
        await this.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
    }

    /// <summary>Stands next to the target, on the same map.</summary>
    public async Task ApproachAsync(ILocateable target)
    {
        var point = new Point((byte)(target.Position.X + 1), target.Position.Y);
        if (this.Player.CurrentMap != target.CurrentMap)
        {
            await this.GoToAsync(target.CurrentMap!, point).ConfigureAwait(false);
        }
        else
        {
            this.Player.Position = point;
        }
    }

    /// <summary>One normal attack with the real formulas.</summary>
    public async Task<HitInfo?> AttackAsync(IAttackable target) => await target.AttackByAsync(this.Player, null, false).ConfigureAwait(false);

    /// <summary>Attacks until the target dies; a finishing blow after many hits, so that a test never hangs.</summary>
    public async Task KillAsync(Bot victim)
    {
        await this.ApproachAsync(victim.Player).ConfigureAwait(false);
        for (var i = 0; i < 200 && victim.Player.IsAlive; i++)
        {
            await this.AttackAsync(victim.Player).ConfigureAwait(false);
        }

        if (victim.Player.IsAlive)
        {
            await victim.Player.ApplyBleedingDamageAsync(this.Player, (uint)((victim.MaximumHealth + (int)victim.Player.Attributes![Stats.MaximumShield]) * 10)).ConfigureAwait(false);
        }
    }

    /// <summary>Waits until the bot stands up again after dying.</summary>
    public async Task WaitRespawnAsync()
    {
        await Wait.UntilAsync(() => this.Player.IsAlive && this.Player.PlayerState.CurrentState != PlayerState.Dead, $"{this.Name} didn't respawn").ConfigureAwait(false);
        await this.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        this.Heal();
    }

    public override string ToString() => this.Name;
}

internal static class Wait
{
    public static async Task UntilAsync(Func<bool> condition, string failure, int seconds = 10)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (!condition())
        {
            if (DateTime.UtcNow > until)
            {
                Assert.Fail(failure);
            }

            await Task.Delay(50).ConfigureAwait(false);
        }
    }
}
