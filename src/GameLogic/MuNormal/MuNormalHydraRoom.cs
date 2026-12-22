// <copyright file="MuNormalHydraRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of the Hydra: a copy of Atlans in which she sends bursts along straight lines, more of them the less
/// life she has. Her own prize is half an hour of taking less damage.
/// </summary>
public sealed class MuNormalHydraRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 3;

    /// <summary>
    /// The map of the Hydra, Atlans.
    /// </summary>
    public const ushort MapNumber = 7;

    /// <summary>
    /// The monster number of the Hydra.
    /// </summary>
    public const short Monster = 49;

    private static readonly TimeSpan BurstInterval = TimeSpan.FromSeconds(7);

    private readonly MuNormalBurstLines _bursts = new();

    private DateTime _nextBurst = DateTime.UtcNow + BurstInterval;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalHydraRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalHydraRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.HydraRoomX, (byte)this.Rules.HydraRoomY);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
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
            var count = MuNormalBurstLines.GetCount(boss.Health / (double)boss.Attributes[Stats.MaximumHealth]);
            var targets = fighters.OrderBy(_ => Rand.NextInt(0, 1000)).Select(p => p.Position);
            var start = Rand.NextInt(0, 360) * Math.PI / 180;
            this._bursts.Mark(boss.Position, MuNormalBurstLines.GetAngles(boss.Position, targets, count, start), utcNow);

            if (!this._isExplained)
            {
                this._isExplained = true;
                await this.TellAsync("\u00a1La Hydra carga sus r\u00e1fagas! Sal de las l\u00edneas marcadas.").ConfigureAwait(false);
            }
        }

        await this.ShowBurstsAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._bursts.Clear();
        await this.ShowBurstsAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        foreach (var (fighter, _) in eligible)
        {
            vault.SetDefenseBuff(fighter.Name, 30 * 60);
        }
    }

    private async ValueTask ShowBurstsAsync(DateTime utcNow)
    {
        var tiles = this._bursts.Show(utcNow);
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(tiles)).ConfigureAwait(false);
        }
    }
}
