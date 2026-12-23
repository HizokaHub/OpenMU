// <copyright file="MuNormalBossRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// One room of a boss: a copy of its map without monsters, the boss and its fighters.
/// The fight mechanic and the own prize of each boss are in the derived classes.
/// </summary>
public abstract class MuNormalBossRoom
{
    private readonly ConcurrentDictionary<Player, Return> _players = new();

    private readonly ConcurrentDictionary<string, Fighter> _fighters = new();

    private static readonly ConcurrentDictionary<GameMap, int> PvpMaps = new();

    private static readonly TimeSpan RebirthDelay = TimeSpan.FromSeconds(3);

    private Monster? _boss;

    private MonsterDefinition? _definition;

    private DateTime _bornAgainAt;

    private volatile bool _isBeingBornAgain;

    private int _lifePerPerson;

    private int _isRewarded;
    private string? _lastHitter;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalBossRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    protected MuNormalBossRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
    {
        this.GameContext = gameContext;
        this.Rules = rules;
        this.Map = map;
        this.Rank = rank;
    }

    /// <summary>
    /// Gets the number of the boss in the hourly order, see <see cref="MuNormalBossSchedule.Names"/>.
    /// </summary>
    public abstract int Boss { get; }

    /// <summary>
    /// Gets the name of the boss with its article, as it starts a sentence.
    /// </summary>
    public string Title => MuNormalBossSchedule.GetTitle(this.Boss);

    /// <summary>
    /// Gets the map of the room.
    /// </summary>
    public GameMap Map { get; }

    /// <summary>
    /// Gets the rank of the room.
    /// </summary>
    public int Rank { get; }

    /// <summary>
    /// Gets a value indicating whether another player fits in.
    /// </summary>
    public bool HasSpace => this._fighters.Count < this.Rules.BossRoomSize && !this.IsOver;

