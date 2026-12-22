// <copyright file="MuNormalHellMaineRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of Hell Maine: a copy of Aida in which he charges at the fighter who is the farthest away. The line
/// of his way is marked on the ground first. His own prize is one fruit of the boss.
/// </summary>
public sealed class MuNormalHellMaineRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 5;

    /// <summary>
    /// The map of Hell Maine, Aida.
    /// </summary>
    public const ushort MapNumber = 33;

    /// <summary>
    /// The monster number of Hell Maine.
    /// </summary>
    public const short Monster = 309;

    /// <summary>
    /// How far away a fighter can be to be charged.
    /// </summary>
    public const int ChargeRange = 15;

    private static readonly TimeSpan ChargeInterval = TimeSpan.FromSeconds(8);

    private readonly MuNormalBurstLines _line = new();

    private DateTime _nextCharge = DateTime.UtcNow + ChargeInterval;

    private Point _destination;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalHellMaineRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalHellMaineRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.HellMaineRoomX, (byte)this.Rules.HellMaineRoomY);

    /// <summary>
    /// Gets the place which the boss charges at: the farthest one which is still in range.
    /// </summary>
    /// <param name="boss">The place of the boss.</param>
    /// <param name="fighters">The places of the fighters.</param>
    /// <returns>The place, or <c>null</c> if nobody stands in range and away from the boss.</returns>
    public static Point? GetChargeTarget(Point boss, IEnumerable<Point> fighters)
        => fighters
            .Select(p => (Point: p, Distance: boss.EuclideanDistanceTo(p)))
            .Where(p => p.Distance > 0 && p.Distance <= ChargeRange)
            .OrderByDescending(p => p.Distance)
            .Select(p => (Point?)p.Point)
            .FirstOrDefault();

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        if (this._line.TryHit(utcNow) is { } hit)
        {
            await boss.MoveAsync(this._destination).ConfigureAwait(false);
            foreach (var player in fighters.Where(p => hit.Contains(p.Position)))
            {
                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.BossChargeLifeShare)).ConfigureAwait(false);
            }
        }

        if (utcNow >= this._nextCharge && GetChargeTarget(boss.Position, fighters.Select(p => p.Position)) is { } target)
        {
            this._nextCharge = utcNow + ChargeInterval;
            this._destination = target;
            this._line.MarkPath(boss.Position, target, utcNow);

            if (!this._isExplained)
            {
                this._isExplained = true;
                await this.TellAsync("\u00a1Hell Maine va a embestir! Sal de la l\u00ednea marcada.").ConfigureAwait(false);
            }
        }

        await this.ShowLineAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._line.Clear();
        await this.ShowLineAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(winner.Account, new(MuNormalBossFruit.Group, MuNormalBossFruit.Number, 0, MuNormalBossFruit.Level));
    }

    private async ValueTask ShowLineAsync(DateTime utcNow)
    {
        // Burning tiles, not the water of the Hydra.
        var tiles = this._line.Show(utcNow).Select(t => t with { IsWater = false }).ToList();
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(tiles)).ConfigureAwait(false);
        }
    }
}
