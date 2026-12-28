// <copyright file="MuNormalBossPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;
using Nito.AsyncEx;

/// <summary>
/// The clock of the boss rooms of the "MU normal" game: one boss per hour, registration in the last minutes before it,
/// the rooms, their prizes and the time of the buffs and timed pets. So far the Ice Queen, the Balrog, the Hydra and Zaikan are programmed.
/// </summary>
[PlugIn]
[Display(Name = "MU normal: boss rooms", Description = "Opens the boss rooms of the hour and handles their prizes.")]
[Guid("3E8D0B62-7A41-4C95-9D2F-5B16C84AE739")]
public class MuNormalBossPlugIn : IPeriodicTaskPlugIn
{
    private const string CannotFlyMessage = "Para este jefe hay que poder volar: alas, Dinorant o Fenrir.";

    private static readonly ConditionalWeakTable<IGameContext, BossState> States = new();

    /// <summary>
    /// Registers a player for the next room, or brings him into the running one.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>A task.</returns>
    public static async ValueTask JoinAsync(Player player)
    {
        if (player.IsMobaClone || player.GameContext.GetMuNormalRules() is null || player.Attributes is not { } attributes)
        {
            return;
        }

        var state = States.GetValue(player.GameContext, _ => new());
        using var l = await state.Lock.LockAsync();
        var rank = MuNormalBossSchedule.GetRank((int)attributes[Stats.Resets], (int)attributes[Stats.Level]);
        if (rank == 0)
        {
            await player.ShowBlueMessageAsync("Las salas de jefe son desde el nivel 30.").ConfigureAwait(false);
        }
        else if ((state.OpensAt is not null || state.IsRunning) && !MuNormalBossRoom.MayFight(state.Boss, player))
        {
            await player.ShowBlueMessageAsync(CannotFlyMessage).ConfigureAwait(false);
        }
        else if (state.OpensAt is not null)
        {
            state.Registered.Add(player);
            await player.ShowBlueMessageAsync("Anotado. Entras solo cuando aparezca el jefe.").ConfigureAwait(false);
        }
        else if (state.IsRunning)
        {
            await EnterAsync(player, rank, state).ConfigureAwait(false);
        }
        else
        {
            await player.ShowBlueMessageAsync("No hay un jefe ahora. Se avisa 5 minutos antes.").ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Opens the registration for a boss at once, for tests of the game master.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="boss">The number of the boss in the hourly order.</param>
    /// <returns>A task.</returns>
    public static async ValueTask OpenNowAsync(IGameContext gameContext, int boss)
    {
        if (!MuNormalBossSchedule.IsProgrammed(boss))
        {
            return;
        }

        var state = States.GetValue(gameContext, _ => new());
        using var l = await state.Lock.LockAsync();
        await AnnounceAsync(gameContext, state, boss, DateTime.UtcNow.AddSeconds(30), "en 30 segundos").ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        if (gameContext.GetMuNormalRules() is not { } rules)
        {
            return;
        }

        var state = States.GetValue(gameContext, _ => new());
        using var l = await state.Lock.LockAsync();
        var now = DateTime.UtcNow;
        await TickPlayersAsync(gameContext, state, now).ConfigureAwait(false);

        var nextHour = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);
        if (rules.BossRooms
            && state.OpensAt is null
            && state.AnnouncedHour != nextHour
            && nextHour - now <= TimeSpan.FromMinutes(5)
            && MuNormalBossSchedule.IsProgrammed(MuNormalBossSchedule.GetBoss(nextHour)))
        {
            state.AnnouncedHour = nextHour;
            await AnnounceAsync(gameContext, state, MuNormalBossSchedule.GetBoss(nextHour), nextHour, "en 5 minutos").ConfigureAwait(false);
        }

        if (state.OpensAt is { } opens && now >= opens)
        {
            state.OpensAt = null;
            state.ClosesAt = now.AddMinutes(rules.BossMinutes);
            state.Fought.Clear();
            foreach (var player in state.Registered.ToList())
            {
                if (player.IsAlive && player.CurrentMap is not null && player.CurrentMiniGame is null && player.Attributes is { } attributes)
                {
                    await EnterAsync(player, MuNormalBossSchedule.GetRank((int)attributes[Stats.Resets], (int)attributes[Stats.Level]), state).ConfigureAwait(false);
                }
            }

            state.Registered.Clear();
        }

        foreach (var room in state.Rooms.ToList())
        {
            await room.TickAsync(now).ConfigureAwait(false);
            if (now >= state.ClosesAt)
            {
                await room.GiveUpAsync().ConfigureAwait(false);
            }

            if (room.EndedAt is { } ended && now - ended >= TimeSpan.FromSeconds(30))
            {
                state.Rooms.Remove(room);
                await room.CloseAsync().ConfigureAwait(false);
            }
        }

        await ShowBannersAsync(gameContext, state, now).ConfigureAwait(false);

        // Last: if it fails, the rooms already moved on.
        await MuNormalQuestBosses.TickAsync(gameContext, rules).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        // Nothing to force, the game master uses /jefeahora.
    }

    private static async ValueTask AnnounceAsync(IGameContext gameContext, BossState state, int boss, DateTime opens, string when)
    {
        state.Boss = boss;
        state.OpensAt = opens;
        state.Round = opens;
        var message = $"{MuNormalBossSchedule.GetTitle(boss)} aparece {when}. An\u00f3tate en el aviso de la derecha.";
        foreach (var player in await gameContext.GetPlayersAsync().ConfigureAwait(false))
        {
            // Who plays a MOBA match has no banner and doesn't need the notice.
            if (!player.IsMobaClone)
            {
                await player.InvokeViewPlugInAsync<IShowMessagePlugIn>(p => p.ShowMessageAsync(message, MessageType.GoldenCenter)).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Sends the banner to everyone who can use it. It's sent every second, so that late logins see it too.
    /// </summary>
    private static async ValueTask ShowBannersAsync(GameContext gameContext, BossState state, DateTime now)
    {
        if (state.OpensAt is null && now >= state.ClosesAt)
        {
            return;
        }

        var title = MuNormalBossSchedule.GetTitle(state.Boss);
        var seconds = (int)Math.Ceiling(((state.OpensAt ?? state.ClosesAt) - now).TotalSeconds);
        foreach (var player in await gameContext.GetPlayersAsync().ConfigureAwait(false))
        {
            if (GetBannerState(player, state) is { } banner)
            {
                await player.InvokeViewPlugInAsync<IShowBossBannerPlugIn>(p => p.ShowBossBannerAsync(banner, seconds, title)).ConfigureAwait(false);
            }
        }
    }

    private static BossBannerState? GetBannerState(Player player, BossState state)
    {
        if (player.IsMobaClone
            || !player.IsAlive
            || player.CurrentMap is null
            || player.CurrentMiniGame is not null
            || player.SelectedCharacter is null
            || player.Attributes is not { } attributes
            || MuNormalBossSchedule.GetRank((int)attributes[Stats.Resets], (int)attributes[Stats.Level]) == 0
            || state.Rooms.Any(r => r.IsInside(player)))
        {
            return null;
        }

        if (state.OpensAt is not null)
        {
            return state.Registered.Contains(player) ? BossBannerState.Registered : BossBannerState.Register;
        }

        var account = player.Account?.LoginName ?? player.Name;
        return state.Fought.TryGetValue(account, out var room) && (room.IsOver || !room.Knows(player.Name))
            ? null
            : BossBannerState.Enter;
    }

    private static async ValueTask EnterAsync(Player player, int rank, BossState state)
    {
        // Dead or between two maps the room wouldn't take the player, and the account would count as used.
        if (rank == 0 || player.GameContext.GetMuNormalRules() is not { } rules || !player.IsAlive || player.CurrentMap is null)
        {
            return;
        }

        if (!MuNormalBossRoom.MayFight(state.Boss, player))
        {
            await player.ShowBlueMessageAsync(CannotFlyMessage).ConfigureAwait(false);
            return;
        }

        // Not out of a trade, a shop talk which holds the state or a duel.
        if (player.PlayerState.CurrentState != PlayerState.EnteredWorld || player.DuelRoom is not null)
        {
            await player.ShowBlueMessageAsync("Termina el intercambio o el duelo y toca Entrar.").ConfigureAwait(false);
            return;
        }

        // Leaving an event through the back door would leave the player half inside of it.
        if (player.CurrentMiniGame is not null)
        {
            await player.ShowBlueMessageAsync("Sal del evento y toca Entrar.").ConfigureAwait(false);
            return;
        }

        // One room, and so one prize, per account and appearance.
        var account = player.Account?.LoginName ?? player.Name;
        state.Fought.TryGetValue(account, out var room);
        if ((room is not null && (room.IsOver || !room.Knows(player.Name)))
            || !MuNormalBossVault.Of(player.GameContext).TryClaimBossRound(account, state.Round, player.GameContext))
        {
            await player.ShowBlueMessageAsync("Tu cuenta ya pele\u00f3 contra este jefe.").ConfigureAwait(false);
            return;
        }

        room ??= state.Rooms.FirstOrDefault(r => r.Boss == state.Boss && r.Rank == rank && r.HasSpace);
        if (room is null)
        {
            room = await MuNormalBossRoom.CreateAsync(player.GameContext, rules, state.Boss, rank).ConfigureAwait(false);
            if (room is null)
            {
                return;
            }

            state.Rooms.Add(room);
        }

        state.Fought[account] = room;
        await room.EnterAsync(player).ConfigureAwait(false);
    }

    private static async ValueTask TickPlayersAsync(GameContext gameContext, BossState state, DateTime now)
    {
        if (now - state.LastPlayerTick < TimeSpan.FromSeconds(10))
        {
            return;
        }

        var passed = state.LastPlayerTick == default ? 0 : (int)(now - state.LastPlayerTick).TotalSeconds;
        state.LastPlayerTick = now;
        var vault = MuNormalBossVault.Of(gameContext);
        var players = (await gameContext.GetPlayersAsync().ConfigureAwait(false)).ToList();
        var slayers = players
            .Where(p => !p.IsMobaClone && p.SelectedCharacter is not null && vault.GetDragonSlayerSeconds(p.Name) > 0)
            .Select(p => p.Id)
            .ToList();
        foreach (var player in players)
        {
            if (!player.IsMobaClone && player.SelectedCharacter is not null)
            {
                vault.Tick(player.Name, passed);

                // The title is shown to everyone, the own one included; an empty list is not sent, the client drops the old one by itself.
                if (slayers.Count > 0)
                {
                    await player.InvokeViewPlugInAsync<IShowDragonSlayersPlugIn>(p => p.ShowDragonSlayersAsync(slayers)).ConfigureAwait(false);
                }

                // Sent again and again, so the icon is there after a login too.
                var defense = vault.GetDefenseBuffSeconds(player.Name);
                var blessing = vault.GetGuildBlessingSeconds(player.Name);
                await player.InvokeViewPlugInAsync<IShowBossBuffPlugIn>(p => p.ShowBossBuffAsync(defense, blessing)).ConfigureAwait(false);
                await MuNormalTimedItems.RemoveExpiredAsync(player).ConfigureAwait(false);
            }
        }
    }

    private sealed class BossState
    {
        public AsyncLock Lock { get; } = new();

        public HashSet<Player> Registered { get; } = new();

        public List<MuNormalBossRoom> Rooms { get; } = new();

        public Dictionary<string, MuNormalBossRoom> Fought { get; } = new();

        public int Boss { get; set; }

        public DateTime? OpensAt { get; set; }

        public DateTime ClosesAt { get; set; }

        // The moment the current boss appears; the same on every game server for the hourly ones.
        public DateTime Round { get; set; }

        public DateTime AnnouncedHour { get; set; }

        public DateTime LastPlayerTick { get; set; }

        public bool IsRunning => DateTime.UtcNow < this.ClosesAt;
    }
}
