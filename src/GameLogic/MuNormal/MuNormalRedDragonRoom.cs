// <copyright file="MuNormalRedDragonRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of the Red Dragon: a copy of Lorencia in which the fighters can also attack each other. Each time he
/// loses a fifth of his life, he takes off: in the air nobody can hurt him, he throws lines of fire, which are marked
/// on the ground first, and he calls small dragons. He lands when all of them are dead or when the time is up, at
/// another place. His own prize is the title of the slayer: a red aura and some more zen for the first one in damage.
/// </summary>
public sealed class MuNormalRedDragonRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 8;

    /// <summary>
    /// The map of the Red Dragon, Lorencia.
    /// </summary>
    public const ushort MapNumber = 0;

    /// <summary>
    /// The monster number of the Red Dragon.
    /// </summary>
    public const short Monster = 44;

    /// <summary>
    /// The monster number of the small dragons, the Budge Dragon.
    /// </summary>
    public const short Helper = 2;

    private const int LandingSpread = 16;

    private static readonly double[] TakeOffs = [0.8, 0.6, 0.4, 0.2];

    private static readonly TimeSpan FireInterval = TimeSpan.FromSeconds(5);

    private readonly MuNormalBurstLines _fire = new();

    private readonly List<NPC.Monster> _helpers = new();

    private int _flights;

    private bool _isFlying;

    private DateTime _landsAt;

    private DateTime _nextFire;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalRedDragonRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalRedDragonRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.RedDragonRoomX, (byte)this.Rules.RedDragonRoomY);

    /// <inheritdoc />
    protected override bool IsPvp => true;

    /// <summary>
    /// Gets the number of take-offs which are due at a share of life: one for each fifth he lost.
    /// </summary>
    /// <param name="lifeShare">The remaining share of his life.</param>
    /// <returns>The number of take-offs, from 0 to 4.</returns>
    public static int GetDueFlights(double lifeShare) => TakeOffs.Count(t => lifeShare <= t);

    /// <summary>
    /// Gets the number of small dragons of a flight: four, and one more for every three fighters.
    /// </summary>
    /// <param name="fighters">The fighters in the room.</param>
    /// <returns>The number of small dragons.</returns>
    public static int GetHelperCount(int fighters) => 4 + (Math.Max(0, fighters) / 3);

    /// <summary>
    /// Gets the number of lines of fire of a flight: the later the flight, the more lines.
    /// </summary>
    /// <param name="flight">The number of the flight, from 1 to 4.</param>
    /// <returns>The number of lines.</returns>
    public static int GetFireLines(int flight) => 2 + Math.Clamp(flight, 1, TakeOffs.Length);

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        var fighters = this.Players.Where(p => p.CurrentMap == this.Map && p.IsAlive).ToList();
        if (!this._isFlying)
        {
            var due = GetDueFlights(boss.Health / (double)boss.Attributes[Stats.MaximumHealth]);
            if (due > this._flights && fighters.Count > 0)
            {
                // One flight even if a strong hit passed two steps at once.
                this._flights = due;
                await this.TakeOffAsync(boss, utcNow, fighters.Count).ConfigureAwait(false);
            }

            return;
        }

        if (this._fire.TryHit(utcNow) is { } hit)
        {
            foreach (var player in fighters.Where(p => hit.Contains(p.Position)))
            {
                await player.ApplyBleedingDamageAsync(boss, this.GetMechanicDamage(player, this.Rules.RedDragonFireLifeShare)).ConfigureAwait(false);
            }
        }

        if (utcNow >= this._nextFire && fighters.Count > 0)
        {
            this._nextFire = utcNow + FireInterval;
            var targets = fighters.Select(p => p.Position).OrderBy(_ => Rand.NextInt(0, 1000)).ToList();
            var angles = MuNormalBurstLines.GetAngles(boss.Position, targets, GetFireLines(this._flights), Rand.NextInt(0, 628) / 100.0);
            this._fire.Mark(boss.Position, angles, utcNow);
        }

        if (!this._helpers.Any(h => h.IsAlive) || utcNow >= this._landsAt)
        {
            await this.LandAsync(boss).ConfigureAwait(false);
            return;
        }

        // Again and again, so who comes in or logs in sees him in the air.
        await this.ShowFlightAsync(boss, true).ConfigureAwait(false);
        await this.ShowFireAsync(utcNow).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        this._fire.Clear();
        await this.ShowFireAsync(DateTime.UtcNow).ConfigureAwait(false);
        await this.RemoveHelpersAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        // The title goes to the first one in damage.
        var first = eligible.OrderByDescending(e => e.Damage).First();
        vault.SetDragonSlayer(first.Fighter.Name, this.Rules.RedDragonTitleHours * 3600);
    }

    private async ValueTask TakeOffAsync(NPC.Monster boss, DateTime utcNow, int fighters)
    {
        this._isFlying = true;
        this._landsAt = utcNow + TimeSpan.FromSeconds(this.Rules.RedDragonFlightSeconds);
        this._nextFire = utcNow + TimeSpan.FromSeconds(2);
        boss.SetFlying(true);
        await this.ShowFlightAsync(boss, true).ConfigureAwait(false);

        if (this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == Helper) is { } definition)
        {
            for (var i = 0; i < GetHelperCount(fighters); i++)
            {
                this._helpers.Add(await this.SpawnHelperAsync(definition, boss.Position, this.Rules.RedDragonHelperLifeInMonsters, 6).ConfigureAwait(false));
            }
        }

        var message = this._isExplained
            ? "\u00a1El Drag\u00f3n Rojo vuela! Mata a los dragones chicos."
            : "\u00a1El Drag\u00f3n Rojo vuela y no se le puede pegar! Sal de las l\u00edneas de fuego y mata a los dragones chicos.";
        this._isExplained = true;
        await this.TellAsync(message).ConfigureAwait(false);
    }

    private async ValueTask LandAsync(NPC.Monster boss)
    {
        this._isFlying = false;
        this._fire.Clear();
        await this.ShowFireAsync(DateTime.UtcNow).ConfigureAwait(false);
        await this.RemoveHelpersAsync().ConfigureAwait(false);

        // Another place of the room, away from where he flew.
        var spot = this.GetFreePoint(
            new Point(
                (byte)Math.Clamp(this.Center.X + Rand.NextInt(-LandingSpread, LandingSpread + 1), 1, 254),
                (byte)Math.Clamp(this.Center.Y + Rand.NextInt(-LandingSpread, LandingSpread + 1), 1, 254)),
            0);
        await boss.MoveAsync(spot).ConfigureAwait(false);
        boss.SetFlying(false);
        await this.ShowFlightAsync(boss, false).ConfigureAwait(false);
        await this.TellAsync("\u00a1El Drag\u00f3n Rojo aterriza! Ahora s\u00ed se le puede pegar.").ConfigureAwait(false);
    }

    private async ValueTask RemoveHelpersAsync()
    {
        foreach (var helper in this._helpers.ToList().Where(h => h.IsAlive))
        {
            await this.Map.RemoveAsync(helper).ConfigureAwait(false);
            helper.Dispose();
        }

        this._helpers.Clear();
    }

    private async ValueTask ShowFlightAsync(NPC.Monster boss, bool isFlying)
    {
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowBossFlightPlugIn>(p => p.ShowBossFlightAsync(boss.Id, isFlying)).ConfigureAwait(false);
        }
    }

    private async ValueTask ShowFireAsync(DateTime utcNow)
    {
        // Burning tiles, not the water of the Hydra.
        var tiles = this._fire.Show(utcNow).Select(t => t with { IsWater = false }).ToList();
        foreach (var player in this.Players)
        {
            await player.InvokeViewPlugInAsync<IShowGroundFirePlugIn>(p => p.ShowGroundFireAsync(tiles)).ConfigureAwait(false);
        }
    }
}
