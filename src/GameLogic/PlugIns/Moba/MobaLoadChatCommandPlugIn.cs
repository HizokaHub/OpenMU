// <copyright file="MobaLoadChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Capacity test <c>/mobacarga &lt;n&gt; | stop</c> (2026-12-17): keeps <c>n</c> matches of 5 bots vs 5 bots running, each on its own instance of
/// the arena, and logs every 10 seconds how much of the machine the server uses and how late the creep AI runs (<c>[MOBA-CARGA]</c>).
/// It also runs without a client, from a job file (<see cref="MobaHeadlessJobsPlugIn"/>).
/// </summary>
[Guid("8B1D4F27-9C3A-4E65-A1F8-6D2B70C49E13")]
[PlugIn]
[System.ComponentModel.DataAnnotations.Display(Name = "MOBA: load test", Description = "Dev command '/mobacarga <matches> | stop' - runs several bot matches at once and logs the load.")]
[ChatCommandHelp(Command, "Run n bot matches (5v5) at once and log the server load: /mobacarga <n> | stop", null, CharacterStatus.GameMaster)]
public class MobaLoadChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/mobacarga";
    private const int MaximumMatches = 40;

    private static readonly List<GameMap> Arenas = new();
    private static readonly int[] Lanes = { 0, MobaLayout.MidLane, MobaLayout.MidLane, 2, 2 };
    private static CancellationTokenSource? _report;

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var argument = command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault();
        var context = player.GameContext;
        var logger = context.LoggerFactory.CreateLogger<MobaLoadChatCommandPlugIn>();
        if (string.Equals(argument, "stop", StringComparison.OrdinalIgnoreCase))
        {
            await StopAsync(context).ConfigureAwait(false);
            logger.LogInformation("[MOBA-CARGA] stopped.");
            await player.ShowBlueMessageAsync("[mobacarga] Detenido.").ConfigureAwait(false);
            return;
        }

        if (!int.TryParse(argument, out var wanted) || wanted is < 1 or > MaximumMatches)
        {
            await player.ShowBlueMessageAsync($"[mobacarga] Uso: /mobacarga <1-{MaximumMatches}> | stop").ConfigureAwait(false);
            return;
        }

        // adds or removes matches until there are as many as asked for
        while (Arenas.Count > wanted)
        {
            var last = Arenas[^1];
            Arenas.RemoveAt(Arenas.Count - 1);
            await CloseAsync(last, context).ConfigureAwait(false);
        }

        while (Arenas.Count < wanted)
        {
            var map = await context.CreateInstanceMapAsync(MobaCloneFactory.ArenaMapNumber).ConfigureAwait(false)
                ?? throw new InvalidOperationException("no se pudo crear la arena");
            Arenas.Add(map);
            await MobaArenaBoot.EnsureAsync(map, context).ConfigureAwait(false);
            MobaBotObjectives.Reset(MobaArena.Of(map));
            foreach (var team in new[] { MobaTeam.Red, MobaTeam.Blue })
            {
                var families = MobaBotChatCommandPlugIn.AllFamilies.OrderBy(_ => Random.Shared.Next()).Take(Lanes.Length).ToList();
                await MobaBotChatCommandPlugIn.SpawnAsync(player, team, families, Lanes, map).ConfigureAwait(false);
            }

            MobaWavePeriodicSpawner.Start(map, context, TimeSpan.FromSeconds(50));
        }

        if (_report is { } previous)
        {
            await previous.CancelAsync().ConfigureAwait(false);
        }

        _report = new CancellationTokenSource();
        _ = ReportAsync(wanted, logger, _report.Token);
        logger.LogInformation("[MOBA-CARGA] {Matches} match(es) running.", wanted);
        await player.ShowBlueMessageAsync($"[mobacarga] {wanted} partida(s) 5v5 de bots en marcha. Mira [MOBA-CARGA] en el registro.").ConfigureAwait(false);
    }

    private static async ValueTask StopAsync(IGameContext context)
    {
        if (_report is { } previous)
        {
            await previous.CancelAsync().ConfigureAwait(false);
        }

        _report = null;
        foreach (var map in Arenas)
        {
            await CloseAsync(map, context).ConfigureAwait(false);
        }

        Arenas.Clear();
    }

    private static async ValueTask CloseAsync(GameMap map, IGameContext context)
    {
        MobaWavePeriodicSpawner.Stop(map);
        await MobaArenaBoot.TearDownAsync(map, context).ConfigureAwait(false);
    }

    private static async Task ReportAsync(int matches, ILogger logger, CancellationToken cancellationToken)
    {
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var clock = Stopwatch.StartNew();
        MobaPerf.Reset();
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                process.Refresh();
                var used = process.TotalProcessorTime;
                var percent = (used - cpu).TotalMilliseconds / clock.Elapsed.TotalMilliseconds / Environment.ProcessorCount * 100;
                cpu = used;
                clock.Restart();
                var perf = MobaPerf.TakeInterval();
                var bots = MobaBotPlayer.All.Count(b => Arenas.Contains(b.CurrentMap!));
                logger.LogInformation(
                    "[MOBA-CARGA] matches={Matches} bots={Bots} cpu={Cpu:F1}% ramMB={Ram} ticks={Ticks} lateAvgMs={LateAvg:F1} lateMaxMs={LateMax:F0} overruns={Overruns}",
                    matches,
                    bots,
                    percent,
                    process.WorkingSet64 / 1048576,
                    perf.Ticks,
                    perf.LatencyAvgMs,
                    perf.LatencyMaxMs,
                    perf.Overruns);
            }
        }
        catch (OperationCanceledException)
        {
            // stopped or restarted with another number of matches
        }
    }
}
