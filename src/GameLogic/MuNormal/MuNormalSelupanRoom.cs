// <copyright file="MuNormalSelupanRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.GameLogic.Views.Moba;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of Selupan: a copy of his nest in Raklion with its event. The fighters break the spider eggs, out of
/// which spiders come; when all eggs are broken, Selupan appears. He uses his skills and calls spiders. On top of
/// that, above two thirds of his life he leaves poison pools, below that he lays eggs which have to be broken in
/// time, and in the last third both. His own prize is one protective amulet.
/// </summary>
public sealed class MuNormalSelupanRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 7;

    /// <summary>
    /// The map of the nest of Selupan.
    /// </summary>
    public const ushort MapNumber = 58;

    /// <summary>
    /// The monster number of Selupan.
    /// </summary>
    public const short Monster = 459;

    /// <summary>
    /// The monster number of the spiders, the Coolutin.
    /// </summary>
    public const short Spider = 457;

    /// <summary>
    /// The most living spiders which his call brings up.
    /// </summary>
    public const int MaximumCalledSpiders = 16;

    // The skills of Selupan which the client knows (ATMON_SKILL_SERUFAN_*).
    private const int SkillCoolStorm = 35;
    private const int SkillCoolShock = 36;
    private const int SkillFalling = 37;
    private const int SkillSummon = 38;
    private const int SkillHeal = 39;
    private const int SkillFreeze = 40;
    private const int SkillTeleport = 41;
    private const int SkillSuperman = 42;

    private const int Reach = 15;

    private const float SupermanFactor = 1.5f;

    /// <summary>
    /// The eggs of the nest, as they stand in the map: column, row and kind (460 to 462).
    /// </summary>
    private static readonly (byte X, byte Y, short Number)[] Nest =
    [
        (141, 27, 460), (141, 28, 461), (142, 28, 462), (146, 34, 460), (147, 34, 462),
        (146, 33, 461), (152, 31, 460), (152, 30, 460), (151, 30, 461), (146, 29, 462),
        (146, 30, 462), (147, 29, 461), (145, 24, 460), (144, 24, 460), (144, 25, 461),
    ];

    private readonly List<NPC.Monster> _nestEggs = new();

    private readonly List<NPC.Monster> _laidEggs = new();

    private readonly List<NPC.Monster> _spiders = new();

    private readonly MuNormalPoisonPools _pools = new();

    private readonly Dictionary<int, DateTime> _readyAt = new();

    private DateTime _nextCast;

    private DateTime _nextPools;

    private DateTime _nextEggs;

    private DateTime? _eggsHatchAt;

    private DateTime? _supermanEndsAt;

    private bool _wasEnraged;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalSelupanRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalSelupanRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.SelupanRoomX, (byte)this.Rules.SelupanRoomY);

    /// <inheritdoc />
    protected override bool BossComesLater => true;

    /// <summary>
    /// Gets the number of spiders which come out of an egg: one (45 %), two (35 %) or three (20 %).
    /// </summary>
    /// <param name="roll">A random number from 0 to 1.</param>
    /// <returns>The number of spiders.</returns>
    public static int SpidersFor(double roll) => roll < 0.45 ? 1 : roll < 0.80 ? 2 : 3;

    /// <summary>
    /// Says whether he leaves poison pools and whether he lays eggs, at a share of his life.
    /// </summary>
    /// <param name="lifeShare">The share of life he has left.</param>
    /// <returns>Both answers.</returns>
    public static (bool Pools, bool Eggs) GetPhase(double lifeShare)
        => (lifeShare > 2.0 / 3 || lifeShare <= 1.0 / 3, lifeShare <= 2.0 / 3);

    /// <inheritdoc />
    protected override async ValueTask PrepareAsync()
    {
        foreach (var (x, y, number) in Nest)
        {
            await this.LayEggAsync(this._nestEggs, number, new Point(x, y)).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override async ValueTask TickBeforeBossAsync(DateTime utcNow)
    {
        foreach (var egg in this._nestEggs.Where(e => !e.IsAlive).ToList())
        {
            this._nestEggs.Remove(egg);
            await this.HatchAsync(egg.Position, SpidersFor(Rand.NextInt(0, 100) / 100.0)).ConfigureAwait(false);
        }

        if (this._nestEggs.Count > 0 || !this.Players.Any())
        {
            return;
        }

        await this.SpawnBossNowAsync().ConfigureAwait(false);
        this._nextCast = utcNow + TimeSpan.FromSeconds(3);
        this._nextPools = utcNow + TimeSpan.FromSeconds(5);
        await this.GameContext.SendGlobalMessageAsync("\u00a1Selupan apareci\u00f3 en su nido!", MessageType.GoldenCenter).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        var lifeShare = boss.Health / (double)boss.Attributes[Stats.MaximumHealth];
        this._spiders.RemoveAll(s => !s.IsAlive);

        if (this._supermanEndsAt is { } end && utcNow >= end)
        {
            this._supermanEndsAt = null;
            boss.MuNormalBossDamage /= SupermanFactor;
        }

        if (fighters.Count > 0)
        {
            var (pools, eggs) = GetPhase(lifeShare);
            if (pools && utcNow >= this._nextPools)
            {
                this._nextPools = utcNow + TimeSpan.FromSeconds(7);
                foreach (var target in fighters.OrderBy(_ => Rand.NextInt(0, 1000)).Take(3))
                {
                    this._pools.Add(target.Position, utcNow);
                }
            }

            if (eggs && utcNow >= this._nextEggs)
            {
                await this.LayTimedEggsAsync(boss, utcNow).ConfigureAwait(false);
            }

            if (utcNow >= this._nextCast && await this.CastAsync(boss, fighters, lifeShare, utcNow).ConfigureAwait(false))
            {
                this._nextCast = utcNow + TimeSpan.FromSeconds(3);
            }
        }

        if (this._eggsHatchAt is { } hatch && utcNow >= hatch)
        {
            this._eggsHatchAt = null;
            foreach (var egg in this._laidEggs.Where(e => e.IsAlive).ToList())
            {
                await this.RemoveAsync(egg).ConfigureAwait(false);
                await this.HatchAsync(egg.Position, 2).ConfigureAwait(false);
            }

            this._laidEggs.Clear();
        }

        foreach (var player in fighters.Where(p => this._pools.IsPoisoned(p.Position, utcNow)))
        {
            await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossPoisonLifeShare)).ConfigureAwait(false);
        }

        await this.ShowPoolsAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._pools.Clear();
        await this.ShowPoolsAsync(DateTime.UtcNow).ConfigureAwait(false);
        foreach (var monster in this._nestEggs.Concat(this._laidEggs).Concat(this._spiders).Where(m => m.IsAlive).ToList())
        {
            await this.RemoveAsync(monster).ConfigureAwait(false);
        }

        this._nestEggs.Clear();
        this._laidEggs.Clear();
        this._spiders.Clear();
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(winner.Account, new(MuNormalTalisman.Group, MuNormalTalisman.Number, 0, MuNormalAmulet.Level));
        _ = this.GameContext.SendGlobalMessageAsync("\u00a1Selupan ha ca\u00eddo!", MessageType.GoldenCenter).AsTask();
    }

    private static ValueTask ShowSkillAsync(NPC.Monster boss, IAttackable target, int skill)
        => boss.ForEachWorldObserverAsync<IMobaMonsterSkillPlugIn>(p => p.ShowMonsterSkillAsync(boss, target, skill), true);

    /// <summary>
    /// Casts the first skill which is ready, the rarest ones first.
    /// </summary>
    private async ValueTask<bool> CastAsync(NPC.Monster boss, List<Player> fighters, double lifeShare, DateTime utcNow)
    {
        bool Ready(int skill, int cooldown)
        {
            if (this._readyAt.TryGetValue(skill, out var at) && utcNow < at)
            {
                return false;
            }

            this._readyAt[skill] = utcNow + TimeSpan.FromSeconds(cooldown);
            return true;
        }

        var near = fighters.Where(p => boss.Position.EuclideanDistanceTo(p.Position) <= Reach).ToList();
        var target = near.Count > 0 ? near[Rand.NextInt(0, near.Count)] : fighters[Rand.NextInt(0, fighters.Count)];
        if (near.Count == 0)
        {
            if (!Ready(SkillTeleport, 8))
            {
                return false;
            }

            await ShowSkillAsync(boss, target, SkillTeleport).ConfigureAwait(false);
            await boss.MoveAsync(this.GetFreePoint(target.Position, 0)).ConfigureAwait(false);
        }
        else if (lifeShare < 0.3 && !this._wasEnraged)
        {
            this._wasEnraged = true;
            this._supermanEndsAt = utcNow + TimeSpan.FromSeconds(15);
            boss.MuNormalBossDamage *= SupermanFactor;
            await ShowSkillAsync(boss, target, SkillSuperman).ConfigureAwait(false);
            await this.TellAsync("\u00a1Selupan enfurece!").ConfigureAwait(false);
        }
        else if (lifeShare < 0.5 && Ready(SkillHeal, 25))
        {
            var maximum = (int)boss.Attributes[Stats.MaximumHealth];
            boss.Health = Math.Min(maximum, boss.Health + (maximum / 20));
            await ShowSkillAsync(boss, target, SkillHeal).ConfigureAwait(false);
        }
        else if (lifeShare < 0.75 && this._spiders.Count < MaximumCalledSpiders && Ready(SkillSummon, 25))
        {
            await ShowSkillAsync(boss, target, SkillSummon).ConfigureAwait(false);
            await this.HatchAsync(boss.Position, Math.Min(4 + fighters.Count, MaximumCalledSpiders - this._spiders.Count)).ConfigureAwait(false);
            await this.TellAsync("\u00a1Selupan llama a sus ara\u00f1as!").ConfigureAwait(false);
        }
        else if (lifeShare < 0.85 && Ready(SkillFalling, 20))
        {
            await ShowSkillAsync(boss, target, SkillFalling).ConfigureAwait(false);
            await boss.MoveAsync(this.GetFreePoint(target.Position, 0)).ConfigureAwait(false);
            await this.HitAroundAsync(boss, fighters, boss.Position, 3, 0.25, TimeSpan.Zero).ConfigureAwait(false);
        }
        else if (lifeShare < 0.65 && Ready(SkillFreeze, 15))
        {
            await ShowSkillAsync(boss, target, SkillFreeze).ConfigureAwait(false);
            await MobaCc.StunAsync(target, target, TimeSpan.FromSeconds(2.5)).ConfigureAwait(false);
        }
        else if (Ready(SkillCoolShock, 12))
        {
            await ShowSkillAsync(boss, target, SkillCoolShock).ConfigureAwait(false);
            await this.HitAroundAsync(boss, fighters, boss.Position, 5, 0.15, TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        }
        else if (Ready(SkillCoolStorm, 9))
        {
            await ShowSkillAsync(boss, target, SkillCoolStorm).ConfigureAwait(false);
            await this.HitAroundAsync(boss, fighters, target.Position, 3, 0.2, TimeSpan.Zero).ConfigureAwait(false);
        }
        else
        {
            return false;
        }

        return true;
    }

    private async ValueTask HitAroundAsync(NPC.Monster boss, List<Player> fighters, Point center, int range, double lifeShare, TimeSpan stun)
    {
        foreach (var player in fighters.Where(p => center.EuclideanDistanceTo(p.Position) <= range))
        {
            await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, lifeShare)).ConfigureAwait(false);
            if (stun > TimeSpan.Zero && player.IsAlive)
            {
                await MobaCc.StunAsync(player, player, stun).ConfigureAwait(false);
            }
        }
    }

    private async ValueTask LayTimedEggsAsync(NPC.Monster boss, DateTime utcNow)
    {
        this._nextEggs = utcNow + TimeSpan.FromSeconds(20);
        this._eggsHatchAt = utcNow + TimeSpan.FromSeconds(12);
        (int X, int Y)[] offsets = [(-4, 0), (4, 0), (0, -4), (0, 4)];
        foreach (var (x, y) in offsets)
        {
            var spot = new Point((byte)Math.Clamp(boss.Position.X + x, 1, 254), (byte)Math.Clamp(boss.Position.Y + y, 1, 254));
            await this.LayEggAsync(this._laidEggs, (short)(460 + Rand.NextInt(0, 3)), spot).ConfigureAwait(false);
        }

        if (!this._isExplained)
        {
            this._isExplained = true;
            await this.TellAsync("\u00a1Selupan pone huevos! R\u00f3mpelos antes de que salgan las ara\u00f1as.").ConfigureAwait(false);
        }
    }

    private async ValueTask LayEggAsync(List<NPC.Monster> eggs, short number, Point spot)
    {
        if (this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == number) is { } definition)
        {
            eggs.Add(await this.SpawnHelperAsync(definition, spot, this.Rules.SelupanEggLifeInMonsters, 0, new NullMonsterIntelligence()).ConfigureAwait(false));
        }
    }

    private async ValueTask HatchAsync(Point around, int count)
    {
        if (this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == Spider) is not { } definition)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            this._spiders.Add(await this.SpawnHelperAsync(definition, around, 1).ConfigureAwait(false));
        }
    }

    private async ValueTask RemoveAsync(NPC.Monster monster)
    {
        await this.Map.RemoveAsync(monster).ConfigureAwait(false);
        monster.Dispose();
    }

    private async ValueTask ShowPoolsAsync(DateTime utcNow)
    {
        var pools = this._pools.Show(utcNow);
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(pools)).ConfigureAwait(false);
        }
    }
}
