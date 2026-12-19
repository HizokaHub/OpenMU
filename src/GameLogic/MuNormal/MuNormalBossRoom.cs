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
/// One room of the Ice Queen: a copy of Devias without monsters, the boss, its fighters and its ice rings.
/// </summary>
public sealed class MuNormalBossRoom
{
    /// <summary>
    /// The map of the Ice Queen.
    /// </summary>
    public const ushort Devias = 2;

    /// <summary>
    /// The monster number of the Ice Queen.
    /// </summary>
    public const short IceQueen = 25;

    private const int IceStorm = 39;

    private const int NearRing = 3;

    private const int FarRing = 7;

    private static readonly TimeSpan RingInterval = TimeSpan.FromSeconds(9);

    private static readonly TimeSpan RingWarning = TimeSpan.FromSeconds(3);

    private readonly IGameContext _gameContext;

    private readonly MuNormalConfiguration _rules;

    private readonly ConcurrentDictionary<Player, Return> _players = new();

    private readonly ConcurrentDictionary<string, Fighter> _fighters = new();

    private Monster? _boss;

    private int _lifePerPerson;

    private DateTime _nextRing;

    private DateTime? _ringHits;

    private bool _ringIsNear;

    private int _isRewarded;

    private MuNormalBossRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
    {
        this._gameContext = gameContext;
        this._rules = rules;
        this.Map = map;
        this.Rank = rank;
    }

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
    public bool HasSpace => this._fighters.Count < this._rules.BossRoomSize && !this.IsOver;

    /// <summary>
    /// Gets the moment at which the fight ended.
    /// </summary>
    public DateTime? EndedAt { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the fight ended.
    /// </summary>
    public bool IsOver => this.EndedAt is not null;

    /// <summary>
    /// Creates a room with its boss.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="rank">The rank.</param>
    /// <returns>The room, or <c>null</c> if it couldn't be created.</returns>
    public static async ValueTask<MuNormalBossRoom?> CreateAsync(IGameContext gameContext, MuNormalConfiguration rules, int rank)
    {
        var definition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == IceQueen);
        if (definition is null || await gameContext.CreateInstanceMapAsync(Devias, true).ConfigureAwait(false) is not { } map)
        {
            return null;
        }

        var room = new MuNormalBossRoom(gameContext, rules, map, rank);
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
    /// Brings a player into the room. The boss gets more life for each new fighter.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public async ValueTask EnterAsync(Player player)
    {
        if (this._boss is not { } boss || player.CurrentMap is not { } current || current == this.Map)
        {
            return;
        }

        this._players[player] = new Return(current, player.Position);
        if (this._fighters.TryAdd(player.Name, new Fighter(player.Account?.LoginName ?? player.Name))
            && this._fighters.Count > 1
            && boss.IsAlive)
        {
            boss.Attributes.AddElement(new SimpleElement(this._lifePerPerson, AggregateType.AddRaw), Stats.MaximumHealth);
            boss.Health += this._lifePerPerson;
        }

        player.BoundMap = this.Map;
        await player.TeleportToMapAsync(this.Map, this.GetFreePoint(boss.Position, 8)).ConfigureAwait(false);
    }

    /// <summary>
    /// Moves the fight on: the ice rings and the players who left.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>A task.</returns>
    public async ValueTask TickAsync(DateTime utcNow)
    {
        foreach (var player in this._players.Keys)
        {
            // A dead player returns to the normal Devias; with /jefe he comes back.
            if (!player.IsAlive || (player.CurrentMap is { } map && map != this.Map))
            {
                player.BoundMap = null;
                this._players.TryRemove(player, out _);
            }
        }

        if (this.IsOver || this._boss is not { IsAlive: true } boss)
        {
            return;
        }

        if (this._ringHits is { } hits)
        {
            if (utcNow >= hits)
            {
                this._ringHits = null;
                await this.HitRingAsync(boss).ConfigureAwait(false);
            }
        }
        else if (utcNow >= this._nextRing && !this._players.IsEmpty)
        {
            this._nextRing = utcNow + RingInterval;
            this._ringHits = utcNow + RingWarning;
            this._ringIsNear = Rand.NextRandomBool();
            var warning = this._ringIsNear ? "\u00a1Anillo de hielo CERCA: al\u00e9jate de la Reina!" : "\u00a1Anillo de hielo LEJOS: ac\u00e9rcate a la Reina!";
            await this.TellAsync(warning).ConfigureAwait(false);
        }
        else
        {
            // waiting for the next ring
        }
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

        await this.TellAsync("La Reina de Hielo se retira.").ConfigureAwait(false);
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
                var back = origin.Map.IsInstance ? await this._gameContext.GetMapAsync(Devias).ConfigureAwait(false) : origin.Map;
                if (back is not null)
                {
                    await player.TeleportToMapAsync(back, origin.Position).ConfigureAwait(false);
                }
            }
        }

