// <copyright file="MuNormalErohimRoom.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The room of Erohim: a copy of the Land of Trials in which the fighters can also attack each other. Four protectors
/// stand at the corners around him: each one alive takes a fifth off the damage on him, and a killed one comes back.
/// His own prize is the blessing of the guild which did the most damage.
/// </summary>
public sealed class MuNormalErohimRoom : MuNormalBossRoom
{
    /// <summary>
    /// The number of the boss in the hourly order.
    /// </summary>
    public const int Order = 9;

    /// <summary>
    /// The map of Erohim, the Land of Trials.
    /// </summary>
    public const ushort MapNumber = 31;

    /// <summary>
    /// The monster number of Erohim.
    /// </summary>
    public const short Monster = 295;

    /// <summary>
    /// The monster number of the protectors, the Fire Golem.
    /// </summary>
    public const short Protector = 291;

    private const int CornerDistance = 5;

    private const double ShareOfEachProtector = 0.2;

    private static readonly TimeSpan RevivalTime = TimeSpan.FromSeconds(40);

    private static readonly (int X, int Y)[] Corners = [(-1, -1), (-1, 1), (1, -1), (1, 1)];

    private readonly NPC.Monster?[] _protectors = new NPC.Monster?[Corners.Length];

    private readonly DateTime?[] _revivesAt = new DateTime?[Corners.Length];

    private Point? _place;

    private bool _isExplained;

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalErohimRoom"/> class.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <param name="map">The copy of the map.</param>
    /// <param name="rank">The rank.</param>
    public MuNormalErohimRoom(IGameContext gameContext, MuNormalConfiguration rules, GameMap map, int rank)
        : base(gameContext, rules, map, rank)
    {
    }

    /// <inheritdoc />
    public override int Boss => Order;

    /// <inheritdoc />
    protected override short MonsterNumber => Monster;

    /// <inheritdoc />
    protected override Point Center => new((byte)this.Rules.ErohimRoomX, (byte)this.Rules.ErohimRoomY);

    /// <inheritdoc />
    protected override bool IsPvp => true;

    /// <summary>
    /// Gets the share of the damage which reaches him.
    /// </summary>
    /// <param name="protectorsAlive">The protectors which are alive.</param>
    /// <returns>From 1 without protectors down to 0.2 with all four.</returns>
    public static double GetDamageShare(int protectorsAlive)
        => 1 - (ShareOfEachProtector * Math.Clamp(protectorsAlive, 0, Corners.Length));

    /// <inheritdoc />
    protected override async ValueTask TickMechanicAsync(NPC.Monster boss, DateTime utcNow)
    {
        // The corners are around the place where he appeared; he walks, they don't.
        var place = this._place ??= boss.Position;
        var definition = this.GameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == Protector);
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
                (byte)Math.Clamp(place.X + (Corners[i].X * CornerDistance), 1, 254),
                (byte)Math.Clamp(place.Y + (Corners[i].Y * CornerDistance), 1, 254));
            this._protectors[i] = await this.SpawnHelperAsync(definition, corner, this.Rules.ErohimProtectorLifeInMonsters, 0, new StandingIntelligence()).ConfigureAwait(false);
        }

        boss.DamageTakenShare = GetDamageShare(this._protectors.Count(p => p is { IsAlive: true }));

        if (!this._isExplained && this.Players.Any())
        {
            this._isExplained = true;
            await this.TellAsync("Cada protector vivo le quita 20 % del da\u00f1o a Erohim. \u00a1M\u00e1talos! Vuelven a los 40 segundos.").ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override async ValueTask OnFightOverAsync()
    {
        for (var i = 0; i < Corners.Length; i++)
        {
            if (this._protectors[i] is { IsAlive: true } protector)
            {
                await this.Map.RemoveAsync(protector).ConfigureAwait(false);
                protector.Dispose();
            }

            this._protectors[i] = null;
        }
    }

    /// <inheritdoc />
    protected override void GiveOwnPrizes(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        // The blessing needs the online players, see GiveOwnPrizesAsync.
    }

    /// <inheritdoc />
    protected override async ValueTask GiveOwnPrizesAsync(IReadOnlyList<((string Name, string Account) Fighter, double Damage)> eligible, MuNormalBossVault vault)
    {
        var fighters = eligible
            .Select(e => (e.Fighter.Name, Player: this.GameContext.GetPlayerByCharacterName(e.Fighter.Name), e.Damage))
            .ToList();
        var winner = MuNormalGuildBlessing.GetWinner(fighters
            .Select(f => (f.Name, GuildId: f.Player?.GuildStatus?.GuildId, Party: (object?)f.Player?.Party, f.Damage))
            .ToList());

        List<string> blessed;
        if (winner.GuildId is { } guildId)
        {
            var online = await this.GameContext.GetPlayersAsync().ConfigureAwait(false);
            blessed = online.Where(p => !p.IsMobaClone && p.GuildStatus?.GuildId == guildId).Select(p => p.Name).ToList();
        }
        else if (winner.Party is Party party)
        {
            blessed = party.PartyList.OfType<Player>().Select(p => p.Name).ToList();
        }
        else
        {
            blessed = [winner.Name];
        }

        var hours = this.Rules.ErohimBlessingHours;
        foreach (var name in blessed)
        {
            vault.SetGuildBlessing(name, hours * 3600);
            if (this.GameContext.GetPlayerByCharacterName(name) is { } player)
            {
                await player.ShowBlueMessageAsync($"\u00a1Bendici\u00f3n de Erohim! +15 % de EXP y drop por {hours} horas.").ConfigureAwait(false);
            }
        }
    }

    internal sealed class StandingIntelligence : BasicMonsterIntelligence
    {
        public override bool CanWalkOn(Point target) => false;
    }
}
