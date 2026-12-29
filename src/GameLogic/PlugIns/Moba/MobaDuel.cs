// <copyright file="MobaDuel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Pathfinding;

/// <summary>Who drinks potions in a balance duel.</summary>
public enum MobaDuelDrinking
{
    /// <summary>Both duelists.</summary>
    Both,

    /// <summary>Nobody.</summary>
    None,

    /// <summary>Only the first class of each cross (with mirror crosses it measures what drinking is worth).</summary>
    OnlyFirst,
}

/// <summary>Who chains combos in a balance duel.</summary>
public enum MobaDuelCombos
{
    /// <summary>Both duelists.</summary>
    Both,

    /// <summary>Nobody: they hold one skill and then the next.</summary>
    None,

    /// <summary>Only the first class of each cross (with a mirror cross it measures what the combo is worth).</summary>
    OnlyFirst,
}

/// <summary>Who takes two weapons instead of weapon and shield in the duels (Blade Knight and Magic Gladiator).</summary>
public enum MobaDuelHands
{
    /// <summary>Everybody takes the shield.</summary>
    Shield,

    /// <summary>Everybody who can takes two weapons.</summary>
    TwoWeapons,

    /// <summary>Only the first class of each cross takes two weapons.</summary>
    OnlyFirst,
}

/// <summary>The pets of the inventory (Dark Horse and Dark Raven) a duelist buys.</summary>
public enum MobaDuelPets
{
    /// <summary>Both.</summary>
    Both,

    /// <summary>None: that gold goes to gear.</summary>
    None,

    /// <summary>Only the Dark Horse.</summary>
    Horse,

    /// <summary>Only the Dark Raven.</summary>
    Raven,
}

/// <summary>What a duel run should measure.</summary>
/// <param name="Pairs">The pairs of classes (a mirror is a pair of the same class).</param>
/// <param name="Duels">The duels of every pair.</param>
/// <param name="Plain">Whether to run the pass without items.</param>
/// <param name="FullT3">Whether to run the pass with the full tier 3 build.</param>
/// <param name="Level">The champion level of both duelists.</param>
/// <param name="Parallel">How many duels run at once (each in its own corner of the arena).</param>
public sealed record MobaDuelRequest(IReadOnlyList<(byte A, byte B)> Pairs, int Duels, bool Plain, bool FullT3, int Level, int Parallel, bool Real = false);

/// <summary>
/// 1v1 duels between the classes (2026-11-13), without a client: two bots with the real bot AI (rotation of skills, combo, buffs, walking in and
/// kiting; see <c>MobaBotPlayer.Duel.cs</c>) fight at level 30 with every skill at rank 5, in a quiet corner of the arena. Every cross of the classes
/// is repeated and the wins, the length and the life left are written to <c>duelos_*.json</c> (see <c>tools/informe_duelos.py</c>). The goal of the
/// balance is 4-6 wins of 10 in every cross. Started with <c>/mobaduel</c>.
/// </summary>
public static class MobaDuel
{
    /// <summary>The seven classes of the review (the third job of every family).</summary>
    public static readonly byte[] MainClasses = { 3, 6, 11, 12, 16, 20, 24 };

    // The corner of a duel: 12x10 when they move (kiting, jumps); static duels fight two tiles apart, so a smaller one holds them and the arena fits more of them.
    private static int RectWidth => Static ? 10 : 12;

    private static int RectHeight => Static ? 8 : 10;
    private const int SeparationTiles = 6;

    /// <summary>Distance of the static duels: every class reaches at this distance (the melee ones hit from two tiles).</summary>
    private const int StaticSeparationTiles = 2;

    /// <summary>
    /// How far from the center of a corner no monster may stand (a duelist that kites backs off several tiles: in the first full matrix a Stone Golem
    /// of a jungle camp 19 tiles away killed a Grand Master).
    /// </summary>
    private static int MonsterFreeRadius => Static ? 8 : 12;
    private const double TimeoutSeconds = 120;

    /// <summary>Maximum length of the buff preparation phase before the blows.</summary>
    private const double BuffPhaseMaxSeconds = 20;
    private const int CarrierLife = 20;
    private static readonly TimeSpan ReleaseDelay = TimeSpan.FromSeconds(15);

    private static readonly ConcurrentDictionary<MobaBotPlayer, ConcurrentDictionary<int, long>> Damage = new();

    /// <summary>The damage a duelist took from something that is not its opponent (a jungle monster, a minion, a tower), per duelist.</summary>
    private static readonly ConcurrentDictionary<MobaBotPlayer, long> Foreign = new();

    /// <summary>
    /// What happens around the damage of every duelist (2026-11-20, to find which channels of the kits F10 does not see): hits and their size per skill
    /// (a DoT / passive bolt has the key 10000 + skill), heals, reflected damage, what the mitigation, the per-hit cap and the burst brake cut, and
    /// where the duelist stood and how long it was disabled.
    /// </summary>
    private static readonly ConcurrentDictionary<MobaBotPlayer, DuelStats> Measures = new();
    private static int _running;
    private static int _cancel;
    private static int _nameCounter;

    /// <summary>Gets a value indicating whether a duel run is going on.</summary>
    public static bool IsRunning => Volatile.Read(ref _running) == 1;

    /// <summary>Gets or sets who drinks potions in the duels of the real build (<c>/mobaf10 beber on|off|uno</c>; the other modes measure what the potions are worth).</summary>
    public static MobaDuelDrinking Drinking { get; set; } = MobaDuelDrinking.Both;

    /// <summary>Gets or sets who chains combos in the duels (<c>/mobaf10 combobot on|off|uno</c>).</summary>
    public static MobaDuelCombos Combos { get; set; } = MobaDuelCombos.Both;