    /// <summary>
    /// Gets the moment at which the fight ended.
    /// </summary>
    public DateTime? EndedAt { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the fight ended.
    /// </summary>
    public bool IsOver => this.EndedAt is not null;

    /// <summary>
    /// Gets the game.
    /// </summary>
    protected IGameContext GameContext { get; }

    /// <summary>
    /// Gets the rules.
    /// </summary>
    protected MuNormalConfiguration Rules { get; }

    /// <summary>
    /// Gets the players who are in the room right now.
    /// </summary>
    protected IEnumerable<Player> Players => this._players.Keys;

    /// <summary>
    /// Gets the monster number of the boss.
    /// </summary>
    protected abstract short MonsterNumber { get; }

    /// <summary>
    /// Gets the point where the boss stands.
    /// </summary>
    protected abstract Point Center { get; }

    /// <summary>
    /// Gets a value indicating whether the fighters of the room can attack each other.
    /// </summary>
    protected virtual bool IsPvp => false;

    /// <summary>
    /// Gets a value indicating whether the boss comes back once after dying, with half of its life.
    /// </summary>
    protected virtual bool CanBeBornAgain => false;

    /// <summary>
    /// Gets a value indicating whether the boss isn't there from the start: the room prepares something else first
    /// and calls <see cref="SpawnBossNowAsync"/> later.
    /// </summary>
    protected virtual bool BossComesLater => false;

    /// <summary>
    /// Determines whether the map is the room of a boss in which the players fight each other.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <returns><c>true</c>, if the players can attack each other there.</returns>
    public static bool IsPvpMap(GameMap? map) => map is not null && PvpMaps.ContainsKey(map);

    /// <summary>
    /// Gets the boss of a room where the players fight each other.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <returns>The order number of the boss; <c>null</c> if it is not a room of PvP.</returns>
    public static int? GetPvpBoss(GameMap? map) => map is not null && PvpMaps.TryGetValue(map, out var boss) ? boss : null;

    /// <summary>
    /// Determines whether the player fulfills what the map of the boss asks for.
    /// </summary>
    /// <param name="boss">The number of the boss in the hourly order.</param>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player may fight it.</returns>
    public static bool MayFight(int boss, Player player)
        => boss != MuNormalDarkPhoenixRoom.Order || player.Attributes?[Stats.CanFly] > 0;

    /// <summary>
    /// Creates a room of a boss, if the boss is programmed.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="boss">The number of the boss in the hourly order.</param>
    /// <param name="rank">The rank.</param>
    /// <returns>The room, or <c>null</c> if it couldn't be created.</returns>
    public static async ValueTask<MuNormalBossRoom?> CreateAsync(IGameContext gameContext, MuNormalConfiguration rules, int boss, int rank)
    {
        var (mapNumber, monsterNumber) = boss switch
        {
            MuNormalIceQueenRoom.Order => (MuNormalIceQueenRoom.MapNumber, MuNormalIceQueenRoom.Monster),
            MuNormalBalrogRoom.Order => (MuNormalBalrogRoom.MapNumber, MuNormalBalrogRoom.Monster),
            MuNormalHydraRoom.Order => (MuNormalHydraRoom.MapNumber, MuNormalHydraRoom.Monster),
            MuNormalZaikanRoom.Order => (MuNormalZaikanRoom.MapNumber, MuNormalZaikanRoom.Monster),
            MuNormalHellMaineRoom.Order => (MuNormalHellMaineRoom.MapNumber, MuNormalHellMaineRoom.Monster),
            MuNormalDarkPhoenixRoom.Order => (MuNormalDarkPhoenixRoom.MapNumber, MuNormalDarkPhoenixRoom.Monster),
            MuNormalSelupanRoom.Order => (MuNormalSelupanRoom.MapNumber, MuNormalSelupanRoom.Monster),
            MuNormalRedDragonRoom.Order => (MuNormalRedDragonRoom.MapNumber, MuNormalRedDragonRoom.Monster),
            MuNormalErohimRoom.Order => (MuNormalErohimRoom.MapNumber, MuNormalErohimRoom.Monster),
            MuNormalKundunRoom.Order => (MuNormalKundunRoom.MapNumber, MuNormalKundunRoom.Monster),
            _ => ((ushort)0, (short)0),
        };
        var definition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == monsterNumber);
        if (definition is null || await gameContext.CreateInstanceMapAsync(mapNumber, true).ConfigureAwait(false) is not { } map)
        {
            return null;
        }

        MuNormalBossRoom room = boss switch
        {
            MuNormalIceQueenRoom.Order => new MuNormalIceQueenRoom(gameContext, rules, map, rank),
            MuNormalBalrogRoom.Order => new MuNormalBalrogRoom(gameContext, rules, map, rank),
            MuNormalHydraRoom.Order => new MuNormalHydraRoom(gameContext, rules, map, rank),
            MuNormalZaikanRoom.Order => new MuNormalZaikanRoom(gameContext, rules, map, rank),
            MuNormalHellMaineRoom.Order => new MuNormalHellMaineRoom(gameContext, rules, map, rank),
            MuNormalDarkPhoenixRoom.Order => new MuNormalDarkPhoenixRoom(gameContext, rules, map, rank),
            MuNormalRedDragonRoom.Order => new MuNormalRedDragonRoom(gameContext, rules, map, rank),
            MuNormalErohimRoom.Order => new MuNormalErohimRoom(gameContext, rules, map, rank),
            MuNormalKundunRoom.Order => new MuNormalKundunRoom(gameContext, rules, map, rank),
            _ => new MuNormalSelupanRoom(gameContext, rules, map, rank),
        };
        if (room.IsPvp)
        {
            PvpMaps[map] = boss;
        }

        await room.SpawnBossAsync(definition).ConfigureAwait(false);
        return room;
    }

    /// <summary>
    /// Determines whether a character already fought in this room.
    /// </summary>
    /// <param name="character">The name of the character.</param>
    /// <returns><c>true</c>, if so.</returns>
    public bool Knows(string character) => this._fighters.ContainsKey(character);

    /// <summary>
    /// Determines whether the player is on the map of this room.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player is in the room.</returns>
    public bool IsInside(Player player) => player.CurrentMap == this.Map;

