// <copyright file="MobaStructureSpawner.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Builds and spawns MOBA structures (lane turrets, later the nexus) on the arena.
/// Test scaffolding for Fase 2 until a real match context places them from per-map data.
/// </summary>
public static class MobaStructureSpawner
{
    private const int BaseTurretTier = 2;
    private const int NexusTier = 3;
    private const int InhibitorTier = 4;
    private const float InhibitorDefense = 40f;

    private const short TurretMonsterNumber = 32; // Stone Golem - reads as a defensive structure.

    private const float TurretHealth = 15000f;
    private const float TurretMinDamage = 170f;
    private const float TurretMaxDamage = 210f;
    private const float TurretDefense = 60f;
    private const float TurretAttackRate = 600f;
    private const byte TurretAttackRange = 7;
    private static readonly TimeSpan TurretAttackDelay = TimeSpan.FromMilliseconds(1100);

    private const short NexusBaseMonsterNumber = 32; // Stone Golem definition: stats are overridden below.

    /// <summary>The nexus is shown as the Crywolf statue (client NPC 204, model Object82), a crystal statue that never shoots.</summary>
    private const short NexusMonsterNumber = 204;

    private const float NexusHealth = 160000f;
    private const float NexusDefense = 40f;

    // Turret and nexus positions come from MobaLayout (tools/moba-map-editor.html): two pairs of turrets
    // (outer, inner) per lane and team, and one nexus per team.

    // Structures spawned per map, so the toggle commands can remove them.
    private static readonly ConcurrentDictionary<GameMap, List<Monster>> TurretsByMap = new();
    private static readonly ConcurrentDictionary<GameMap, List<Monster>> NexusesByMap = new();

    /// <summary>
    /// Structure max-HP multiplier of a match phase (2026-10-02, requested by the user): champion damage grows
    /// 15x from level 1 to 30 while the structures were flat, so late hits took a turret in one or two hits.
    /// </summary>
    /// <param name="tier">The match phase.</param>
    /// <returns>The multiplier (T1 x1, T2 x1.4, T3 x2).</returns>
    public static float StructureHealthMultiplier(MobaShopTier tier) => tier switch
    {
        MobaShopTier.T3 => 2f,
        MobaShopTier.T2 => 1.4f,
        _ => 1f,
    };

    /// <summary>Re-scales the max HP of every living turret / nexus of the map to the phase, keeping each one's HP percentage.</summary>
    /// <param name="map">The arena map.</param>
    /// <param name="tier">The new match phase.</param>
    public static void ApplyPhaseHealth(GameMap? map, MobaShopTier tier)
    {
        if (map is null)
        {
            return;
        }

        var multiplier = StructureHealthMultiplier(tier);
        var inhibitorList = new List<Monster>(MobaInhibitors.EntriesOf(map).Select(e => e.Monster).OfType<Monster>());
        foreach (var (monsters, baseHealth) in new[] { (TurretsByMap.TryGetValue(map, out var turretList) ? new[] { turretList } : Array.Empty<List<Monster>>(), TurretHealth), (NexusesByMap.TryGetValue(map, out var nexusList) ? new[] { nexusList } : Array.Empty<List<Monster>>(), NexusHealth), (new[] { inhibitorList }, TurretHealth) })
        {
            foreach (var structure in monsters.SelectMany(list => list.ToArray()).Where(m => m.IsAlive))
            {
                var max = structure.Attributes[Stats.MaximumHealth];
                var ratio = max > 0 ? structure.Attributes[Stats.CurrentHealth] / max : 1f;
                SetAbsolute(structure, Stats.MaximumHealth, baseHealth * multiplier);
                structure.Attributes[Stats.CurrentHealth] = Math.Max(1f, structure.Attributes[Stats.MaximumHealth] * ratio);
            }
        }
    }

    /// <summary>The protection tier (0 outer turret, 1 middle turret, 2 base turret, 3 nexus) and lane (-1 for the nexus) of a structure.</summary>
    private static readonly ConditionalWeakTable<Monster, StructureInfo> InfoByStructure = new();