    /// <summary>
    /// Gets or sets who fights with two weapons instead of weapon and shield, among the Blade Knights and Magic Gladiators of the real build
    /// (<c>/mobaf10 manos escudo|doble|uno</c>; with mirror crosses "uno" measures one option against the other).
    /// </summary>
    public static MobaDuelHands Hands { get; set; } = MobaDuelHands.Shield;

    /// <summary>
    /// Gets or sets the element of the "everything matters" test which the first class of each cross has bigger, and by how much (<c>/mobaf10 sonda element step</c>,
    /// <c>/mobaf10 sonda no</c>). With mirror crosses a fair duel is 50 %, so what moves away from it is what the element is worth.
    /// </summary>
    public static (string Element, double Step)? Probe { get; set; }

    /// <summary>Gets or sets a value indicating whether the report says what 10 % of every element is worth to each duelist in the model (<c>/mobaf10 analisis on|off</c>).</summary>
    public static bool AnalyzeElements { get; set; }

    /// <summary>
    /// Gets or sets the gold the duelists of the real build spend instead of the gold of <see cref="MobaTypicalBuild"/> (<c>/mobaf10 oro v|no</c>), to see what each
    /// class buys with another income.
    /// </summary>
    public static int? GoldOverride { get; set; }

    /// <summary>Gets or sets the pets of the inventory the first class of each cross buys (<c>/mobaf10 mascotas first second</c>; only the Dark Lord has them).</summary>
    public static MobaDuelPets FirstPets { get; set; } = MobaDuelPets.Both;

    /// <summary>Gets or sets the pets of the inventory the second class of each cross buys.</summary>
    public static MobaDuelPets SecondPets { get; set; } = MobaDuelPets.Both;

    /// <summary>
    /// Gets or sets a value indicating whether the duelists take the WHOLE kit of their class at rank 5 (the old way) instead of what a champion really takes into the
    /// arena: the 4 default attacks plus the buffs of the class (Teleport of the Soul Master included). Default <see langword="false"/> since 2026-11-24: the duels with the
    /// whole kit measured something nobody plays (17 skills of the Magic Gladiator in a fight, Plasma Storm without Fenrir).
    /// </summary>
    public static bool FullKit { get; set; }

    private static bool _jungleWasRunning;
    private static bool _turretsWereUp;
    private static bool _nexusesWereUp;

