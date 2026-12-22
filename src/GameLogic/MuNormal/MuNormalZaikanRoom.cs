// <copyright file="MuNormalZaikanRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of Zaikan: a copy of Tarkan in which he calls helpers at 75, 50 and 25 % of his life. While one of
/// them lives, he takes half the damage. His own prize is one talisman of luck for the Chaos Machine.
/// </summary>
public sealed class MuNormalZaikanRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 4;

    /// <summary>
    /// The map of Zaikan, Tarkan.
    /// </summary>
    public const ushort MapNumber = 8;

    /// <summary>
    /// The monster number of Zaikan.
    /// </summary>
    public const short Monster = 59;

    /// <summary>
    /// The monster number of the helpers, the Beam Knight.
    /// </summary>
    public const short Helper = 61;

    /// <summary>
    /// The share of the damage which Zaikan takes while a helper lives.
    /// </summary>
    public const double GuardedDamageShare = 0.5;

    private static readonly double[] Waves = [0.75, 0.50, 0.25];

    private readonly List<NPC.Monster> _helpers = new();

    private int _wave;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalZaikanRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalZaikanRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.ZaikanRoomX, (byte)this.Rules.ZaikanRoomY);

    /// <summary>
    /// Gets the number of helpers of one wave: four, and one more for every three fighters.
    /// </summary>
    /// <param name="fighters">The fighters in the room.</param>
    /// <returns>The number of helpers.</returns>
    public static int GetHelperCount(int fighters) => 4 + (Math.Max(0, fighters) / 3);

    /// <summary>
    /// Gets the number of waves which are due at a share of life.
    /// </summary>
    /// <param name="lifeShare">The remaining share of the life of Zaikan.</param>
    /// <returns>The number of waves, from 0 to 3.</returns>
    public static int GetDueWaves(double lifeShare) => Waves.Count(w => lifeShare <= w);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Count(p => p.CurrentMap == this.Map && p.IsAlive);
        var due = GetDueWaves(boss.Health / (double)boss.Attributes[Stats.MaximumHealth]);
        if (due > this._wave && fighters > 0)
        {
            // One wave per step which was passed, also when a strong hit passed two at once.
            var count = GetHelperCount(fighters) * (due - this._wave);
            this._wave = due;
            boss.DamageTakenShare = GuardedDamageShare;
            await this.CallHelpersAsync(boss, count).ConfigureAwait(false);
            await this.TellAsync("\u00a1Zaikan llama a sus ayudantes! Mientras vivan, recibe la mitad del da\u00f1o.").ConfigureAwait(false);
        }

        if (boss.DamageTakenShare < 1 && !this._helpers.Any(h => h.IsAlive))
        {
            this._helpers.Clear();
            boss.DamageTakenShare = 1;
            await this.TellAsync("Los ayudantes cayeron: Zaikan recibe todo el da\u00f1o.").ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        foreach (var helper in this._helpers.ToList().Where(h => h.IsAlive))
        {
            await this.Map.RemoveAsync(helper).ConfigureAwait(false);
            helper.Dispose();
        }

        this._helpers.Clear();
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var winner = MuNormalBossSchedule.Raffle(eligible, Rand.NextInt(0, 10000) / 10000.0);
        vault.Add(winner.Account, new(MuNormalTalisman.Group, MuNormalTalisman.Number, 0));
    }

    private async ValueTask CallHelpersAsync(NPC.Monster boss, int count)
    {
        if (this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == Helper) is not { } definition)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            this._helpers.Add(await this.SpawnHelperAsync(definition, boss.Position, this.Rules.ZaikanHelperLifeInMonsters).ConfigureAwait(false));
        }
    }
}