    /// <summary>
    /// Whether the structure cannot be damaged yet (2026-10-05, requested by the user): the inner turret pair is invulnerable until the
    /// outer pair has fallen, and the nexus until both turret pairs have fallen.
    /// </summary>
    /// <param name="structure">The structure being attacked.</param>
    /// <returns><c>true</c> while a lower-tier structure of its team is alive.</returns>
    public static bool IsShielded(Monster structure)
    {
        if (!InfoByStructure.TryGetValue(structure, out var info) || info.Tier == 0)
        {
            return false;
        }

        var team = MobaTeams.GetTeam(structure);
        var turrets = structure.CurrentMap is { } structureMap && TurretsByMap.TryGetValue(structureMap, out var list) ? list.ToArray() : Array.Empty<Monster>();
        bool IsTeamTurret(Monster m, out StructureInfo other)
            => InfoByStructure.TryGetValue(m, out other!) && MobaTeams.GetTeam(m) == team;

        if (info.Tier == InhibitorTier)
        {
            // An inhibitor is invulnerable while the base turret of its own lane stands.
            return turrets.Any(m => m.IsAlive && IsTeamTurret(m, out var other) && other.Lane == info.Lane && other.Tier == BaseTurretTier);
        }

        if (info.Tier < NexusTier)
        {
            // A turret is invulnerable while a turret of a lower tier (further out) of its own lane stands.
            return turrets.Any(m => m.IsAlive && IsTeamTurret(m, out var other) && other.Lane == info.Lane && other.Tier < info.Tier);
        }

        // The nexus can only be attacked while one of the inhibitors of its team is down (and again protected when it is back). Without inhibitors in the
        // match (the test commands) the old rule holds: it opens when a whole lane of its team has fallen.
        var teamTurrets = turrets.Where(m => IsTeamTurret(m, out _)).ToArray();
        var wholeLaneFallen = teamTurrets.Length == 0
            || teamTurrets.GroupBy(m => { InfoByStructure.TryGetValue(m, out var other); return other!.Lane; }).Any(group => group.All(m => !m.IsAlive));
        var map = structure.CurrentMap;
        return MobaInhibitors.NexusShielded(map is not null && MobaInhibitors.Has(map, team), map is not null && MobaInhibitors.AnyDown(map, team), wholeLaneFallen);
    }

    /// <summary>Gets the lane index of a turret (-1 for the nexus or anything that is not a lane turret).</summary>
    /// <param name="structure">The structure.</param>
    /// <returns>The lane index.</returns>
    public static int LaneOf(Monster structure)
        => InfoByStructure.TryGetValue(structure, out var info) ? info.Lane : -1;

    /// <summary>Gets the positions of the living turrets (outer, inner and base) of a team in one lane.</summary>
    /// <param name="map">The arena map.</param>
    /// <param name="team">The team that owns the turrets.</param>
    /// <param name="lane">The lane index (0 top, 1 mid, 2 bot).</param>
    /// <returns>The positions of the turrets that are still standing.</returns>
    public static IReadOnlyList<Point> LivingTurretPositions(GameMap map, MobaTeam team, int lane)
    {
        if (!TurretsByMap.TryGetValue(map, out var list))
        {
            return Array.Empty<Point>();
        }

        return list.ToArray()
            .Where(m => m.IsAlive && MobaTeams.GetTeam(m) == team && InfoByStructure.TryGetValue(m, out var info) && info.Lane == lane)
            .Select(m => m.Position)
            .ToArray();
    }

    /// <summary>Whether turrets are currently spawned on the map.</summary>
    /// <param name="map">The map.</param>
    /// <returns><see langword="true"/> if turrets exist.</returns>
    public static bool HasTurrets(GameMap map) => TurretsByMap.TryGetValue(map, out var list) && list.Count > 0;