    /// <summary>
    /// Gets or sets a value indicating whether the duelists fight WITHOUT MOVING (default <see langword="true"/> since 2026-11-24): they start two tiles apart, in reach of
    /// every class, and neither kites, jumps, rushes nor walks in. Mobility is gameplay, not balance: the first duels rewarded whoever hit and backed away (the rival follows
    /// and loses time), which nobody can do for a whole fight in a real match, so the class that kites best always won.
    /// </summary>
    public static bool Static { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the duelists may carry skills that control (stun, freeze, sleep). Default <see langword="false"/>: the balance duels measure
    /// damage against life; control is judged apart (the first duels left a Dark Lord stunned two thirds of the fight).
    /// </summary>
    public static bool Utility { get; set; }

    /// <summary>The hand-picked attacks of the duelists, by class (2026-11-25). The Blade Knight's three combo stages (Cyclone, Twisting Slash, Death Stab) are all in.</summary>
    private static readonly Dictionary<byte, short[]> HandPicks = new()
    {
        [3] = new short[] { 38, 39, 3, 9 },          // Grand Master: Decay, Ice Storm, Lightning, Evil Spirit
        [6] = new short[] { 43, 41, 42, 22 },        // Blade Knight: Death Stab, Twisting Slash, Rageful Blow, Cyclone
        [11] = new short[] { 24, 51, 235, 52 },      // High Elf: Triple Shot, Ice Arrow, Multi-Shot, Penetration
        [12] = new short[] { 237, 236, 3, 14 },      // Magic Gladiator: Gigantic Storm, Flame Strike, Lightning, Inferno
        [16] = new short[] { 61, 66, 65, 78 },       // Lord Emperor: Fire Burst, Force Wave, Electric Spike, Fire Scream (Chaotic Diseier 238 is learned in the master tree at level 5: the duels are calibrated with Force Wave only, then tested with the horse and Chaotic)
        [20] = new short[] { 225, 224, 223, 230 },     // Summoner: Pollution, Requiem, Explosion ("Fire Beast" in the tree), Lightning Shock (the designer, 2026-11-25)
        [24] = new short[] { 265, 264, 263, 270 },   // Rage Fighter: Dragon Slasher, Dragon Roar, Dark Side, Phoenix Shot (Chain Drive 262 swapped out by the designer, 2026-11-25)
    };

    /// <summary>
    /// The four attacks a duelist takes: the default attacks for the classes of combos (Blade Knight, Magic Gladiator: their stages need those skills), and for the others
    /// the four with the most damage per second of the skills a player can pick, without controls (unless <see cref="Utility"/>), buffs, summons or the Plasma Storm.
    /// </summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="classNumber">The class.</param>
    /// <returns>The skill numbers.</returns>
    public static IReadOnlyList<short> PicksFor(DataModel.Configuration.GameConfiguration configuration, byte classNumber)
    {
        var defaults = MobaLoadouts.BotPicksFor(classNumber);

        // The four attacks chosen BY HAND by the designer on 2026-11-25 (they replace the automatic ranking below, which let Stun #67 into the Elf and Ice Storm into the
        // Grand Master). They are the attacks a player of the class really takes into a fight; the controls among them (Ice Arrow, Ice Storm, Ice) stay on purpose.
        // A third class (Blade Master, Fist Master...) takes the attacks of the class of its family which the duels are calibrated with.
        if (HandPicks.TryGetValue(classNumber, out var chosen) || HandPicks.TryGetValue(MobaPractice.DuelClassOf(MobaPassives.FamilyOf(classNumber)), out chosen))
        {
            return chosen;
        }

        if (classNumber is 4 or 6 or 7 or 12 or 13)   // Knight and Magic Gladiator families
        {
            return defaults;
        }

        var ranked = new List<(short Number, double Dps)>();
        foreach (var number in MobaLoadouts.SelectableFor(classNumber))
        {
            if (number == 76 || MobaLoadouts.IsBuff(number) || configuration.Skills.FirstOrDefault(sk => sk.Number == number) is not { } skill
                || (int)skill.SkillType > (int)DataModel.Configuration.SkillType.AreaSkillExplicitTarget)
            {
                continue;
            }

            var controls = skill.MagicEffectDef?.PowerUpDefinitions.Any(p => p.TargetAttribute is { } t && (t == Stats.IsStunned || t == Stats.IsFrozen || t == Stats.IsAsleep)) == true;
            if (controls && !Utility)
            {
                continue;
            }

            var flat = MobaSkillDamage.FlatDamageOf(number, 5);
            if (flat > 0)
            {
                ranked.Add((number, flat / Math.Max(0.5, MobaCooldowns.SecondsOf(number, 5))));
            }
        }

        var picks = ranked.OrderByDescending(r => r.Dps).Take(MobaLoadouts.BotSkillCount).Select(r => r.Number).ToList();
        return picks.Count == MobaLoadouts.BotSkillCount ? picks : defaults;
    }

    /// <summary>Asks the run to stop after the duels in progress.</summary>
    public static void Cancel() => Interlocked.Exchange(ref _cancel, 1);

    /// <summary>All the pairs of the given classes (every class against every other, and every class against itself).</summary>
    /// <param name="classes">The classes.</param>
    /// <returns>The pairs.</returns>
    public static IReadOnlyList<(byte A, byte B)> AllPairs(IReadOnlyList<byte> classes)
    {
        var pairs = new List<(byte, byte)>();
        for (var i = 0; i < classes.Count; i++)
        {
            for (var j = i; j < classes.Count; j++)
            {
                pairs.Add((classes[i], classes[j]));
            }
        }

        return pairs;
    }

    /// <summary>Runs the duels and writes one JSON report per pass.</summary>
    /// <param name="gm">The game master in the arena (gives the game context).</param>
    /// <param name="request">What to measure.</param>
    /// <returns>The paths of the reports.</returns>
    public static async ValueTask<IReadOnlyList<string>> RunAsync(Player gm, MobaDuelRequest request)
    {
        if (Interlocked.Exchange(ref _running, 1) == 1)
        {
            throw new InvalidOperationException("Ya hay una tanda de duelos corriendo.");
        }

        Interlocked.Exchange(ref _cancel, 0);
        var map = gm.CurrentMap;
        var logger = gm.Logger;
        var reports = new List<string>();
        try
        {
            if (!gm.IsMobaClone || map is null)
            {
                throw new InvalidOperationException("Solo dentro de una partida MOBA.");
            }

            if (MobaSkillProbe.IsRunning)
            {
                throw new InvalidOperationException("Hay una prueba de skills corriendo.");
            }

            await MobaBotPlayer.ClearAllAsync(map).ConfigureAwait(false);

            // The jungle camps take whole stretches of the arena out of the corners for the duels (a radius free of monsters is asked): the camps are removed for the run
            // (2026-11-24: 16 corners became many more) and put back when it ends.
            // The turrets, the nexuses and the inhibitors shoot at the duelists and take the lanes out of the corners (2026-11-24, balance tests only): they go away for the
            // run and come back when it ends, if they were there.
            _turretsWereUp = MobaStructureSpawner.HasTurrets(map);
            _nexusesWereUp = MobaStructureSpawner.HasNexuses(map);
            if (_turretsWereUp)
            {
                await MobaStructureSpawner.RemoveTurretsAsync(map).ConfigureAwait(false);
            }

            if (_nexusesWereUp)
            {
                await MobaStructureSpawner.RemoveInhibitorsAsync(map).ConfigureAwait(false);
                await MobaStructureSpawner.RemoveNexusesAsync(map).ConfigureAwait(false);
            }

            _jungleWasRunning = MobaJungle.IsRunning(map);
            if (_jungleWasRunning)
            {
                await MobaJungle.ExtinguishAsync(map).ConfigureAwait(false);
            }

            MobaTelemetry.ProbeObserver = OnHit;
            MobaTelemetry.HealObserver = OnHeal;
            MobaTelemetry.ReflectObserver = OnReflect;
            MobaDefense.StageObserver = OnStage;

            var slots = FindSlots(map, request.Parallel);
            logger.LogInformation("[MOBA-DUEL] estatico={Static} utilidad={Utility} kit={Kit}", Static, Utility, FullKit ? "completo" : "4 + buffs");
            foreach (var classNumber in MainClasses)
            {
                logger.LogInformation("[MOBA-DUEL] picks clase {Class}: {Picks}", classNumber, string.Join(", ", PicksFor(gm.GameContext.Configuration, classNumber).Select(n => $"{gm.GameContext.Configuration.Skills.FirstOrDefault(sk => sk.Number == n)?.Name}#{n}")));
            }

            logger.LogInformation("[MOBA-DUEL] {Slots} rincones libres para {Wanted} duelos a la vez.", slots.Count, request.Parallel);
            if (slots.Count == 0)
            {
                throw new InvalidOperationException("No encontré ningún rincón libre de la arena para los duelos.");
            }

            // Pass kinds: 0 = no items, 1 = the full T3 build, 2 = the REAL build of the level (2026-11-25): the skill ranks the points of that level buy and the gear a typical
            // champion can have bought with its gold (MobaTypicalBuild: the economy report's average profile, the buying order of the bots, mixed tiers, wings and pets).
            var passes = new List<int>();
            if (request.Real)
            {
                passes.Add(2);
            }

            if (request.Plain)
            {
                passes.Add(0);
            }

            if (request.FullT3)
            {
                passes.Add(1);
            }

            foreach (var pass in passes)
            {
                var path = await RunPassAsync(gm, map, request, slots, pass).ConfigureAwait(false);
                reports.Add(path);
                if (Volatile.Read(ref _cancel) == 1)
                {
                    break;
                }
            }

            return reports;
        }
        finally
        {
            MobaTelemetry.ProbeObserver = null;
            MobaTelemetry.HealObserver = null;
            MobaTelemetry.ReflectObserver = null;
            MobaDefense.StageObserver = null;
            Damage.Clear();
            Measures.Clear();
            if (map is not null)
            {
                await MobaBotPlayer.ClearAllAsync(map).ConfigureAwait(false);
            }

            if (map is not null && _turretsWereUp)
            {
                _turretsWereUp = false;
                await MobaStructureSpawner.SpawnTurretsAsync(map, gm.GameContext).ConfigureAwait(false);
            }

            if (map is not null && _nexusesWereUp)
            {
                _nexusesWereUp = false;
                await MobaStructureSpawner.SpawnNexusesAsync(map, gm.GameContext).ConfigureAwait(false);
                await MobaStructureSpawner.SpawnInhibitorsAsync(map, gm.GameContext).ConfigureAwait(false);
            }

            if (map is not null && _jungleWasRunning)
            {
                _jungleWasRunning = false;
                await MobaJungle.EnsureStartedAsync(map, gm.GameContext).ConfigureAwait(false);
            }

            Interlocked.Exchange(ref _running, 0);
        }
    }

    private sealed record Job(int Index, (byte A, byte B) Pair, int Number);

    private sealed record DuelRow(
        string Winner,
        double Seconds,
        double ALeft,
        double BLeft,
        Dictionary<int, long> ADamage,
        Dictionary<int, long> BDamage,
        int APieces,
        int BPieces,
        long AForeign = 0,
        long BForeign = 0,
        int[]? ABuffs = null,
        int[]? BBuffs = null,
        double PrepSeconds = 0,
        Dictionary<string, object?>? AStat = null,
        Dictionary<string, object?>? BStat = null,
        int[]? APotions = null,
        int[]? BPotions = null);

    /// <summary>The measurements of one duelist during the blows (see <see cref="Measures"/>).</summary>
    private sealed class DuelStats
    {
        /// <summary>Per skill key: count, damage, raw damage (before mitigation), hits with a raw value, crits, sum of the distance.</summary>
        public ConcurrentDictionary<int, long[]> Hits { get; } = new();

        public ConcurrentDictionary<string, double> Heal { get; } = new();

        public double ReflectDealt;

        /// <summary>Hits taken, damage in, after the mitigation, after the per-hit cap, after the burst brake.</summary>
        public double[] Stage { get; } = new double[5];

        public int Samples;

        /// <summary>Samples with the opponent within 2, 4, 6 tiles and farther.</summary>
        public int[] Dist { get; } = new int[4];

        public int Disabled;

        public int Slowed;

        public int LowMana;

        /// <summary>The live damage-taken factor against champions when the fight began, and the worn pieces which put one on it.</summary>
        public double TakenStart = 1;

        public string[] TakenSources = Array.Empty<string>();

        /// <summary>What 10 % of every element is worth to the duelist, if asked for (see <see cref="AnalyzeElements"/>).</summary>
        public Dictionary<string, double[]>? Elements;
    }

    /// <summary>The worn pieces whose native data cut the damage taken (the wings are left out: under F10 their absorption does not count between champions).</summary>
    private static string[] TakenSourcesOf(MobaBotPlayer bot)
        => (bot.Inventory?.EquippedItems ?? Enumerable.Empty<MUnique.OpenMU.DataModel.Entities.Item>())
            .Where(item => item.Definition is not null && item.ItemSlot != InventoryConstants.WingsSlot)
            .SelectMany(item => item.Definition!.BasePowerUpAttributes
                .Where(p => p.TargetAttribute == Stats.DamageReceiveDecrement)
                .Select(_ => $"{item.Definition!.Name} (base)")
                .Concat(item.ItemOptions
                    .Where(o => o.ItemOption?.PowerUpDefinition?.TargetAttribute == Stats.DamageReceiveDecrement)
                    .Select(_ => $"{item.Definition!.Name} (opcion)")))
            .OrderBy(text => text, StringComparer.Ordinal)
            .ToArray();

    private static DuelStats StatsOf(MobaBotPlayer bot) => Measures.GetOrAdd(bot, _ => new DuelStats());

    private static void OnStage(Player defender, short skill, int rawIn, int afterMit, int afterCap, int afterBrake)
    {
        if (defender is MobaBotPlayer { DuelMode: true } bot)
        {
            var s = StatsOf(bot);
            lock (s.Stage)
            {
                s.Stage[0]++;
                s.Stage[1] += rawIn;
                s.Stage[2] += afterMit;
                s.Stage[3] += afterCap;
                s.Stage[4] += afterBrake;
            }
        }
    }

    private static void OnHeal(Player champion, double amount, string source)
    {
        if (champion is MobaBotPlayer { DuelMode: true } bot)
        {
            var label = source.StartsWith("vamp(", StringComparison.Ordinal) ? "vamp" : source;
            StatsOf(bot).Heal.AddOrUpdate(label, amount, (_, old) => old + amount);
        }
    }

    private static void OnReflect(IAttacker reflector, Player hurt, uint damage)
    {
        if (reflector is MobaBotPlayer { DuelMode: true } bot)
        {
            var s = StatsOf(bot);
            lock (s.Heal)
            {
                s.ReflectDealt += damage;
            }
        }
    }

    private static void Sample(MobaBotPlayer me, MobaBotPlayer foe)
    {
        if (me.Attributes is not { } a || !me.IsAlive || !foe.IsAlive)
        {
            return;
        }

        var s = StatsOf(me);
        var d = foe.GetDistanceTo(me.Position);
        lock (s.Dist)
        {
            s.Samples++;
            s.Dist[d <= 2 ? 0 : d <= 4 ? 1 : d <= 6 ? 2 : 3]++;
            if (a[Stats.IsStunned] > 0 || a[Stats.IsFrozen] > 0 || a[Stats.IsAsleep] > 0)
            {
                s.Disabled++;
            }

            if (a[Stats.MovementSpeedFactor] < 0.9f)
            {
                s.Slowed++;
            }

            if (a[Stats.CurrentMana] < 0.15f * a[Stats.MaximumMana])
            {
                s.LowMana++;
            }
        }
    }

    private static Dictionary<string, object?> Snapshot(MobaBotPlayer bot)
    {
        var s = StatsOf(bot);
        return new Dictionary<string, object?>
        {
            ["hits"] = s.Hits.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.ToArray()),
            ["casts"] = bot.DuelCasts.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            ["heal"] = s.Heal.ToDictionary(kv => kv.Key, kv => Math.Round(kv.Value)),
            ["reflect"] = Math.Round(s.ReflectDealt),
            ["stage"] = s.Stage.Select(v => Math.Round(v)).ToArray(),
            ["samples"] = s.Samples,
            ["dist"] = s.Dist.ToArray(),
            ["disabled"] = s.Disabled,
            ["slowed"] = s.Slowed,
            ["lowMana"] = s.LowMana,
            ["cadence"] = bot.DuelCadence.Select(v => Math.Round(v, 3)).ToArray(),
            ["speed"] = bot.DuelSpeedStates.ToDictionary(kv => kv.Key, kv => kv.Value),
            // the live damage reduction of the equipment and the pets (Angel...; not the wings under F10) against the rival at the END of the duel: the [MOBA-BUILD]
            // line reads it too early
            ["taken"] = MobaF10.DamageTakenFromChampions(bot),
            ["takenStart"] = s.TakenStart,   // the same at the start of the fight, without what only comes up during it (Second Wind)
            ["takenSources"] = s.TakenSources,
            ["elements"] = s.Elements,
            ["f10"] = MobaF10.Enabled ? new[] { MobaF10.DamageFactor(bot), bot.Attributes?[Stats.MaximumHealth] ?? 0, bot.Attributes?[Stats.MaximumShield] ?? 0, MobaF10.DefenseOf(bot).Mitigation, MobaF10.DefenseOf(bot).DamageTaken } : null,
        };
    }

