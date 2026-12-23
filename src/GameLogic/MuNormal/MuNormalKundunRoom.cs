// <copyright file="MuNormalKundunRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of Kundun: a copy of Kalima 7 in which the fighters can also attack each other. He fights in four phases
/// with what the other bosses showed before: ice rings; fire and bursts; protectors and helpers; and charges,
/// after which he is born again once. His own prize is a blessing for the whole server.
/// </summary>
public sealed class MuNormalKundunRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 10;

    /// <summary>
    /// The map of Kundun, Kalima 7.
    /// </summary>
    public const ushort MapNumber = 36;

    /// <summary>
    /// The monster number of Kundun.
    /// </summary>
    public const short Monster = 275;

    /// <summary>
    /// The factor of his blessing on the experience and on the chance of the drops.
    /// </summary>
    public const double BlessingFactor = 1.2;

    private const int IceStorm = 39;

    private const int BurstCount = 3; // With the fire, more lines wouldn't fit into one packet.

    private const int CornerDistance = 5;

    private static readonly TimeSpan RingInterval = TimeSpan.FromSeconds(9);

    private static readonly TimeSpan RingWarning = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan RingFlash = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan FireInterval = TimeSpan.FromSeconds(8);

    private static readonly TimeSpan BurstInterval = TimeSpan.FromSeconds(7);

    private static readonly TimeSpan ChargeInterval = TimeSpan.FromSeconds(8);

    private static readonly TimeSpan RevivalTime = TimeSpan.FromSeconds(40);

    private static readonly (int X, int Y)[] Corners = [(-1, -1), (-1, 1), (1, -1), (1, 1)];

    private readonly MuNormalFirePatches _fire = new();

    private readonly MuNormalBurstLines _bursts = new();

    private readonly MuNormalBurstLines _charge = new();

    private readonly NPC.Monster?[] _protectors = new NPC.Monster?[Corners.Length];

    private readonly DateTime?[] _revivesAt = new DateTime?[Corners.Length];

    private readonly List<NPC.Monster> _helpers = new();

    private int _phase;

    private DateTime _nextRing;

    private DateTime? _ringHits;

    private DateTime _ringFlashEnds;

    private bool _ringIsNear;

    private Point _ringCenter;

    private DateTime _nextFire;

    private DateTime _nextBurst;

    private DateTime _nextCharge;

    private Point _destination;

    private Point _corners;

    private bool _areMarksShown;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalKundunRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalKundunRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.KundunRoomX, (byte)this.Rules.KundunRoomY);

    /// <inheritdoc />
    protected override bool IsPvp => true;

    /// <inheritdoc />
    protected override bool CanBeBornAgain => true;

    /// <summary>
    /// Gets the phase of the fight. It never goes back, also when his life rises.
    /// </summary>
    /// <param name="lifeShare">The share of his life.</param>
    /// <param name="current">The phase until now.</param>
    /// <returns>The phase, from 1 to 4.</returns>
    public static int GetPhase(double lifeShare, int current)
        => Math.Max(current, lifeShare > 0.75 ? 1 : lifeShare > 0.5 ? 2 : lifeShare > 0.25 ? 3 : 4);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        if (fighters.Count == 0 && this._phase == 0)
        {
            return;
        }

        // Every second, so who just came in and the boss born again have the name too.
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowKundunPlugIn>(p => p.ShowKundunAsync(boss.Id)).ConfigureAwait(false);
        }

        var phase = GetPhase(boss.Health / (double)boss.Attributes[Stats.MaximumHealth], this._phase);
        if (phase != this._phase)
        {
            await this.BeginPhaseAsync(boss, phase, fighters.Count, utcNow).ConfigureAwait(false);
        }

        switch (this._phase)
        {
            case 1:
                await this.TickRingAsync(boss, fighters, utcNow).ConfigureAwait(false);
                break;
            case 2:
                await this.TickFireAndBurstsAsync(boss, fighters, utcNow).ConfigureAwait(false);
                break;
            case 3:
                await this.TickProtectorsAsync(boss, utcNow).ConfigureAwait(false);
                break;
            default:
                await this.TickChargeAsync(boss, fighters, utcNow).ConfigureAwait(false);
                break;
        }

        await this.ShowMarksAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFallAsync()
    {
        // Who comes back is in the last phase, however fast he fell.
        this._phase = 4;
        this._nextCharge = DateTime.UtcNow + ChargeInterval;
        await this.ClearAsync().ConfigureAwait(false);
        await this.TellAsync("\u00a1Kundun cae, pero va a renacer!").ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync() => await this.ClearAsync().ConfigureAwait(false);

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        // The blessing is for the whole server and names the winners, see GiveOwnPrizesAsync.
    }

    /// <inheritdoc />
    protected override async ValueTask GiveOwnPrizesAsync(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var winner = MuNormalGuildBlessing.GetWinner(eligible
            .Select(e => (e.Fighter.Name, Player: this.GameContext.GetPlayerByCharacterName(e.Fighter.Name), e.Damage))
            .Select(f => (f.Name, GuildId: f.Player?.GuildStatus?.GuildId, Party: (object?)f.Player?.Party, f.Damage))
            .ToList());
        var side = winner.GuildId is not null ? $"{winner.Name} y su gremio" : winner.Party is not null ? $"{winner.Name} y su grupo" : winner.Name;
        var minutes = (int)Math.Ceiling(vault.AddServerBlessing(DateTime.UtcNow).TotalMinutes);
        var defeated = winner.GuildId is not null || winner.Party is not null ? "derrotaron" : "derrot\u00f3";
        await this.GameContext.SendGlobalMessageAsync($"\u00a1{side} {defeated} a Kundun! EXP y drop +20 % para todos por {minutes} minutos.", MessageType.GoldenCenter).ConfigureAwait(false);
    }

    private async ValueTask BeginPhaseAsync(NPC.Monster boss, int phase, int fighters, DateTime utcNow)
    {
        await this.ClearAsync().ConfigureAwait(false);
        boss.DamageTakenShare = 1;
        this._phase = phase;
        this._nextRing = utcNow + RingInterval;
        this._nextFire = utcNow + FireInterval;
        this._nextBurst = utcNow + BurstInterval;
        this._nextCharge = utcNow + ChargeInterval;
        if (phase == 3)
        {
            this._corners = boss.Position;
            Array.Clear(this._revivesAt);
            await this.CallHelpersAsync(boss, fighters).ConfigureAwait(false);
        }

        var message = phase switch
        {
            1 => "Fase 1: \u00a1anillos de hielo! Mira si marca cerca o lejos.",
            2 => "Fase 2: \u00a1fuego y r\u00e1fagas! Sal de las marcas.",
            3 => "Fase 3: \u00a1protectores! Cada uno vivo le quita 20 % del da\u00f1o a Kundun.",
            _ => "Fase 4: \u00a1Kundun embiste! Sal de la l\u00ednea marcada.",
        };
        await this.TellAsync(message).ConfigureAwait(false);
    }

    private async ValueTask TickRingAsync(NPC.Monster boss, IReadOnlyList<Player> fighters, DateTime utcNow)
    {
        if (this._ringHits is { } hits)
        {
            if (utcNow < hits)
            {
                return;
            }

            this._ringHits = null;
            this._ringFlashEnds = utcNow + RingFlash;
            var skill = this.GameContext.Configuration.Skills.FirstOrDefault(s => s.Number == IceStorm);
            foreach (var player in fighters.Where(p => MuNormalIceRing.IsHit(p.GetDistanceTo(this._ringCenter), this._ringIsNear)))
            {
                if (skill is not null)
                {
                    await player.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowSkillAnimationAsync(boss, player, skill, true), true).ConfigureAwait(false);
                }

                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossRingLifeShare)).ConfigureAwait(false);
            }
        }
        else if (utcNow >= this._nextRing && fighters.Count > 0)
        {
            this._nextRing = utcNow + RingInterval;
            this._ringHits = utcNow + RingWarning;
            this._ringIsNear = Rand.NextRandomBool();
            this._ringCenter = boss.Position;
            var warning = this._ringIsNear ? "\u00a1Anillo de hielo CERCA: al\u00e9jate de Kundun!" : "\u00a1Anillo de hielo LEJOS: ac\u00e9rcate a Kundun!";
            await this.TellAsync(warning).ConfigureAwait(false);
        }
        else
        {
            // waiting for the next ring
        }
    }

    private async ValueTask TickFireAndBurstsAsync(NPC.Monster boss, IReadOnlyList<Player> fighters, DateTime utcNow)
    {
        if (utcNow >= this._nextFire && fighters.Count > 0)
        {
            this._nextFire = utcNow + FireInterval;
            var wanted = 1 + ((fighters.Count - 1) / 3);
            foreach (var target in fighters.OrderBy(_ => Rand.NextInt(0, 1000)))
            {
                if (wanted > 0 && this._fire.TryAdd(target.Position, utcNow, this.Rules.BossFirePatches))
                {
                    wanted--;
                }
            }
        }

        if (this._bursts.TryHit(utcNow) is { } hit)
        {
            foreach (var player in fighters.Where(p => hit.Contains(p.Position)))
            {
                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossBurstLifeShare)).ConfigureAwait(false);
            }
        }

        if (utcNow >= this._nextBurst && fighters.Count > 0)
        {
            this._nextBurst = utcNow + BurstInterval;
            var targets = fighters.OrderBy(_ => Rand.NextInt(0, 1000)).Select(p => p.Position);
            var start = Rand.NextInt(0, 360) * Math.PI / 180;
            this._bursts.Mark(boss.Position, MuNormalBurstLines.GetAngles(boss.Position, targets, BurstCount, start), utcNow);
        }

        foreach (var player in fighters.Where(p => this._fire.IsBurning(p.Position, utcNow)))
        {
            await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossFireLifeShare)).ConfigureAwait(false);
        }
    }

    private async ValueTask TickProtectorsAsync(NPC.Monster boss, DateTime utcNow)
    {
        var definition = this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == MuNormalErohimRoom.Protector);
        for (var i = 0; definition is not null && i < Corners.Length; i++)
        {
            if (this._protectors[i] is { IsAlive: true })
            {
                continue;
            }

            if (this._protectors[i] is not null)
            {
                this._protectors[i] = null;
                this._revivesAt[i] = utcNow + RevivalTime;
            }

            if (this._revivesAt[i] is { } revivesAt && utcNow < revivesAt)
            {
                continue;
            }

            var corner = new Point(
                (byte)Math.Clamp(this._corners.X + (Corners[i].X * CornerDistance), 1, 254),
                (byte)Math.Clamp(this._corners.Y + (Corners[i].Y * CornerDistance), 1, 254));
            this._protectors[i] = await this.SpawnHelperAsync(definition, corner, this.Rules.ErohimProtectorLifeInMonsters, 0, new MuNormalErohimRoom.StandingIntelligence()).ConfigureAwait(false);
        }

        boss.DamageTakenShare = MuNormalErohimRoom.GetDamageShare(this._protectors.Count(p => p is { IsAlive: true }));
    }

    private async ValueTask CallHelpersAsync(NPC.Monster boss, int fighters)
    {
        if (this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == MuNormalZaikanRoom.Helper) is not { } definition)
        {
            return;
        }

        for (var i = 0; i < MuNormalZaikanRoom.GetHelperCount(fighters); i++)
        {
            this._helpers.Add(await this.SpawnHelperAsync(definition, boss.Position, this.Rules.ZaikanHelperLifeInMonsters).ConfigureAwait(false));
        }
    }

    private async ValueTask TickChargeAsync(NPC.Monster boss, IReadOnlyList<Player> fighters, DateTime utcNow)
    {
        if (this._charge.TryHit(utcNow) is { } hit)
        {
            await boss.MoveAsync(this._destination).ConfigureAwait(false);
            foreach (var player in fighters.Where(p => hit.Contains(p.Position)))
            {
                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossChargeLifeShare)).ConfigureAwait(false);
            }
        }

        if (utcNow >= this._nextCharge && MuNormalHellMaineRoom.GetChargeTarget(boss.Position, fighters.Select(p => p.Position)) is { } target)
        {
            this._nextCharge = utcNow + ChargeInterval;
            this._destination = target;
            this._charge.MarkPath(boss.Position, target, utcNow);
        }
    }

    private async ValueTask ClearAsync()
    {
        this._ringHits = null;
        this._ringFlashEnds = DateTime.MinValue;
        this._fire.Clear();
        this._bursts.Clear();
        this._charge.Clear();
        foreach (var monster in this._protectors.Concat(this._helpers).ToList())
        {
            if (monster is { IsAlive: true })
            {
                await this.Map.RemoveAsync(monster).ConfigureAwait(false);
                monster.Dispose();
            }
        }

        Array.Clear(this._protectors);
        this._helpers.Clear();
        await this.ShowMarksAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    private async ValueTask ShowMarksAsync(DateTime utcNow)
    {
        var marks = new List<GroundFire>();
        if (this._ringHits is not null || utcNow < this._ringFlashEnds)
        {
            marks.AddRange(MuNormalIceRing.Show(this._ringCenter, this._ringIsNear, this._ringHits is null));
        }

        marks.AddRange(this._fire.Show(utcNow));
        marks.AddRange(this._bursts.Show(utcNow));

        // Burning tiles for the charge, not the water of the bursts.
        marks.AddRange(this._charge.Show(utcNow).Select(t => t with { IsWater = false }));

        // The client forgets the marks by itself, so nothing is sent while there are none (except to put them out once).
        if (marks.Count == 0 && !this._areMarksShown)
        {
            return;
        }

        this._areMarksShown = marks.Count > 0;
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(marks)).ConfigureAwait(false);
        }
    }
}
