// <copyright file="MobaFountains.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Moba;

/// <summary>
/// The capture state of one fountain: the owner and the seconds each team has accumulated. A team
/// accumulates while at least one of its champions channels (and the other team does not); the progress is
/// kept when the channel is released, so a fight can interrupt it and it can be resumed later.
/// </summary>
public sealed class MobaFountainState
{
    /// <summary>Seconds of channelling a team needs to take a fountain (a totem takes <see cref="MobaFountains.TotemCaptureSeconds"/>).</summary>
    public const double CaptureSeconds = 15;

    /// <summary>Initializes a new instance of the <see cref="MobaFountainState"/> class.</summary>
    /// <param name="required">The seconds of channelling a team needs to take this point.</param>
    public MobaFountainState(double required = CaptureSeconds)
    {
        this.Required = required;
    }

    /// <summary>Gets the seconds of channelling a team needs to take this point.</summary>
    public double Required { get; }

    /// <summary>Gets the team that owns the fountain (<see cref="MobaTeam.None"/> = neutral).</summary>
    public MobaTeam Owner { get; private set; }

    /// <summary>Gets the seconds the blue team has accumulated.</summary>
    public double BlueProgress { get; private set; }

    /// <summary>Gets the seconds the red team has accumulated.</summary>
    public double RedProgress { get; private set; }

    /// <summary>Gets a value indicating whether both teams channelled in the last step (nobody progresses).</summary>
    public bool Contested { get; private set; }

    /// <summary>Gets the seconds a team has accumulated.</summary>
    /// <param name="team">The team.</param>
    /// <returns>The accumulated seconds.</returns>
    public double ProgressOf(MobaTeam team) => team == MobaTeam.Blue ? this.BlueProgress : team == MobaTeam.Red ? this.RedProgress : 0;

    /// <summary>Advances the capture.</summary>
    /// <param name="seconds">The elapsed seconds.</param>
    /// <param name="blueChanneling">Whether a blue champion channels in range.</param>
    /// <param name="redChanneling">Whether a red champion channels in range.</param>
    /// <returns>The team that captured the fountain in this step, or <see cref="MobaTeam.None"/>.</returns>
    public MobaTeam Advance(double seconds, bool blueChanneling, bool redChanneling)
    {
        this.Contested = blueChanneling && redChanneling;
        if (this.Contested || seconds <= 0)
        {
            return MobaTeam.None;
        }

        var team = blueChanneling ? MobaTeam.Blue : redChanneling ? MobaTeam.Red : MobaTeam.None;
        if (team == MobaTeam.None || team == this.Owner)
        {
            return MobaTeam.None;
        }

        var progress = this.ProgressOf(team) + seconds;
        if (progress >= this.Required)
        {
            this.Owner = team;
            this.BlueProgress = 0;
            this.RedProgress = 0;
            return team;
        }

        if (team == MobaTeam.Blue)
        {
            this.BlueProgress = progress;
        }
        else
        {
            this.RedProgress = progress;
        }

        return MobaTeam.None;
    }

    /// <summary>Makes the fountain neutral again with no progress.</summary>
    public void Reset()
    {
        this.Owner = MobaTeam.None;
        this.BlueProgress = 0;
        this.RedProgress = 0;
        this.Contested = false;
    }
}

/// <summary>
/// The two capturable fountains on the horizontal road in the middle of the arena (20 % and 80 % of its length).
/// Holding the capture key (F on the client) next to a fountain channels the capture; a team that accumulates
/// <see cref="MobaFountainState.CaptureSeconds"/> owns it, and an owned fountain heals the allied champions around it
/// by <see cref="HealFraction"/> of their maximum health every second. The client mirrors the positions
/// (<c>g_MobaFountains</c> in <c>MapManager.cpp</c>): keep both in sync.
/// </summary>
public static class MobaFountains
{
    /// <summary>The channel kind sent to the client for the fountain capture bar.</summary>
    public const byte KindFountain = 5;

