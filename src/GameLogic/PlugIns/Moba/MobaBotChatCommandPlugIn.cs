// <copyright file="MobaBotChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Dev command <c>/mobabot &lt;blue|red&gt; &lt;class|all&gt; [count]</c>: spawns
/// server-driven champion bots near the caller for skill / balance testing. They walk to
/// the nearest enemy and cycle their loadout; watch the <c>[MOBA-DMG]</c> log.
/// <c>/mobabotclear</c> removes them.
/// <para>
/// Shorthand for a quick 1v1: <c>/mobabot &lt;class1&gt; &lt;class2&gt;</c> (neither arg a
/// team keyword) spawns <c>class1</c> on blue against <c>class2</c> on red in one call, e.g.
/// <c>/mobabot bk sm</c>.
/// </para>
/// </summary>
[Guid("3D9A6E82-1B47-4C05-8F62-9A0E7C3B1D54")]
[PlugIn]
[Display(Name = "MOBA: spawn test bots", Description = "Dev command '/mobabot <blue|red> <class|all> [count]' or '/mobabot <class1> <class2>' for a quick 1v1.")]
[ChatCommandHelp(Command, "Spawn MOBA champion test bots: /mobabot <blue|red> <class|all> [count], or /mobabot <class1> <class2> for a quick 1v1", typeof(MobaBotChatCommandArgs), CharacterStatus.GameMaster)]
public class MobaBotChatCommandPlugIn : ChatCommandPlugInBase<MobaBotChatCommandArgs>
{
    private const string Command = "/mobabot";

    /// <summary>One representative class per family (Wizard, BK, HE, MG, LE, Summoner, RF).</summary>
    internal static readonly byte[] AllFamilies = { 0, 6, 11, 12, 17, 20, 24 };


    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <summary>Resolves a class alias (or raw number) to a character-class number.</summary>
    /// <param name="value">The alias or number.</param>
    /// <returns>The class number, or <c>null</c>.</returns>
    internal static byte? ResolveClassNumber(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "dw" or "wizard" or "darkwizard" => 0,
        "sm" or "soulmaster" => 2,
        "gm" or "grandmaster" => 3,
        "dk" or "knight" or "darkknight" => 4,
        "bk" or "bladeknight" => 6,
        "bm" or "blademaster" => 7,
        "fe" or "elf" or "fairyelf" => 8,
        "me" or "muse" or "museelf" => 10,
        "he" or "highelf" => 11,
        "mg" or "magicgladiator" or "gladiator" => 12,
        "dl" or "darklord" or "lord" => 16,
        "le" or "lordemperor" => 17,
        "sum" or "summoner" => 20,
        "bs" or "bloodysummoner" => 22,
        "dim" or "dimensionmaster" => 23,
        "rf" or "ragefighter" or "rage" => 24,
        "fm" or "fistmaster" => 25,
        _ => byte.TryParse(value, out var n) ? n : (byte?)null,
    };