    private static void OnHit(MobaProbeHit hit)
    {
        if (hit.Attacker is MobaBotPlayer { DuelMode: true } bot)
        {
            var perSkill = Damage.GetOrAdd(bot, _ => new ConcurrentDictionary<int, long>());
            perSkill.AddOrUpdate(hit.Skill?.Number ?? 0, hit.Hp + hit.Sd, (_, old) => old + hit.Hp + hit.Sd);

            var isDot = (hit.Attributes & DamageAttributes.Poison) != 0;
            var key = (hit.Skill?.Number ?? 0) + (isDot ? 10000 : 0);
            var row = StatsOf(bot).Hits.GetOrAdd(key, _ => new long[6]);
            lock (row)
            {
                row[0]++;
                row[1] += hit.Hp + hit.Sd;
                if (!isDot && hit.Raw >= 0)
                {
                    row[2] += hit.Raw;
                    row[3]++;
                }

                if (hit.Crit)
                {
                    row[4]++;
                }

                row[5] += (long)Math.Round(hit.Dist * 10);
            }
        }
        else if (hit.Victim is MobaBotPlayer { DuelMode: true } victim)
        {
            // Damage from anything that is not the opponent (a jungle monster, a minion, a tower): the duel is contaminated and the report discards it.
            Foreign.AddOrUpdate(victim, hit.Hp + hit.Sd, (_, old) => old + hit.Hp + hit.Sd);
        }
    }