    /// <summary>Tiles around the fountain centre from which a champion can channel the capture.</summary>
    public const double CaptureRadius = 5.5;

    /// <summary>Tiles around an owned fountain in which allies are healed (and the light reaches).</summary>
    public const double HealRadius = 12;

    /// <summary>Seconds of channelling a team needs to take a jungle totem (it gives vision only, no healing).</summary>
    public const double TotemCaptureSeconds = 5;

    /// <summary>Tiles around an owned totem that its team sees.</summary>
    public const int TotemRadius = 14;

    /// <summary>The fraction of the maximum health healed per second.</summary>
    public const double HealFraction = 0.10;

    /// <summary>Seconds a held-key signal stays valid without a refresh (the client repeats it while the key is held).</summary>
    public const double SignalSeconds = 2.5;

    /// <summary>The fountain centres (tile x, tile y): 20 % and 80 % of the horizontal road, a 180 degree turn of each other.</summary>
    private static readonly (byte X, byte Y)[] ClassicPositions = { (52, 128), (184, 127) };

    private static readonly (byte X, byte Y)[] EclipsePositions = { (46, 127), (210, 127) };

    /// <summary>The jungle totem centres (tile x, tile y): blue, green, red, yellow. The client mirrors them (<c>g_MobaTotems</c> in <c>MapManager.cpp</c>).</summary>
    private static readonly (byte X, byte Y)[] ClassicTotemPositions = { (86, 93), (158, 105), (150, 162), (78, 150) };

    private static readonly (byte X, byte Y)[] EclipseTotemPositions = { (107, 106), (149, 106), (149, 149), (107, 149) };

    private static readonly string[] Names = { "la fuente oeste", "la fuente este", "el tótem azul", "el tótem verde", "el tótem rojo", "el tótem amarillo" };

    private static readonly ConditionalWeakTable<Player, Signal> Signals = new();

    /// <summary>Gets the number of fountains.</summary>
    public static int Count => ClassicPositions.Length;

    /// <summary>Gets the number of capture points: the fountains first, then the jungle totems.</summary>
    public static int PointCount => ClassicPositions.Length + ClassicTotemPositions.Length;

    /// <summary>Gets the fountain centres of an arena (tile x, tile y).</summary>
    /// <param name="mapNumber">The map number of the arena.</param>
    /// <returns>The tiles.</returns>
    public static IReadOnlyList<(byte X, byte Y)> PositionsOf(int mapNumber) => mapNumber == MobaMapVariant.EclipseNumber ? EclipsePositions : ClassicPositions;

    /// <summary>Gets the jungle totem centres of an arena.</summary>
    /// <param name="mapNumber">The map number of the arena.</param>
    /// <returns>The tiles.</returns>
    public static IReadOnlyList<(byte X, byte Y)> TotemPositionsOf(int mapNumber) => mapNumber == MobaMapVariant.EclipseNumber ? EclipseTotemPositions : ClassicTotemPositions;

    /// <summary>Gets the centre of a capture point (fountains first, then totems).</summary>
    /// <param name="mapNumber">The map number of the arena.</param>
    /// <param name="index">The point index.</param>
    /// <returns>The tile.</returns>
    public static (byte X, byte Y) PositionOf(int mapNumber, int index) => index < Count ? PositionsOf(mapNumber)[index] : TotemPositionsOf(mapNumber)[index - Count];

    /// <summary>Gets the sight radius an owned capture point gives its team.</summary>
    /// <param name="index">The point index.</param>
    /// <returns>The radius in tiles.</returns>
    public static int SightRadiusOf(int index) => index < Count ? MobaVision.FountainRadius : TotemRadius;

    /// <summary>Gets the state of a capture point in an arena.</summary>
    /// <param name="arena">The arena.</param>
    /// <param name="index">The capture point index.</param>
    /// <returns>The state.</returns>
    public static MobaFountainState StateOf(MobaArena arena, int index) => arena.FountainStates[index];