    /// <summary>Team keywords accepted by <see cref="MobaBotChatCommandArgs.ResolveTeam"/> - anything else in that slot is a class alias for the 1v1 shorthand.</summary>
    private static bool IsTeamKeyword(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "blue" or "b" or "azul" or "red" or "r" or "rojo" => true,
        _ => false,
    };

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, MobaBotChatCommandArgs arguments)
    {
        // Shorthand for a quick 1v1: /mobabot <class1> <class2> - neither slot is "blue"/"red",
        // so treat them as class1 (blue) vs class2 (red) instead of team+class.
        if (!IsTeamKeyword(arguments.Team)
            && ResolveClassNumber(arguments.Team) is { } blueClass
            && ResolveClassNumber(arguments.Class) is { } redClass)
        {
            var blueSpawned = await SpawnAsync(player, MobaTeam.Blue, new[] { blueClass }).ConfigureAwait(false);
            var redSpawned = await SpawnAsync(player, MobaTeam.Red, new[] { redClass }).ConfigureAwait(false);
            await player.ShowBlueMessageAsync(
                $"[mobabot] duelo 1v1: {blueSpawned} azul vs {redSpawned} rojo. /mobabotclear para terminar.").ConfigureAwait(false);
            return;
        }

        var team = arguments.ResolveTeam();

        var classNumbers = string.Equals(arguments.Class?.Trim(), "all", StringComparison.OrdinalIgnoreCase)
            ? AllFamilies.ToList()
            : Enumerable.Repeat(ResolveClassNumber(arguments.Class) ?? byte.MaxValue, Math.Clamp(arguments.Count, 1, 8)).ToList();

        if (classNumbers.Contains(byte.MaxValue))
        {
            await player.ShowBlueMessageAsync("[mobabot] Clase desconocida. Ej: rf, sum, dw, dk, fe, mg, dl, o 'all'.").ConfigureAwait(false);
            return;
        }

        var spawned = await SpawnAsync(player, team, classNumbers).ConfigureAwait(false);
        var origin = MobaWaveSpawner.LaneWaypointsFor(player.CurrentMap?.MapId ?? MobaMapVariant.ClassicNumber, team)[0];
        await player.ShowBlueMessageAsync($"[mobabot] {spawned} bot(s) {team} en el spawn de creeps ~({origin.X},{origin.Y}); marchan por el carril. Mirá con: /move {player.SelectedCharacter?.Name} 200 116 128").ConfigureAwait(false);
    }

    private static readonly int[] LaneOrder = { MobaLayout.MidLane, 0, 2 };

    /// <summary>The "lane" number that makes a bot the jungler of its team (<see cref="MobaBotRole.Jungle"/>).</summary>
    internal const int JungleLane = 3;

    /// <summary>Spawns the given classes as bots on a team, near the caller.</summary>
    /// <param name="caller">The GM running the command.</param>
    /// <param name="team">The team.</param>
    /// <param name="classNumbers">The character-class numbers to spawn.</param>
    /// <param name="lanes">The lane of each bot (same order as the classes); by default they are spread over mid, top and bot.</param>
    /// <param name="arena">The map instance the bots play on; by default the one the caller plays on.</param>
    /// <returns>The number of bots spawned.</returns>
    internal static async ValueTask<int> SpawnAsync(Player caller, MobaTeam team, IReadOnlyList<byte> classNumbers, IReadOnlyList<int>? lanes = null, GameMap? arena = null)
    {
        var config = caller.GameContext.Configuration;

        // Spawn at the team's own creep-spawn end of the lane; the bot brain then marches
        // the lane waypoints toward the enemy creep spawn, so the fight develops down the
        // lane like a real match.
        var spawned = 0;
        for (var i = 0; i < classNumbers.Count; i++)
        {
            // Bots are spread over the lanes: mid, top, bot, mid, ...
            var requested = lanes is not null && i < lanes.Count ? lanes[i] : LaneOrder[i % LaneOrder.Length];
            var role = requested == JungleLane ? MobaBotRole.Jungle : MobaBotRole.Lane;
            var lane = role == MobaBotRole.Jungle ? MobaLayout.MidLane : requested;
            var origin = role == MobaBotRole.Jungle ? MobaLayout.Of(arena ?? caller.CurrentMap).ShopOf(team) : MobaWaveSpawner.LaneWaypointsFor((arena ?? caller.CurrentMap)?.MapId ?? MobaMapVariant.ClassicNumber, team, lane)[0];
            var characterClass = config.CharacterClasses.FirstOrDefault(c => c.Number == classNumbers[i]);
            if (characterClass is null)
            {
                continue;
            }

            // Character names are capped at 10 bytes in the scope packet - a longer name
            // makes INewPlayersInScopePlugIn throw and the bot never renders for anyone.
            var tag = team == MobaTeam.Blue ? "b" : "r";
            var name = $"{tag}{classNumbers[i]}_{((DateTime.UtcNow.Ticks / 1000) % 10000) + i}";
            if (name.Length > 10)
            {
                name = name[..10];
            }

            var clone = await MobaCloneFactory.BuildForClassAsync(caller, characterClass, name, MobaLoadouts.BotPicksFor(characterClass.Number), MobaMapVariant.Of(arena ?? caller.CurrentMap).Number).ConfigureAwait(false);
            var account = caller.PersistenceContext.CreateNew<Account>();
            account.LoginName = $"#bot_{name}";

            // Spread the squad across the lane width (x = origin +/- 6) so they don't all
            // stack on one column; the bot keeps this offset while marching.
            var laneOffset = lanes is not null ? 0 : (((i / LaneOrder.Length) % 3) - 1) * 2;
            var spawn = new Point(
                (byte)Math.Clamp(origin.X + laneOffset, 5, 250),
                (byte)Math.Clamp((int)origin.Y, 5, 250));

            var bot = new MobaBotPlayer(caller.GameContext, team) { BoundMap = arena ?? caller.BoundMap };
            if (await bot.StartMobaAsync(account, clone, spawn, laneOffset, lane, role).ConfigureAwait(false))
            {
                spawned++;
            }
        }

        return spawned;
    }
}