        this._players.Clear();
        await this._gameContext.RemoveInstanceMapAsync(this.Map).ConfigureAwait(false);
    }

    private async ValueTask SpawnBossAsync(MonsterDefinition definition)
    {
        var level = this._rules.GetBossLevel(this.Rank);
        var center = this.GetFreePoint(new Point((byte)this._rules.IceQueenRoomX, (byte)this._rules.IceQueenRoomY), 0);
        var area = new MonsterSpawnArea
        {
            GameMap = this.Map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = center.X,
            X2 = center.X,
            Y1 = center.Y,
            Y2 = center.Y,
        };

        var boss = new Monster(area, definition, this.Map, NullDropGenerator.Instance, new BasicMonsterIntelligence(), this._gameContext.PlugInManager, this._gameContext.PathFinderPool);
        boss.Initialize();

        var values = MuNormalCombat.GetMonsterValues(this._rules, level);
        this._lifePerPerson = (int)Math.Max(1, values.Life * this._rules.BossLifeInMonsters);
        boss.Attributes.AddElement(new SimpleElement(level - boss.Attributes[Stats.Level], AggregateType.AddRaw), Stats.Level);
        boss.Attributes.AddElement(new SimpleElement(this._lifePerPerson - boss.Attributes[Stats.MaximumHealth], AggregateType.AddRaw), Stats.MaximumHealth);
        boss.Health = this._lifePerPerson;

        // It fights with the formulas of the MU normal game, with its own life and a harder hit.
        boss.MuNormalBossDamage = this._rules.BossDamageFactor;
        boss.HasMuNormalLife = true;

        boss.DamageReceived += (attacker, amount) =>
        {
            var player = attacker as Player ?? (attacker as Monster)?.SummonedBy;
            if (player is not null && this._fighters.TryGetValue(player.Name, out var fighter))
            {
                fighter.AddDamage(amount);
            }
        };
        boss.Died += (_, _) => _ = this.RewardAsync();

        await this.Map.AddAsync(boss).ConfigureAwait(false);
        boss.OnSpawn();
        this._boss = boss;
        this._nextRing = DateTime.UtcNow + RingInterval;
    }

    private Point GetFreePoint(Point around, int distance)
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

    private async ValueTask HitRingAsync(Monster boss)
    {
        var skill = this._gameContext.Configuration.Skills.FirstOrDefault(s => s.Number == IceStorm);
        foreach (var player in this._players.Keys)
        {
            var distance = player.GetDistanceTo(boss.Position);
            var isHit = this._ringIsNear ? distance <= NearRing : distance > NearRing && distance <= FarRing;
            if (player.CurrentMap != this.Map || !player.IsAlive || !isHit || player.Attributes is not { } attributes)
            {
                continue;
            }

            if (skill is not null)
            {
                await player.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowSkillAnimationAsync(boss, player, skill, true), true).ConfigureAwait(false);
            }

            var damage = (uint)(attributes[Stats.MaximumHealth] * this._rules.BossRingLifeShare);
            await player.ApplyBleedingDamageAsync(boss, damage).ConfigureAwait(false);
        }
    }

    private async ValueTask TellAsync(string message)
    {
        foreach (var player in this._players.Keys)
        {
            await player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(message, MessageType.GoldenCenter)).ConfigureAwait(false);
        }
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

            var total = this._fighters.Values.Sum(f => f.Damage);
            var eligible = this._fighters
                .Where(f => f.Value.Damage > 0 && f.Value.Damage >= total * 0.02)
                .GroupBy(f => f.Value.Account)
                .Select(g => g.OrderByDescending(f => f.Value.Damage).First())
                .Select(f => (Fighter: (Name: f.Key, f.Value.Account), f.Value.Damage))
                .ToList();
            await this.TellAsync($"\u00a1La Reina de Hielo ha ca\u00eddo! Premios para {eligible.Count}: escribe /baul.").ConfigureAwait(false);
            if (eligible.Count == 0)
            {
                return;
            }

            var vault = MuNormalBossVault.Of(this._gameContext);
            (byte Group, short Number)[] jewels = [(14, 13), (14, 14), (12, 15)];
            for (var i = 0; i < MuNormalBossSchedule.GetJewelPot(this.Rank); i++)
            {
                var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
                var (group, number) = jewels[Rand.NextInt(0, jewels.Length)];
                vault.Add(winner.Account, new(group, number, 0));
            }

            short[] pets = [0, 1, 64, 65, 80, 106, 123];
            var petWinner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
            vault.Add(petWinner.Account, new(13, pets[Rand.NextInt(0, pets.Length)], 24));

            foreach (var (fighter, _) in eligible)
            {
                vault.SetExperienceBuff(fighter.Name, 30 * 60);
                if (this._gameContext.GetPlayerByCharacterName(fighter.Name) is { } player)
                {
                    await this.PayAsync(player).ConfigureAwait(false);
                }
            }

            MuNormalJournal.Write(this._gameContext, "boss", new { boss = IceQueen, rank = this.Rank, fighters = eligible.Count });
        }
        catch (Exception ex)
        {
            this._players.Keys.FirstOrDefault()?.Logger.LogError(ex, "The prizes of the boss room of rank {rank} failed.", this.Rank);
        }
    }

    private async ValueTask PayAsync(Player player)
    {
        if (this._boss is not { } boss)
        {
            return;
        }

        // Experience and zen like half an hour of hunting at the level of the room.
        await player.AddExperienceOfKillsAsync(boss, this._rules.BossRewardKills).ConfigureAwait(false);
        var zen = (long)(this._rules.GetMoneyDrop(this._rules.GetBossLevel(this.Rank)) ?? 0) * this._rules.BossRewardKills / 2;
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