    private static async ValueTask<string> RunPassAsync(Player gm, GameMap map, MobaDuelRequest request, IReadOnlyList<Point> slots, int t3)
    {
        var passName = t3 == 2 ? $"nivel{request.Level}" : t3 == 1 ? "t3" : "sin_items";
        var logger = gm.Logger;
        var started = DateTime.UtcNow;
        var queue = new ConcurrentQueue<Job>();
        var results = new ConcurrentDictionary<(byte, byte), ConcurrentBag<(int Number, DuelRow Row)>>();
        var total = 0;
        foreach (var pair in request.Pairs)
        {
            for (var n = 0; n < request.Duels; n++)
            {
                queue.Enqueue(new Job(total++, pair, n));
            }
        }

        logger.LogInformation("[MOBA-DUEL] pasada {Pass}: {Total} duelos, {Slots} a la vez.", passName, total, Math.Min(slots.Count, request.Parallel));
        MobaBotPlayer.TakeTickStats();   // start from zero
        var done = 0;

        // The first duel runs alone: the lazy configuration of the shop and the clones is not thread safe.
        if (queue.TryDequeue(out var first))
        {
            await RunJobAsync(gm, map, slots[0], first, t3, request.Level, results).ConfigureAwait(false);
            done++;
        }

        var workers = Enumerable.Range(0, Math.Min(slots.Count, request.Parallel)).Select(i => Task.Run(async () =>
        {
            while (Volatile.Read(ref _cancel) == 0 && queue.TryDequeue(out var job))
            {
                try
                {
                    await RunJobAsync(gm, map, slots[i], job, t3, request.Level, results).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "[MOBA-DUEL] duelo {Index} falló.", job.Index);
                }

                var n = Interlocked.Increment(ref done);
                if (n % 10 == 0)
                {
                    logger.LogInformation("[MOBA-DUEL] pasada {Pass}: {Done}/{Total} duelos ({Seconds:F0} s).", passName, n, total, (DateTime.UtcNow - started).TotalSeconds);
                }
            }
        })).ToList();
        await Task.WhenAll(workers).ConfigureAwait(false);