    /// <summary>Makes every capture point of the arena neutral again (new match).</summary>
    /// <param name="arena">The arena.</param>
    public static void Reset(MobaArena arena)
    {
        foreach (var state in arena.FountainStates)
        {
            state.Reset();
        }

        Array.Clear(arena.FountainHealClock);
        arena.FountainLastTickUtc = DateTime.MinValue;
    }

    /// <summary>Gets the index of the fountain a champion could channel at its position, or -1.</summary>
    /// <param name="player">The champion.</param>
    /// <returns>The fountain index or -1.</returns>
    public static int FountainInReach(Player player)
    {
        for (var i = 0; i < PointCount; i++)
        {
            if (Distance(player.Position.X, player.Position.Y, PositionOf(player.CurrentMap?.MapId ?? MobaMapVariant.ClassicNumber, i)) <= CaptureRadius)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The client pressed (<paramref name="on"/>) or released the capture key.</summary>
    /// <param name="player">The champion.</param>
    /// <param name="on">Whether the key is held.</param>
    /// <returns>A task.</returns>
    public static async ValueTask SignalAsync(Player player, bool on)
    {
        var logger = player.GameContext.LoggerFactory.CreateLogger(typeof(MobaFountains));
        if (!player.IsMobaClone || MobaTeams.GetTeam(player) == MobaTeam.None)
        {
            logger.LogInformation("[MOBA-FOUNTAIN] key {State} from {Name} ignored: not a champion of a match (clone={Clone}, team={Team}).", on ? "down" : "up", player.Name, player.IsMobaClone, MobaTeams.GetTeam(player));
            return;
        }

        if (!on)
        {
            if (Signals.TryGetValue(player, out var previous) && previous.Active)
            {
                previous.Active = false;
                await player.InvokeViewPlugInAsync<IMobaChannelPlugIn>(p => p.ShowChannelAsync(KindFountain, 0)).ConfigureAwait(false);
            }

            return;
        }

        if (!player.IsAlive || player.CurrentMap is null || FountainInReach(player) < 0)
        {
            logger.LogInformation("[MOBA-FOUNTAIN] key down from {Name} ignored: alive={Alive}, map={Map}, position=({X},{Y}), no fountain within {Radius} tiles.", player.Name, player.IsAlive, player.CurrentMap?.Definition.Number, player.Position.X, player.Position.Y, CaptureRadius);
            return;
        }

        var signal = Signals.GetOrCreateValue(player);
        if (!signal.Active)
        {
            logger.LogInformation("[MOBA-FOUNTAIN] {Name} ({Team}) starts channelling fountain {Index}.", player.Name, MobaTeams.GetTeam(player), FountainInReach(player));
        }

        signal.Active = true;
        signal.LastUtc = DateTime.UtcNow;
    }

    /// <summary>Runs one step (about once a second): channels, captures, healing and the capture bar.</summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>A task.</returns>
    public static async ValueTask TickAsync(GameContext gameContext)
    {
        var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
        foreach (var arenaMap in (await gameContext.GetMapsAsync().ConfigureAwait(false)).Where(m => MobaMapVariant.IsArena(m.MapId)).ToList())
        {
            var champions = players.Where(p => p.IsMobaClone && MobaTeams.GetTeam(p) != MobaTeam.None && ReferenceEquals(p.CurrentMap, arenaMap)).ToList();
            await TickArenaAsync(gameContext, MobaArena.Of(arenaMap), champions).ConfigureAwait(false);
        }
    }

    /// <summary>One step of the capture points of one arena. An arena without champions only resets its captures after a minute.</summary>
    private static async ValueTask TickArenaAsync(GameContext gameContext, MobaArena arena, List<Player> champions)
    {
        if (champions.Count == 0)
        {
            if (arena.FountainLastChampionUtc != DateTime.MinValue && (DateTime.UtcNow - arena.FountainLastChampionUtc).TotalSeconds > 60)
            {
                Reset(arena);
                arena.FountainLastChampionUtc = DateTime.MinValue;
            }

            return;
        }

        arena.FountainLastChampionUtc = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var seconds = arena.FountainLastTickUtc == DateTime.MinValue ? 1.0 : Math.Clamp((now - arena.FountainLastTickUtc).TotalSeconds, 0.05, 2.5);
        arena.FountainLastTickUtc = now;

        for (var i = 0; i < PointCount; i++)
        {
            var channelers = new List<Player>();
            foreach (var champion in champions)
            {
                if (Signals.TryGetValue(champion, out var signal) && signal.Active)
                {
                    var fresh = (now - signal.LastUtc).TotalSeconds <= SignalSeconds;
                    if (!fresh || !champion.IsAlive || FountainInReach(champion) < 0)
                    {
                        signal.Active = false;
                        await champion.InvokeViewPlugInAsync<IMobaChannelPlugIn>(p => p.ShowChannelAsync(KindFountain, 0)).ConfigureAwait(false);
                    }
                    else if (FountainInReach(champion) == i)
                    {
                        channelers.Add(champion);
                    }
                }
            }

            var state = arena.FountainStates[i];
            var blue = channelers.Any(p => MobaTeams.GetTeam(p) == MobaTeam.Blue);
            var red = channelers.Any(p => MobaTeams.GetTeam(p) == MobaTeam.Red);
            var captured = state.Advance(seconds, blue, red);

            foreach (var channeler in channelers)
            {
                var team = MobaTeams.GetTeam(channeler);
                var remaining = state.Contested || team == state.Owner
                    ? 0
                    : (int)Math.Round((state.Required - state.ProgressOf(team)) * 1000);
                if (captured != MobaTeam.None)
                {
                    remaining = 0;
                }

                var ms = remaining;
                await channeler.InvokeViewPlugInAsync<IMobaChannelPlugIn>(p => p.ShowChannelAsync(KindFountain, ms)).ConfigureAwait(false);
            }

            if (channelers.Count > 0)
            {
                gameContext.LoggerFactory.CreateLogger(typeof(MobaFountains)).LogInformation(
                    "[MOBA-FOUNTAIN] fountain {Index}: owner={Owner} blue={Blue:F1}s red={Red:F1}s contested={Contested} channelers={Count}",
                    i,
                    state.Owner,
                    state.BlueProgress,
                    state.RedProgress,
                    state.Contested,
                    channelers.Count);
            }

            if (captured != MobaTeam.None)
            {
                var message = $"[MOBA] ¡El equipo {(captured == MobaTeam.Blue ? "azul" : "rojo")} capturó {Names[i]}!";
                foreach (var champion in champions)
                {
                    await champion.ShowBlueMessageAsync(message).ConfigureAwait(false);
                }
            }

            if (state.Owner != MobaTeam.None && i < Count)
            {
                arena.FountainHealClock[i] += seconds;
                while (arena.FountainHealClock[i] >= 1.0)
                {
                    arena.FountainHealClock[i] -= 1.0;
                    Heal(champions, arena.MapNumber, i, state.Owner);
                }
            }
            else
            {
                arena.FountainHealClock[i] = 0;
            }
        }
    }

    private static void Heal(IEnumerable<Player> champions, int mapNumber, int index, MobaTeam owner)
    {
        foreach (var champion in champions)
        {
            if (MobaTeams.GetTeam(champion) != owner
                || !champion.IsAlive
                || champion.Attributes is not { } attributes
                || Distance(champion.Position.X, champion.Position.Y, PositionOf(mapNumber, index)) > HealRadius)
            {
                continue;
            }

            var maximum = attributes[Stats.MaximumHealth];
            attributes[Stats.CurrentHealth] = (float)Math.Min(maximum, attributes[Stats.CurrentHealth] + (maximum * HealFraction));
        }
    }

    private static double Distance(int x, int y, (byte X, byte Y) centre)
        => Math.Sqrt(Math.Pow(x - centre.X, 2) + Math.Pow(y - centre.Y, 2));

    private sealed class Signal
    {
        public bool Active;

        public DateTime LastUtc;
    }
}
