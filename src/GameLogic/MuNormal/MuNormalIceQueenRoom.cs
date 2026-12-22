// <copyright file="MuNormalIceQueenRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of the Ice Queen: a copy of Devias with her ice rings. Her own prizes are a pet for one day and
/// half an hour of more experience.
/// </summary>
public sealed class MuNormalIceQueenRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 1;

    /// <summary>
    /// The map of the Ice Queen, Devias.
    /// </summary>
    public const ushort MapNumber = 2;

    /// <summary>
    /// The monster number of the Ice Queen.
    /// </summary>
    public const short Monster = 25;

    private const int IceStorm = 39;

    private static readonly TimeSpan RingInterval = TimeSpan.FromSeconds(9);

    private static readonly TimeSpan RingWarning = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan RingFlash = TimeSpan.FromSeconds(1);

    private DateTime _nextRing = DateTime.UtcNow + RingInterval;

    private DateTime? _ringHits;

    private bool _ringIsNear;

    private Point _ringCenter;

    private DateTime _ringFlashEnds;

    private bool _isRingShown;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalIceQueenRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalIceQueenRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.IceQueenRoomX, (byte)this.Rules.IceQueenRoomY);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        if (this._ringHits is { } hits)
        {
            if (utcNow >= hits)
            {
                this._ringHits = null;
                this._ringFlashEnds = utcNow + RingFlash;
                await this.HitRingAsync(boss).ConfigureAwait(false);
            }
        }
        else if (utcNow >= this._nextRing && this.Players.Any())
        {
            this._nextRing = utcNow + RingInterval;
            this._ringHits = utcNow + RingWarning;
            this._ringIsNear = Rand.NextRandomBool();
            this._ringCenter = boss.Position;
            var warning = this._ringIsNear ? "\u00a1Anillo de hielo CERCA: al\u00e9jate de la Reina!" : "\u00a1Anillo de hielo LEJOS: ac\u00e9rcate a la Reina!";
            await this.TellAsync(warning).ConfigureAwait(false);
        }
        else
        {
            // waiting for the next ring
        }

        await this.ShowRingAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._ringHits = null;
        this._ringFlashEnds = DateTime.MinValue;
        await this.ShowRingAsync(DateTime.UtcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        short[] pets = [0, 1, 64, 65, 80, 106, 123];
        var petWinner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(petWinner.Account, new(13, pets[Rand.NextInt(0, pets.Length)], 24));

        foreach (var (fighter, _) in eligible)
        {
            vault.SetExperienceBuff(fighter.Name, 30 * 60);
        }
    }

    private async ValueTask HitRingAsync(NPC.Monster boss)
    {
        var skill = this.GameContext.Configuration.Skills.FirstOrDefault(s => s.Number == IceStorm);
        foreach (var player in this.Players)
        {
            // The ring hits where it was marked, even if she walked away meanwhile.
            if (player.CurrentMap != this.Map || !player.IsAlive || !MuNormalIceRing.IsHit(player.GetDistanceTo(this._ringCenter), this._ringIsNear))
            {
                continue;
            }

            if (skill is not null)
            {
                await player.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowSkillAnimationAsync(boss, player, skill, true), true).ConfigureAwait(false);
            }

            var damage = this.GetMechanicDamage(player, this.Rules.BossRingLifeShare);
            await player.ApplyBleedingDamageAsync(boss, damage).ConfigureAwait(false);
        }
    }

    private async ValueTask ShowRingAsync(DateTime utcNow)
    {
        IReadOnlyList<GroundFire> marks = this._ringHits is not null
            ? MuNormalIceRing.Show(this._ringCenter, this._ringIsNear, false)
            : utcNow < this._ringFlashEnds ? MuNormalIceRing.Show(this._ringCenter, this._ringIsNear, true) : [];

        // The client forgets the marks by itself, so nothing is sent while there are none (except to put them out once).
        if (marks.Count == 0 && !this._isRingShown)
        {
            return;
        }

        this._isRingShown = marks.Count > 0;
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(marks)).ConfigureAwait(false);
        }
    }
}