        var names = gm.GameContext.Configuration.CharacterClasses.ToDictionary(c => c.Number, c => c.Name.ToString());
        var pairs = request.Pairs.Select(pair =>
        {
            var rows = results.TryGetValue(pair, out var bag) ? bag.OrderBy(r => r.Number).Select(r => r.Row).ToList() : new List<DuelRow>();
            return new Dictionary<string, object?>
            {
                ["a"] = pair.A,
                ["b"] = pair.B,
                ["aName"] = names.GetValueOrDefault(pair.A),
                ["bName"] = names.GetValueOrDefault(pair.B),
                ["duels"] = rows.Select(r => new Dictionary<string, object?>
                {
                    ["winner"] = r.Winner,
                    ["seconds"] = Math.Round(r.Seconds, 1),
                    ["aLeft"] = Math.Round(r.ALeft, 3),
                    ["bLeft"] = Math.Round(r.BLeft, 3),
                    ["aDamage"] = r.ADamage,
                    ["bDamage"] = r.BDamage,
                    ["aPieces"] = r.APieces,
                    ["bPieces"] = r.BPieces,
                    ["aForeign"] = r.AForeign,
                    ["bForeign"] = r.BForeign,
                    ["aBuffs"] = r.ABuffs,
                    ["bBuffs"] = r.BBuffs,
                    ["prepSeconds"] = Math.Round(r.PrepSeconds, 1),
                    ["aPotions"] = r.APotions,
                    ["bPotions"] = r.BPotions,
                    ["aX"] = r.AStat,
                    ["bX"] = r.BStat,
                }).ToList(),
            };
        }).ToList();

        var report = new Dictionary<string, object?>
        {
            ["started"] = started.ToString("o"),
            ["seconds"] = Math.Round((DateTime.UtcNow - started).TotalSeconds),
            ["pass"] = passName,
            ["level"] = request.Level,
            ["rank"] = MobaSkills.SkillLevelCap,
            ["duelsPerPair"] = request.Duels,
            ["hands"] = Hands.ToString(),
            ["pets"] = $"{FirstPets}/{SecondPets}",
            ["probe"] = Probe is { } set ? FormattableString.Invariant($"{set.Element} {set.Step}") : null,
            ["timeoutSeconds"] = TimeoutSeconds,
            ["cancelled"] = Volatile.Read(ref _cancel) == 1,
            ["pairs"] = pairs,
        };
        var path = Path.Combine(AppContext.BaseDirectory, $"duelos_{passName}_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true })).ConfigureAwait(false);
        var (tickCount, tickMean, tickSkipped, tickBuckets) = MobaBotPlayer.TakeTickStats();
        logger.LogInformation("[MOBA-DUEL] salud del servidor: {Count} ticks de bots, separacion media {Mean:F0} ms (ideal 280), {Skipped} saltados; <=350 ms {B0}, <=500 {B1}, <=1000 {B2}, mas {B3}.", tickCount, tickMean, tickSkipped, tickBuckets[0], tickBuckets[1], tickBuckets[2], tickBuckets[3]);
        logger.LogInformation("[MOBA-DUEL] enlaces de personajes en la configuracion compartida: {Count} (se acumulan si no se liberan los bots).", SharedConfigurationListeners(gm.GameContext.Configuration));
        logger.LogInformation("[MOBA-DUEL] report={Path}", path);
        return path;
    }

    private static async ValueTask RunJobAsync(Player gm, GameMap map, Point slot, Job job, int t3, int level, ConcurrentDictionary<(byte, byte), ConcurrentBag<(int, DuelRow)>> results)
    {
        // Odd duels swap the sides (blue / north against red / south), so the position is not an advantage of one class.
        var swap = job.Number % 2 == 1;
        var (classA, classB) = job.Pair;
        // who drinks is told from the side of the PAIR (the first class of the cross), so it follows the class when the sides are swapped
        var firstDrinks = Drinking != MobaDuelDrinking.None;
        var secondDrinks = Drinking == MobaDuelDrinking.Both;
        var firstDual = Hands != MobaDuelHands.Shield;
        var secondDual = Hands == MobaDuelHands.TwoWeapons;
        var firstCombos = Combos != MobaDuelCombos.None;
        var secondCombos = Combos == MobaDuelCombos.Both;
        var row = await DuelAsync(gm, swap ? classB : classA, swap ? classA : classB, slot, t3, level, swap ? secondDrinks : firstDrinks, swap ? firstDrinks : secondDrinks, swap ? secondDual : firstDual, swap ? firstDual : secondDual, swap ? SecondPets : FirstPets, swap ? FirstPets : SecondPets, swap, swap ? secondCombos : firstCombos, swap ? firstCombos : secondCombos).ConfigureAwait(false);
        if (swap)
        {
            row = row with
            {
                Winner = row.Winner switch { "a" => "b", "b" => "a", var w => w },
                ALeft = row.BLeft,
                BLeft = row.ALeft,
                ADamage = row.BDamage,
                BDamage = row.ADamage,
                APieces = row.BPieces,
                BPieces = row.APieces,
                AForeign = row.BForeign,
                BForeign = row.AForeign,
                AStat = row.BStat,
                BStat = row.AStat,
                ABuffs = row.BBuffs,
                BBuffs = row.ABuffs,
                APotions = row.BPotions,
                BPotions = row.APotions,
            };
        }

        results.GetOrAdd(job.Pair, _ => new ConcurrentBag<(int, DuelRow)>()).Add((job.Number, row));
    }

    // One carrier per run of duels would grow its persistence context with every clone: it is replaced every few duels per slot.
    private static readonly ConcurrentDictionary<Point, (MobaBotPlayer Carrier, int Uses)> Carriers = new();

    private static MobaBotPlayer CarrierFor(Player gm, Point slot)
    {
        lock (Carriers)
        {
            if (!Carriers.TryGetValue(slot, out var entry) || entry.Uses >= CarrierLife)
            {
                if (entry.Carrier is { } spent)
                {
                    ReleaseLater(spent);   // later: its last bots are still stopping and may touch its persistence context
                }

                entry = (new MobaBotPlayer(gm.GameContext, MobaTeam.Blue, isDummy: true), 0);
            }

            Carriers[slot] = (entry.Carrier, entry.Uses + 1);
            return entry.Carrier;
        }
    }