    /// <summary>Whether nexuses are currently spawned on the map.</summary>
    /// <param name="map">The map.</param>
    /// <returns><see langword="true"/> if nexuses exist.</returns>
    public static bool HasNexuses(GameMap map) => NexusesByMap.TryGetValue(map, out var list) && list.Count > 0;

    private static readonly System.Threading.SemaphoreSlim EnsureLock = new(1, 1);

    /// <summary>
    /// Spawns the turrets and the nexuses of the arena when they are not there yet, so a match needs no test command:
    /// called when a champion enters the arena.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The number of structures spawned.</returns>
    public static async ValueTask<int> EnsureStructuresAsync(GameMap map, IGameContext gameContext)
    {
        await EnsureLock.WaitAsync().ConfigureAwait(false);
        try
        {
            var spawned = 0;
            if (!HasTurrets(map))
            {
                spawned += await SpawnTurretsAsync(map, gameContext).ConfigureAwait(false);
            }

            if (!HasNexuses(map))
            {
                spawned += await SpawnNexusesAsync(map, gameContext).ConfigureAwait(false);
            }

            return spawned;
        }
        finally
        {
            EnsureLock.Release();
        }
    }

    /// <summary>Spawns the lane turrets (four per team) on the map.</summary>
    /// <param name="map">The map.</param>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The number of turrets spawned.</returns>
    public static async ValueTask<int> SpawnTurretsAsync(GameMap map, IGameContext gameContext)
    {
        var list = TurretsByMap.GetOrAdd(map, _ => new List<Monster>());
        var count = 0;

        var middleOnly = MobaFormats.MiddleLaneOnly(MobaArena.Of(map).Format);
        foreach (var spec in MobaLayout.Of(map).Towers.Where(t => !middleOnly || t.Lane == MobaLayout.MidLane))
        {
            var turret = await SpawnTurretAsync(map, gameContext, spec.Team, (spec.Position.X, spec.Position.Y), spec.Lane, spec.Tier).ConfigureAwait(false);
            if (turret is not null)
            {
                list.Add(turret);
                count++;
            }
        }

        return count;
    }

    /// <summary>Removes and disposes every turret spawned on the map.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The number of turrets removed.</returns>
    public static async ValueTask<int> RemoveTurretsAsync(GameMap map)
    {
        if (!TurretsByMap.TryRemove(map, out var list))
        {
            return 0;
        }

        var removed = 0;
        foreach (var turret in list)
        {
            MobaStructures.Unmark(turret);
            MobaTeams.Clear(turret);
            try
            {
                await map.RemoveAsync(turret).ConfigureAwait(false);
                turret.Dispose();
                removed++;
            }
            catch
            {
                // already gone
            }
        }

        return removed;
    }

    private static async ValueTask<Monster?> SpawnTurretAsync(GameMap map, IGameContext gameContext, MobaTeam team, (byte X, byte Y) position, int lane, int tier)
    {
        var baseDefinition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == TurretMonsterNumber);
        if (baseDefinition is null)
        {
            return null;
        }

        // Scalar props copy cleanly on Clone (unlike the Attributes collection).
        var definition = baseDefinition.Clone(gameContext.Configuration);
        definition.AttackRange = TurretAttackRange;
        definition.ViewRange = TurretAttackRange;
        definition.MoveRange = 0;
        definition.AttackDelay = TurretAttackDelay;
        definition.MoveDelay = TimeSpan.FromSeconds(10);