    /// <summary>
    /// Determines whether a player of the room is not in it anymore: a dead one returns to the normal map (with the
    /// banner he comes back). While the client loads a map, the player is on no map and counts as not alive; that is
    /// not leaving, otherwise he would end up on the normal map instead of the room.
    /// </summary>
    /// <param name="current">The map of the player.</param>
    /// <param name="isAlive">Whether he is alive.</param>
    /// <param name="room">The map of the room.</param>
    /// <returns><see langword="true"/> if he left.</returns>
    public static bool HasLeft(GameMap? current, bool isAlive, GameMap room)
        => current is not null && (current != room || !isAlive);

    /// <summary>
    /// Brings a player into the room. The boss gets more life for each new fighter.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public async ValueTask EnterAsync(Player player)
    {
        if (player.CurrentMap is not { } current || current == this.Map)
        {
            return;
        }

        this._players[player] = new Return(current, player.Position);
        if (this._fighters.TryAdd(player.Name, new Fighter(player.Account?.LoginName ?? player.Name))
            && this._fighters.Count > 1
            && this._boss is { IsAlive: true } boss)
        {
            boss.Attributes.AddElement(new SimpleElement(this._lifePerPerson, AggregateType.AddRaw), Stats.MaximumHealth);
            boss.Health += this._lifePerPerson;
        }

        player.BoundMap = this.Map;
        await player.TeleportToMapAsync(this.Map, this.GetFreePoint(this._boss?.Position ?? this.Center, 8)).ConfigureAwait(false);
    }

    /// <summary>
    /// Moves the fight on: the players who left and the mechanic of the boss.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>A task.</returns>
    public async ValueTask TickAsync(DateTime utcNow)
    {
        foreach (var player in this._players.Keys)
        {
            if (HasLeft(player.CurrentMap, player.IsAlive, this.Map))
            {
                player.BoundMap = null;
                this._players.TryRemove(player, out _);
            }
        }

        if (this.IsOver)
        {
            return;
        }

        // Here and not at the death: this clock is also the one which ends the fight when the time ran out.
        if (this._isBeingBornAgain && utcNow >= this._bornAgainAt)
        {
            await this.BearAgainAsync().ConfigureAwait(false);
        }

        if (this._boss is null && this.BossComesLater)
        {
            await this.TickBeforeBossAsync(utcNow).ConfigureAwait(false);
        }

        if (this._boss is not { IsAlive: true } boss)
        {
            return;
        }

        await this.TickMechanicAsync(boss, utcNow).ConfigureAwait(false);
    }

    /// <summary>
    /// Ends a fight which nobody won.
    /// </summary>
    /// <returns>A task.</returns>
    public async ValueTask GiveUpAsync()
    {
        // Taking the reward flag here: after the time ran out, killing the boss gives no prizes anymore.
        if (this.IsOver || Interlocked.Exchange(ref this._isRewarded, 1) != 0)
        {
            return;
        }

        this.EndedAt = DateTime.UtcNow;
        if (this._boss is { IsAlive: true } boss)
        {
            await this.Map.RemoveAsync(boss).ConfigureAwait(false);
            boss.Dispose();
        }

        await this.OnFightOverAsync().ConfigureAwait(false);
        await this.TellAsync($"{this.Title} se retira.").ConfigureAwait(false);
    }

    /// <summary>
    /// Sends the players back and removes the copy of the map.
    /// </summary>
    /// <returns>A task.</returns>
    public async ValueTask CloseAsync()
    {
        foreach (var (player, origin) in this._players)
        {
            player.BoundMap = null;
            if (player.CurrentMap == this.Map)
            {
                var back = origin.Map.IsInstance ? await this.GameContext.GetMapAsync(origin.Map.MapId).ConfigureAwait(false) : origin.Map;
                if (back is not null)
                {
                    await player.TeleportToMapAsync(back, origin.Position).ConfigureAwait(false);
                }
            }
        }

        this._players.Clear();
        PvpMaps.TryRemove(this.Map, out _);
        await this.GameContext.RemoveInstanceMapAsync(this.Map).ConfigureAwait(false);
    }

    /// <summary>
    /// Runs the mechanic of the boss, once per second while the boss lives.
    /// </summary>
    /// <param name="boss">The boss.</param>
    /// <param name="utcNow">The current time.</param>
    /// <returns>A task.</returns>
    protected abstract ValueTask TickMechanicAsync(Monster boss, DateTime utcNow);