    private static async ValueTask<DuelRow> DuelAsync(Player gm, byte classA, byte classB, Point slot, int t3, int level, bool drinksA, bool drinksB, bool dualA, bool dualB, MobaDuelPets petsA, MobaDuelPets petsB, bool firstIsB, bool combosA, bool combosB)
    {
        var carrier = CarrierFor(gm, slot);
        var id = Interlocked.Increment(ref _nameCounter) % 100000;
        var separation = Static ? StaticSeparationTiles : SeparationTiles;
        var north = new Point(slot.X, (byte)(slot.Y - (separation / 2)));
        var south = new Point(slot.X, (byte)(slot.Y + (separation / 2)));
        MobaBotPlayer? a = null;
        MobaBotPlayer? b = null;
        try
        {
            a = await MobaSkillProbe.SpawnAsync(carrier, classA, $"dA{id}", MobaTeam.Blue, north, 1, dummy: false, duel: true).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"no se pudo crear la clase {classA}");
            b = await MobaSkillProbe.SpawnAsync(carrier, classB, $"dB{id}", MobaTeam.Red, south, 1, dummy: false, duel: true).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"no se pudo crear la clase {classB}");

            a.DuelDrinks = drinksA;
            b.DuelDrinks = drinksB;
            a.DuelCombos = combosA;
            b.DuelCombos = combosB;
            a.DualWield = dualA;
            b.DualWield = dualB;
            a.InventoryPets = petsA;
            b.InventoryPets = petsB;

            // The real build keeps the ranks the points of the level bought (rank 0 = do not overwrite); the other passes give every skill rank 5.
            await a.PrepareDuelAsync(level, t3 == 2 ? 0 : MobaSkills.SkillLevelCap).ConfigureAwait(false);
            await b.PrepareDuelAsync(level, t3 == 2 ? 0 : MobaSkills.SkillLevelCap).ConfigureAwait(false);
            var piecesA = 0;
            var piecesB = 0;
            if (t3 == 1)
            {
                piecesA = await a.EquipFullT3Async().ConfigureAwait(false);
                piecesB = await b.EquipFullT3Async().ConfigureAwait(false);
            }
            else if (t3 == 2)
            {
                piecesA = await a.BuyTypicalBuildAsync(level).ConfigureAwait(false);
                piecesB = await b.BuyTypicalBuildAsync(level).ConfigureAwait(false);
            }

            if (Probe is { } probe)
            {
                var probed = firstIsB ? b : a;
                MobaF10Probe.Set(probed, probe.Element, probe.Step);
                MobaItemCaps.Apply(probed);   // the life F10 pins may come from the probed element
            }

            Refill(a);
            Refill(b);
            Damage[a] = new ConcurrentDictionary<int, long>();
            Damage[b] = new ConcurrentDictionary<int, long>();
            Foreign.TryRemove(a, out _);
            Foreign.TryRemove(b, out _);

            // Preparation phase: both raise ALL their buffs (no attack) until neither casts any more; only then do they fight, with full life and mana.
            a.DuelBuffing = true;
            b.DuelBuffing = true;
            a.DuelOpponent = b;
            b.DuelOpponent = a;
            var prep = Stopwatch.StartNew();
            while (prep.Elapsed.TotalSeconds < BuffPhaseMaxSeconds && (prep.Elapsed.TotalSeconds < 2 || a.DuelBuffIdleTicks < 4 || b.DuelBuffIdleTicks < 4) && Volatile.Read(ref _cancel) == 0)
            {
                await Task.Delay(100).ConfigureAwait(false);
            }

            a.DuelFightStartUtc = b.DuelFightStartUtc = DateTime.UtcNow;
            a.DuelBuffing = false;
            b.DuelBuffing = false;
            var prepSeconds = prep.Elapsed.TotalSeconds;
            var buffsA = ActiveEffects(a);
            var buffsB = ActiveEffects(b);
            Refill(a);
            Refill(b);
            Damage[a] = new ConcurrentDictionary<int, long>();
            Damage[b] = new ConcurrentDictionary<int, long>();
            Foreign.TryRemove(a, out _);
            Foreign.TryRemove(b, out _);
            Measures[a] = new DuelStats { TakenStart = MobaF10.DamageTakenFromChampions(a), TakenSources = TakenSourcesOf(a) };
            Measures[b] = new DuelStats { TakenStart = MobaF10.DamageTakenFromChampions(b), TakenSources = TakenSourcesOf(b) };
            if (AnalyzeElements)
            {
                Measures[a].Elements = MobaF10Probe.Analyze(a);
                Measures[b].Elements = MobaF10Probe.Analyze(b);
            }

            a.DuelCasts.Clear();
            b.DuelCasts.Clear();
            Array.Clear(a.DuelCadence);
            Array.Clear(b.DuelCadence);
            a.DuelSpeedStates.Clear();
            b.DuelSpeedStates.Clear();
            (a.DuelHealthPotions, a.DuelManaPotions, b.DuelHealthPotions, b.DuelManaPotions) = (0, 0, 0, 0);
            var clock = Stopwatch.StartNew();
            while (a.IsAlive && b.IsAlive && clock.Elapsed.TotalSeconds < TimeoutSeconds && Volatile.Read(ref _cancel) == 0)
            {
                await Task.Delay(100).ConfigureAwait(false);
                Sample(a, b);
                Sample(b, a);
            }