        var area = new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = position.X,
            X2 = position.X,
            Y1 = position.Y,
            Y2 = position.Y,
            MaximumHealthOverride = (int)TurretHealth,
        };

        var intelligence = new MobaStructureIntelligence(team, MobaStructureType.Turret);
        var turret = new Monster(
            area,
            definition,
            map,
            gameContext.DropGenerator,
            intelligence,
            gameContext.PlugInManager,
            gameContext.PathFinderPool);

        turret.Initialize();
        ForceTurretStats(turret, map);
        InfoByStructure.AddOrUpdate(turret, new StructureInfo(tier, lane));

        var enemyTeam = team == MobaTeam.Blue ? MobaTeam.Red : MobaTeam.Blue;
        turret.Died += (_, _) =>
        {
            _ = SafeGrantTeamExpAsync(map, enemyTeam, MobaLevels.TurretKillExp, "turret");
            _ = MobaAnnouncer.AnnounceAsync(map, MobaAnnouncement.TurretDestroyed, (byte)team).AsTask();
        };

        await map.AddAsync(turret).ConfigureAwait(false);
        turret.OnSpawn();
        intelligence.Start();
        return turret;
    }

    private static async Task SafeGrantTeamExpAsync(GameMap map, MobaTeam team, long amount, string reason)
    {
        try
        {
            await MobaExperience.GrantToTeamAsync(map, team, amount, reason).ConfigureAwait(false);
        }
        catch
        {
            // best effort
        }
    }

    private static void ForceTurretStats(Monster turret, GameMap map)
    {
        SetAbsolute(turret, Stats.MaximumHealth, TurretHealth * StructureHealthMultiplier(MobaArena.Of(map).Phase));
        SetAbsolute(turret, Stats.MinimumPhysBaseDmg, TurretMinDamage);
        SetAbsolute(turret, Stats.MaximumPhysBaseDmg, TurretMaxDamage);
        SetAbsolute(turret, Stats.DefenseBase, TurretDefense);
        SetAbsolute(turret, Stats.AttackRatePvm, TurretAttackRate);
    }

    /// <summary>
    /// Spawns one nexus per team behind its base. When a nexus dies the match ends
    /// (<see cref="MobaMatchEnder"/>) - its team is the loser.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The number of nexuses spawned.</returns>
    public static async ValueTask<int> SpawnNexusesAsync(GameMap map, IGameContext gameContext)
    {
        var list = NexusesByMap.GetOrAdd(map, _ => new List<Monster>());
        var count = 0;

        foreach (var team in new[] { MobaTeam.Blue, MobaTeam.Red })
        {
            var nexusPosition = MobaLayout.Of(map).NexusOf(team);
            var nexus = await SpawnNexusAsync(map, gameContext, team, (nexusPosition.X, nexusPosition.Y)).ConfigureAwait(false);
            if (nexus is not null)
            {
                list.Add(nexus);
                count++;
            }
        }

        // The inhibitors come with the nexuses (the nexus of a team is protected by them).
        await SpawnInhibitorsAsync(map, gameContext).ConfigureAwait(false);
        return count;
    }

    /// <summary>Removes and disposes every nexus spawned on the map.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The number of nexuses removed.</returns>
    public static async ValueTask<int> RemoveNexusesAsync(GameMap map)
    {
        await RemoveInhibitorsAsync(map).ConfigureAwait(false);
        if (!NexusesByMap.TryRemove(map, out var list))
        {
            return 0;
        }

        var removed = 0;
        foreach (var nexus in list)
        {
            MobaStructures.Unmark(nexus);
            MobaTeams.Clear(nexus);
            try
            {
                await map.RemoveAsync(nexus).ConfigureAwait(false);
                nexus.Dispose();
                removed++;
            }
            catch
            {
                // already gone
            }
        }

        return removed;
    }

    private static async ValueTask<Monster?> SpawnNexusAsync(GameMap map, IGameContext gameContext, MobaTeam team, (byte X, byte Y) position)
    {
        var baseDefinition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == NexusBaseMonsterNumber);
        if (baseDefinition is null)
        {
            return null;
        }

        var definition = baseDefinition.Clone(gameContext.Configuration);
        definition.Number = NexusMonsterNumber;
        definition.Designation = "Nexus";
        definition.AttackRange = 0;
        definition.ViewRange = 0;
        definition.MoveRange = 0;
        definition.MoveDelay = TimeSpan.FromSeconds(60);

        var area = new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = position.X,
            X2 = position.X,
            Y1 = position.Y,
            Y2 = position.Y,
            MaximumHealthOverride = (int)NexusHealth,
        };

        var intelligence = new MobaStructureIntelligence(team, MobaStructureType.Nexus, attacks: false);
        var nexus = new Monster(
            area,
            definition,
            map,
            gameContext.DropGenerator,
            intelligence,
            gameContext.PlugInManager,
            gameContext.PathFinderPool);

        nexus.Initialize();
        InfoByStructure.AddOrUpdate(nexus, new StructureInfo(3, -1));
        SetAbsolute(nexus, Stats.MaximumHealth, NexusHealth * StructureHealthMultiplier(MobaArena.Of(map).Phase));
        SetAbsolute(nexus, Stats.DefenseBase, NexusDefense);

        // Losing team = this nexus's team.
        nexus.Died += (_, _) => _ = SafeEndMatchAsync(map, gameContext, team);

        await map.AddAsync(nexus).ConfigureAwait(false);
        nexus.OnSpawn();
        intelligence.Start();
        return nexus;
    }

    /// <summary>Spawns the inhibitors of both teams (one per lane; only the middle one in the single-lane formats).</summary>
    /// <param name="map">The map.</param>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The number of inhibitors spawned.</returns>
    public static async ValueTask<int> SpawnInhibitorsAsync(GameMap map, IGameContext gameContext)
    {
        var middleOnly = MobaFormats.MiddleLaneOnly(MobaArena.Of(map).Format);
        var count = 0;
        foreach (var spec in MobaLayout.Of(map).Inhibitors.Where(i => !middleOnly || i.Lane == MobaLayout.MidLane))
        {
            var entry = MobaInhibitors.Register(map, spec.Team, spec.Lane, spec.Position);
            if (entry.Monster is { IsAlive: true })
            {
                continue;
            }

            if (await SpawnInhibitorAsync(map, gameContext, entry).ConfigureAwait(false))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Removes every inhibitor of the map (and cancels their respawns).</summary>
    /// <param name="map">The map.</param>
    /// <returns>The number of inhibitors removed.</returns>
    public static async ValueTask<int> RemoveInhibitorsAsync(GameMap map)
    {
        var removed = 0;
        foreach (var inhibitor in MobaInhibitors.Clear(map))
        {
            removed += await DiscardAsync(map, inhibitor).ConfigureAwait(false);
        }

        return removed;
    }

    private static async ValueTask<int> DiscardAsync(GameMap map, Monster structure)
    {
        MobaStructures.Unmark(structure);
        MobaTeams.Clear(structure);
        try
        {
            await map.RemoveAsync(structure).ConfigureAwait(false);
            structure.Dispose();
            return 1;
        }
        catch
        {
            // already gone
            return 0;
        }
    }

    private static async ValueTask<bool> SpawnInhibitorAsync(GameMap map, IGameContext gameContext, MobaInhibitors.Entry entry)
    {
        var baseDefinition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == NexusBaseMonsterNumber);
        if (baseDefinition is null)
        {
            return false;
        }

        // Same model as the nexus (a crystal statue), named "Inhibidor".
        var definition = baseDefinition.Clone(gameContext.Configuration);
        definition.Number = NexusMonsterNumber;
        definition.Designation = "Inhibidor";
        definition.AttackRange = 0;
        definition.ViewRange = 0;
        definition.MoveRange = 0;
        definition.MoveDelay = TimeSpan.FromSeconds(60);

        var area = new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = entry.Position.X,
            X2 = entry.Position.X,
            Y1 = entry.Position.Y,
            Y2 = entry.Position.Y,
            MaximumHealthOverride = (int)TurretHealth,
        };

        var intelligence = new MobaStructureIntelligence(entry.Team, MobaStructureType.Inhibitor, attacks: false);
        var inhibitor = new Monster(
            area,
            definition,
            map,
            gameContext.DropGenerator,
            intelligence,
            gameContext.PlugInManager,
            gameContext.PathFinderPool);

        inhibitor.Initialize();
        InfoByStructure.AddOrUpdate(inhibitor, new StructureInfo(InhibitorTier, entry.Lane));
        SetAbsolute(inhibitor, Stats.MaximumHealth, TurretHealth * StructureHealthMultiplier(MobaArena.Of(map).Phase));
        SetAbsolute(inhibitor, Stats.DefenseBase, InhibitorDefense);

        entry.Monster = inhibitor;
        entry.DownUntilUtc = null;
        entry.SuperMinionsAnnounced = false;
        inhibitor.Died += (_, _) => _ = OnInhibitorDiedAsync(map, gameContext, entry, inhibitor);

        await map.AddAsync(inhibitor).ConfigureAwait(false);
        inhibitor.OnSpawn();
        intelligence.Start();
        return true;
    }

    private static async Task OnInhibitorDiedAsync(GameMap map, IGameContext gameContext, MobaInhibitors.Entry entry, Monster dead)
    {
        try
        {
            if (!ReferenceEquals(entry.Monster, dead) || entry.IsDown)
            {
                return;
            }

            var cancel = new CancellationTokenSource();
            entry.Respawn = cancel;
            entry.DownUntilUtc = DateTime.UtcNow.AddSeconds(MobaInhibitors.RespawnSeconds);
            var attackers = entry.Team == MobaTeam.Blue ? MobaTeam.Red : MobaTeam.Blue;

            await MobaAnnouncer.AnnounceAsync(map, MobaAnnouncement.InhibitorDestroyed, (byte)entry.Team).ConfigureAwait(false);
            await SafeGrantTeamExpAsync(map, attackers, MobaInhibitors.KillExp, "inhibitor").ConfigureAwait(false);
            foreach (var champion in await MobaInhibitors.ChampionsOfAsync(gameContext, map, attackers).ConfigureAwait(false))
            {
                await MobaGold.GrantAsync(champion, MobaInhibitors.KillGold, "inhibitor", scaleByPhase: false).ConfigureAwait(false);
            }

            _ = RespawnInhibitorLaterAsync(map, gameContext, entry, cancel.Token);
        }
        catch
        {
            // best effort
        }
    }

    private static async Task RespawnInhibitorLaterAsync(GameMap map, IGameContext gameContext, MobaInhibitors.Entry entry, CancellationToken cancel)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(MobaInhibitors.RespawnSeconds - MobaInhibitors.WarningSeconds), cancel).ConfigureAwait(false);
            foreach (var champion in await MobaInhibitors.ChampionsOfAsync(gameContext, map, entry.Team).ConfigureAwait(false))
            {
                await champion.ShowBlueMessageAsync($"[MOBA] Tu inhibidor reaparece en {MobaInhibitors.WarningSeconds} s.").ConfigureAwait(false);
            }

            await Task.Delay(TimeSpan.FromSeconds(MobaInhibitors.WarningSeconds), cancel).ConfigureAwait(false);
            if (entry.Monster is { } old)
            {
                await DiscardAsync(map, old).ConfigureAwait(false);
            }

            if (await SpawnInhibitorAsync(map, gameContext, entry).ConfigureAwait(false))
            {
                await MobaAnnouncer.AnnounceAsync(map, MobaAnnouncement.InhibitorRestored, (byte)entry.Team).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // the match ended or the structures were removed
        }
        catch
        {
            // best effort
        }
    }

    private static async Task SafeEndMatchAsync(GameMap map, IGameContext gameContext, MobaTeam losingTeam)
    {
        try
        {
            await MobaArena.Of(map).Mode.OnNexusDestroyedAsync(map, gameContext, losingTeam).ConfigureAwait(false);
        }
        catch
        {
            // best effort
        }
    }

    private static void SetAbsolute(Monster structure, AttributeDefinition stat, float value)
    {
        var current = structure.Attributes[stat];
        structure.Attributes.AddElement(new SimpleElement(value - current, AggregateType.AddRaw), stat);
    }

    private sealed record StructureInfo(int Tier, int Lane);
}
