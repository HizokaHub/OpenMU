// <copyright file="MuNormalDarkPhoenixRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of the Dark Phoenix: a copy of Icarus, only for those who can fly. She bombs marked zones of the
/// ground. When she dies, she is born again once, with half of her life, and bombs twice as much. Her own prize
/// is one Loch's Feather.
/// </summary>
public sealed class MuNormalDarkPhoenixRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 6;

    /// <summary>
    /// The map of the Dark Phoenix, Icarus.
    /// </summary>
    public const ushort MapNumber = 10;

    /// <summary>
    /// The monster number of the Dark Phoenix.
    /// </summary>
    public const short Monster = 77;

    private const int SpreadAroundFighter = 6;

    private static readonly TimeSpan BombInterval = TimeSpan.FromSeconds(7);

    private readonly MuNormalBombZones _zones = new();

    private DateTime _nextBomb = DateTime.UtcNow + BombInterval;

    private bool _isReborn;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalDarkPhoenixRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalDarkPhoenixRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.DarkPhoenixRoomX, (byte)this.Rules.DarkPhoenixRoomY);

    /// <inheritdoc />
    protected override bool CanBeBornAgain => true;

    /// <summary>
    /// Gets the number of zones of one bombing.
    /// </summary>
    /// <param name="isReborn">Whether she was born again already.</param>
    /// <returns>The number of zones.</returns>
    public static int GetZoneCount(bool isReborn) => isReborn ? 6 : 3;

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        if (this._zones.TryHit(utcNow) is { } hit)
        {
            // Overlapping zones hit only once.
            foreach (var player in fighters.Where(p => hit.Any(z => MuNormalBombZones.Covers(z, p.Position))))
            {
                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossBombLifeShare)).ConfigureAwait(false);
            }
        }

        if (utcNow >= this._nextBomb && fighters.Count > 0)
        {
            this._nextBomb = utcNow + BombInterval;
            this._zones.Mark(GetTargets(fighters.Select(p => p.Position).ToList(), GetZoneCount(this._isReborn)), utcNow);

            if (!this._isExplained)
            {
                this._isExplained = true;
                await this.TellAsync("\u00a1El F\u00e9nix Oscuro bombardea! Sal de las zonas marcadas.").ConfigureAwait(false);
            }
        }

        await this.ShowZonesAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFallAsync()
    {
        this._isReborn = true;
        this._zones.Clear();
        await this.ShowZonesAsync(DateTime.UtcNow).ConfigureAwait(false);
        await this.TellAsync("\u00a1El F\u00e9nix Oscuro cae, pero va a renacer!").ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._zones.Clear();
        await this.ShowZonesAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(winner.Account, new(13, 14, 0)); // Loch's Feather
    }

    /// <summary>
    /// One zone under each fighter in random order; with fewer fighters than zones, the others fall near them.
    /// </summary>
    private static List<Point> GetTargets(IReadOnlyList<Point> fighters, int count)
    {
        var targets = fighters.OrderBy(_ => Rand.NextInt(0, 1000)).Take(count).ToList();
        while (targets.Count < count)
        {
            var near = fighters[Rand.NextInt(0, fighters.Count)];
            var x = Math.Clamp(near.X + Rand.NextInt(-SpreadAroundFighter, SpreadAroundFighter + 1), 0, 255);
            var y = Math.Clamp(near.Y + Rand.NextInt(-SpreadAroundFighter, SpreadAroundFighter + 1), 0, 255);
            targets.Add(new Point((byte)x, (byte)y));
        }

        return targets;
    }

    private async ValueTask ShowZonesAsync(DateTime utcNow)
    {
        var zones = this._zones.Show(utcNow);
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(zones)).ConfigureAwait(false);
        }
    }
}
