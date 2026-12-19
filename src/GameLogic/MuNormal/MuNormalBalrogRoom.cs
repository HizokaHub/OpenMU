// <copyright file="MuNormalBalrogRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of the Balrog: a copy of Lost Tower in which he leaves fire on the ground, so there is less and less
/// space. His own prizes are two free entries to events and one hour of more damage.
/// </summary>
public sealed class MuNormalBalrogRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 2;

    /// <summary>
    /// The map of the Balrog, Lost Tower.
    /// </summary>
    public const ushort MapNumber = 4;

    /// <summary>
    /// The monster number of the Balrog.
    /// </summary>
    public const short Monster = 38;

    private static readonly TimeSpan FireInterval = TimeSpan.FromSeconds(8);

    private readonly MuNormalFirePatches _fire = new();

    private DateTime _nextFire = DateTime.UtcNow + FireInterval;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalBalrogRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalBalrogRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.BalrogRoomX, (byte)this.Rules.BalrogRoomY);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        if (utcNow >= this._nextFire && fighters.Count > 0)
        {
            this._nextFire = utcNow + FireInterval;

            // The fire appears under the fighters, so they have to move. Fuller rooms get more of it.
            var wanted = 1 + ((fighters.Count - 1) / 3);
            foreach (var target in fighters.OrderBy(_ => Rand.NextInt(0, 1000)))
            {
                if (wanted > 0 && this._fire.TryAdd(target.Position, utcNow, this.Rules.BossFirePatches))
                {
                    wanted--;
                }
            }

            if (!this._isExplained)
            {
                this._isExplained = true;
                await this.TellAsync("\u00a1Fuego en el suelo! Sal de las llamas: no se apagan.").ConfigureAwait(false);
            }
        }

        foreach (var player in fighters)
        {
            if (this._fire.IsBurning(player.Position, utcNow) && player.Attributes is { } attributes)
            {
                var damage = (uint)(attributes[Stats.MaximumHealth] * this.Rules.BossFireLifeShare);
                await player.ApplyBleedingDamageAsync(boss, damage).ConfigureAwait(false);
            }
        }

        // Every second, so who just came in sees it too.
        await this.ShowFireAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._fire.Clear();
        await this.ShowFireAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        // The two entries aren't shared out: one fighter wins them, with more chance the more damage he did.
        var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(winner.Account, new(14, 19, 0)); // Devil's Invitation
        vault.Add(winner.Account, new(13, 18, 0)); // Invisibility Cloak

        foreach (var (fighter, _) in eligible)
        {
            vault.SetDamageBuff(fighter.Name, 60 * 60);
        }
    }

    private async ValueTask ShowFireAsync(DateTime utcNow)
    {
        var patches = this._fire.Show(utcNow);
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(patches)).ConfigureAwait(false);
        }
    }
}