    /// <summary>
    /// Puts into the room what is there before the boss, when the boss comes later.
    /// </summary>
    /// <returns>A task.</returns>
    protected virtual ValueTask PrepareAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Runs the time before the boss, once per second.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>A task.</returns>
    protected virtual ValueTask TickBeforeBossAsync(DateTime utcNow) => ValueTask.CompletedTask;

    /// <summary>
    /// Brings in a boss which comes later, with the life for everybody who fought until now.
    /// </summary>
    /// <returns>A task.</returns>
    protected async ValueTask SpawnBossNowAsync()
    {
        if (this._boss is not null || this._definition is not { } definition)
        {
            return;
        }

        var life = (int)Math.Clamp((long)this._lifePerPerson * Math.Max(1, this._fighters.Count), 1, int.MaxValue);
        var boss = await this.SpawnMonsterAsync(definition, this.GetFreePoint(this.Center, 0), life, this.Rules.BossDamageFactor).ConfigureAwait(false);
        boss.Died += (_, _) => this.OnBossDied();
        this._boss = boss;
    }

    /// <summary>
    /// Called when a boss which comes back died for the first time.
    /// </summary>
    /// <returns>A task.</returns>
    protected virtual ValueTask OnFallAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Removes what the mechanic left on the ground, after the fight.
    /// </summary>
    /// <returns>A task.</returns>
    protected virtual ValueTask OnFightOverAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Gives the own prize of the boss.
    /// </summary>
    /// <param name="eligible">The fighters who get prizes, with their damage.</param>
    /// <param name="vault">The vault of the prizes.</param>
    protected abstract void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault);

    /// <summary>
    /// Gives the own prize of a boss which needs more than the vault; by default <see cref="GiveOwnPrizes"/>.
    /// </summary>
    /// <param name="eligible">The fighters who get prizes, with their damage.</param>
    /// <param name="vault">The vault of the prizes.</param>
    /// <returns>A task.</returns>
    protected virtual ValueTask GiveOwnPrizesAsync(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        this.GiveOwnPrizes(eligible, vault);
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Shows a golden message to the players of the room.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>A task.</returns>
    protected async ValueTask TellAsync(string message)
    {
        foreach (var player in this._players.Keys)
        {
            await player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(message, MessageType.GoldenCenter)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Gets the damage of a mechanic of the boss: a share of the life, less with the buff of the Hydra.
    /// </summary>
    /// <param name="player">The hit player.</param>
    /// <param name="lifeShare">The share of the maximum life.</param>
    /// <returns>The damage.</returns>
    protected uint GetMechanicDamage(Player player, double lifeShare)
        => player.Attributes is { } attributes
            ? (uint)(attributes[Stats.MaximumHealth] * lifeShare * MuNormalBossVault.Of(this.GameContext).GetDamageTakenFactor(player.Name))
            : 0;

    /// <summary>
    /// Spawns a helper of the boss: a monster of the level of the room, which leaves no drops and doesn't come back.
    /// The damage on it counts for the prizes like the damage on the boss.
    /// </summary>
    /// <param name="definition">The monster.</param>
    /// <param name="around">The point near which it appears.</param>
    /// <param name="lifeInMonsters">Its life, in monsters of the level of the room.</param>
    /// <param name="spread">How many tiles away from the point it may appear.</param>
    /// <param name="intelligence">Its behaviour, if it isn't the one of a normal monster.</param>
    /// <returns>The helper.</returns>
    private protected async ValueTask<Monster> SpawnHelperAsync(MonsterDefinition definition, Point around, double lifeInMonsters, int spread = 3, INpcIntelligence? intelligence = null)
    {
        var x = (byte)Math.Clamp(around.X + Rand.NextInt(-spread, spread + 1), 1, 254);
        var y = (byte)Math.Clamp(around.Y + Rand.NextInt(-spread, spread + 1), 1, 254);
        var level = this.Rules.GetBossLevel(this.Rank);
        var life = (int)Math.Max(1, MuNormalCombat.GetMonsterValues(this.Rules, level).Life * lifeInMonsters);
        return await this.SpawnMonsterAsync(definition, this.GetFreePoint(new Point(x, y), 0), life, 1, intelligence).ConfigureAwait(false);
    }

    private async ValueTask<Monster> SpawnMonsterAsync(MonsterDefinition definition, Point position, int life, double damageFactor, INpcIntelligence? intelligence = null)
    {
        var area = new MonsterSpawnArea
        {
            GameMap = this.Map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = position.X,
            X2 = position.X,
            Y1 = position.Y,
            Y2 = position.Y,
        };

        var monster = new Monster(area, definition, this.Map, NullDropGenerator.Instance, intelligence ?? new BasicMonsterIntelligence(), this.GameContext.PlugInManager, this.GameContext.PathFinderPool);
        monster.Initialize();

        var level = this.Rules.GetBossLevel(this.Rank);
        monster.Attributes.AddElement(new SimpleElement(level - monster.Attributes[Stats.Level], AggregateType.AddRaw), Stats.Level);
        monster.Attributes.AddElement(new SimpleElement(life - monster.Attributes[Stats.MaximumHealth], AggregateType.AddRaw), Stats.MaximumHealth);
        monster.Health = life;

        // It fights with the formulas of the MU normal game, with its own life.
        monster.MuNormalBossDamage = damageFactor;
        monster.HasMuNormalLife = true;

        monster.DamageReceived += (attacker, amount) =>
        {
            var player = attacker as Player ?? (attacker as Monster)?.SummonedBy;
            if (player is not null && this._fighters.TryGetValue(player.Name, out var fighter))
            {
                fighter.AddDamage(amount);
                this._lastHitter = player.Name;
            }
        };

        await this.Map.AddAsync(monster).ConfigureAwait(false);
        monster.OnSpawn();
        return monster;
    }

    private async ValueTask SpawnBossAsync(MonsterDefinition definition)
    {
        var values = MuNormalCombat.GetMonsterValues(this.Rules, this.Rules.GetBossLevel(this.Rank));
        this._lifePerPerson = (int)Math.Max(1, values.Life * this.Rules.BossLifeInMonsters);

        this._definition = definition;
        if (this.BossComesLater)
        {
            await this.PrepareAsync().ConfigureAwait(false);
            return;
        }

        // A harder hit than a monster of its level.
        var boss = await this.SpawnMonsterAsync(definition, this.GetFreePoint(this.Center, 0), this._lifePerPerson, this.Rules.BossDamageFactor).ConfigureAwait(false);
        boss.Died += (_, _) => this.OnBossDied();
        this._boss = boss;
    }

    private void OnBossDied()
    {
        if (this.CanBeBornAgain && !this.IsOver)
        {
            this._bornAgainAt = DateTime.UtcNow + RebirthDelay;
            this._isBeingBornAgain = true;
            _ = this.OnFallAsync().AsTask();
        }
        else
        {
            _ = this.RewardAsync();
        }
    }

    private async ValueTask BearAgainAsync()
    {
        this._isBeingBornAgain = false;
        if (this._definition is not { } definition)
        {
            return;
        }

        // Half of the life, also for who comes in from now on.
        var life = (int)Math.Clamp((long)this._lifePerPerson * Math.Max(1, this._fighters.Count) / 2, 1, int.MaxValue);
        this._lifePerPerson = Math.Max(1, this._lifePerPerson / 2);
        var boss = await this.SpawnMonsterAsync(definition, this.GetFreePoint(this.Center, 0), life, this.Rules.BossDamageFactor).ConfigureAwait(false);
        boss.Died += (_, _) => _ = this.RewardAsync();
        this._boss = boss;
    }

    private protected Point GetFreePoint(Point around, int distance)
    {
        bool IsFree(int x, int y) => x is > 0 and < 255 && y is > 0 and < 255
            && this.Map.Terrain.WalkMap[x, y] && !this.Map.Terrain.SafezoneMap[x, y];

        var centerX = around.X + distance;
        for (var radius = 0; radius < 60; radius++)
        {
            for (var x = centerX - radius; x <= centerX + radius; x++)
            {
                for (var y = around.Y - radius; y <= around.Y + radius; y++)
                {
                    if (IsFree(x, y))
                    {
                        return new Point((byte)x, (byte)y);
                    }
                }
            }
        }

        return around;
    }

    private async Task RewardAsync()
    {
        if (Interlocked.Exchange(ref this._isRewarded, 1) != 0)
        {
            return;
        }

        try
        {
            this.EndedAt = DateTime.UtcNow;
            await this.OnFightOverAsync().ConfigureAwait(false);

            var total = this._fighters.Values.Sum(f => f.Damage);
            var eligible = this._fighters
                .Where(f => f.Value.Damage > 0 && f.Value.Damage >= total * 0.02)
                .GroupBy(f => f.Value.Account)
                .Select(g => g.OrderByDescending(f => f.Value.Damage).First())
                .Select(f => (Fighter: (Name: f.Key, f.Value.Account), f.Value.Damage))
                .ToList();
            await this.TellAsync($"\u00a1{this.Title} ha ca\u00eddo! Premios para {eligible.Count}: escribe /baul.").ConfigureAwait(false);
            if (eligible.Count == 0)
            {
                return;
            }

            var vault = MuNormalBossVault.Of(this.GameContext);

            // Where the players fight each other the prize is shared by 60/20/10/10; elsewhere by damage and the same zen for all.
            var shares = this.IsPvp ? this.GetPvpShares(eligible) : eligible.Select(e => 1.0 / eligible.Count).ToList();
            var raffle = eligible.Select((e, i) => (e.Fighter, Damage: this.IsPvp ? shares[i] : e.Damage)).ToList();
            (byte Group, short Number)[] jewels = [(14, 13), (14, 14), (12, 15)];
            for (var i = 0; i < MuNormalBossSchedule.GetJewelPot(this.Rank); i++)
            {
                var winner = MuNormalBossSchedule.Raffle(raffle, Rand.NextInt(0, 10000) / 10000.0);
                var (group, number) = jewels[Rand.NextInt(0, jewels.Length)];
                vault.Add(winner.Account, new(group, number, 0));
            }

            await this.GiveOwnPrizesAsync(eligible, vault).ConfigureAwait(false);
            for (var i = 0; i < eligible.Count; i++)
            {
                if (this.GameContext.GetPlayerByCharacterName(eligible[i].Fighter.Name) is { } player)
                {
                    // The zen of everyone together stays the same; in PvP each one gets his share of it.
                    await this.PayAsync(player, this.IsPvp ? shares[i] * eligible.Count : 1.0).ConfigureAwait(false);
                }
            }

            MuNormalJournal.Write(this.GameContext, "boss", new { boss = (int)this.MonsterNumber, rank = this.Rank, fighters = eligible.Count });
        }
        catch (Exception ex)
        {
            this._players.Keys.FirstOrDefault()?.Logger.LogError(ex, "The prizes of the boss room of rank {rank} failed.", this.Rank);
        }
    }

    private IReadOnlyList<double> GetPvpShares(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible)
    {
        var parties = eligible
            .Select(e => (object?)this.GameContext.GetPlayerByCharacterName(e.Fighter.Name)?.Party)
            .ToList();
        var lastHit = eligible.ToList().FindIndex(e => e.Fighter.Name == this._lastHitter);
        return MuNormalPvpShares.Calculate(eligible.Select(e => e.Damage).ToList(), parties, lastHit);
    }

    private async ValueTask PayAsync(Player player, double zenFactor)
    {
        if (this._boss is not { } boss)
        {
            return;
        }

        // Experience and zen like half an hour of hunting at the level of the room.
        await player.AddExperienceOfKillsAsync(boss, this.Rules.BossRewardKills).ConfigureAwait(false);
        var zen = (long)((long)(this.Rules.GetMoneyDrop(this.Rules.GetBossLevel(this.Rank)) ?? 0) * this.Rules.BossRewardKills / 2 * zenFactor);
        _ = MoneyDistribution.TryPay(player, (uint)Math.Min(zen, int.MaxValue));
    }

    private sealed record Return(GameMap Map, Point Position);

    private sealed class Fighter
    {
        private long _damage;

        public Fighter(string account) => this.Account = account;

        public string Account { get; }

        public double Damage => Interlocked.Read(ref this._damage);

        public void AddDamage(uint amount) => Interlocked.Add(ref this._damage, amount);
    }
}