            a.DuelOpponent = null;
            b.DuelOpponent = null;
            var seconds = clock.Elapsed.TotalSeconds;
            var winner = a.IsAlive == b.IsAlive ? "draw" : a.IsAlive ? "a" : "b";
            return new DuelRow(
                winner,
                seconds,
                a.IsAlive ? Left(a) : 0,
                b.IsAlive ? Left(b) : 0,
                Damage.TryGetValue(a, out var da) ? da.ToDictionary(kv => kv.Key, kv => kv.Value) : new Dictionary<int, long>(),
                Damage.TryGetValue(b, out var db) ? db.ToDictionary(kv => kv.Key, kv => kv.Value) : new Dictionary<int, long>(),
                piecesA,
                piecesB,
                Foreign.TryGetValue(a, out var fa) ? fa : 0,
                Foreign.TryGetValue(b, out var fb) ? fb : 0,
                buffsA,
                buffsB,
                prepSeconds,
                Snapshot(a),
                Snapshot(b),
                new[] { a.DuelHealthPotions, a.DuelManaPotions },
                new[] { b.DuelHealthPotions, b.DuelManaPotions });
        }
        finally
        {
            foreach (var bot in new[] { a, b })
            {
                if (bot is null)
                {
                    continue;
                }

                bot.DuelOpponent = null;
                Damage.TryRemove(bot, out _);
                Foreign.TryRemove(bot, out _);
                Measures.TryRemove(bot, out _);
                try
                {
                    await bot.StopAsync().ConfigureAwait(false);
                    ReleaseLater(bot);
                }
                catch
                {
                    // best effort
                }
            }
        }
    }

    /// <summary>
    /// How many listeners the values of the item options of the shared configuration have: every power-up of an equipped item adds one until its character is
    /// disposed, so a number which only grows between runs means leaked champions (a leak check for the health line of a pass).
    /// </summary>
    private static long SharedConfigurationListeners(DataModel.Configuration.GameConfiguration configuration)
    {
        var changed = typeof(MUnique.OpenMU.AttributeSystem.SimpleElement).GetField("ValueChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var options = configuration.ItemOptions.SelectMany(definition => definition.PossibleOptions).ToList();
        var values = options.Select(option => option.PowerUpDefinition)
            .Concat(options.OfType<DataModel.Configuration.Items.IncreasableItemOption>().SelectMany(option => option.LevelDependentOptions).Select(level => level.PowerUpDefinition))
            .Select(powerUp => powerUp?.Boost?.ConstantValue)
            .OfType<MUnique.OpenMU.AttributeSystem.SimpleElement>()
            .Distinct();
        return values.Sum(value => (long)((changed?.GetValue(value) as Delegate)?.GetInvocationList().Length ?? 0));
    }

    // Stopping only disconnects: nobody disposes a bot (the game server does it for the real players), so its persistence context, movement and buff timers
    // stayed alive and piled up duel after duel. It is disposed some seconds later, when the casts it had in flight are over.
    private static void ReleaseLater(MobaBotPlayer bot)
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(ReleaseDelay).ConfigureAwait(false);
            try
            {
                await bot.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                bot.Logger.LogDebug(ex, "[MOBA-DUEL] un bot no se pudo liberar.");
            }
        });
    }

    private static double Left(Player p)
    {
        var a = p.Attributes!;
        return Math.Clamp((a[Stats.CurrentHealth] + a[Stats.CurrentShield]) / Math.Max(1f, a[Stats.MaximumHealth] + a[Stats.MaximumShield]), 0f, 1f);
    }

    private static void Refill(Player p)
    {
        if (p.Attributes is { } a)
        {
            a[Stats.CurrentHealth] = a[Stats.MaximumHealth];
            a[Stats.CurrentMana] = a[Stats.MaximumMana];
            a[Stats.CurrentShield] = a[Stats.MaximumShield];
        }
    }

    /// <summary>
    /// Finds quiet corners of the arena for the duels: a rectangle of walkable tiles with no monster (creeps, jungle, towers) around and away from the lanes.
    /// </summary>
    private static List<Point> FindSlots(GameMap map, int wanted)
    {
        var walk = map.Terrain.WalkMap;
        var found = new List<Point>();
        var candidates = new List<(Point Center, double LaneDistance)>();
        for (var x = RectWidth; x < 256 - RectWidth; x += 3)
        {
            for (var y = RectHeight; y < 256 - RectHeight; y += 3)
            {
                if (!RectWalkable(walk, x, y))
                {
                    continue;
                }

                var laneDistance = MobaLayout.Of(map).Lanes.Min(l => MobaLayout.DistanceToPolyline(l.Waypoints, x, y));
                candidates.Add((new Point((byte)x, (byte)y), laneDistance));
            }
        }

        foreach (var (center, laneDistance) in candidates.OrderByDescending(c => c.LaneDistance))
        {
            if (found.Count >= wanted)
            {
                break;
            }

            if (found.Any(f => Math.Abs(f.X - center.X) < RectWidth + 2 && Math.Abs(f.Y - center.Y) < RectHeight + 2))
            {
                continue;
            }

            if (map.GetAttackablesInRange(center, MonsterFreeRadius).OfType<NPC.Monster>().Any() || (!Static && laneDistance < 6))
            {
                continue;
            }

            found.Add(center);
        }

        return found;
    }

    /// <summary>The numbers of the magic effects (buffs) active on a duelist when the blows start: the proof that the preparation applied them all.</summary>
    private static int[] ActiveEffects(Player p)
    {
        try
        {
            return p.MagicEffectList.ActiveEffects.Values.Select(e => (int)e.Id).OrderBy(i => i).ToArray();
        }
        catch (InvalidOperationException)
        {
            return Array.Empty<int>();
        }
    }

    private static bool RectWalkable(bool[,] walk, int cx, int cy)
    {
        for (var x = cx - (RectWidth / 2); x <= cx + (RectWidth / 2); x++)
        {
            for (var y = cy - (RectHeight / 2); y <= cy + (RectHeight / 2); y++)
            {
                if (!walk[x, y])
                {
                    return false;
                }
            }
        }

        return true;
    }
}
