// "caza [--segundos N] [--a-la-vez N]": bots de cada clase, con el equipo de su avance, cazan monstruos de verdad de cada
// mapa (8 alrededor, reaparecen a los 3 s) con la habilidad mas fuerte y la pocion de cada segundo. Mide monstruos por
// hora y cuanto aguantan. Supuestos: 1,2 ataques por segundo, sin moverse salvo para alcanzar al siguiente, sin grupo.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.Pathfinding;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

internal static class Caza
{
    private static readonly (int Resets, int Level)[] Stages =
    [
        (0, 50), (0, 150), (0, 300), (0, 400), (1, 400), (3, 400), (5, 400), (8, 400),
        (10, 400), (20, 400), (30, 400), (40, 400), (50, 400), (70, 400), (90, 400), (132, 400),
    ];

    // Mapa y monstruo (nombre vacio: el del medio del mapa).
    private static readonly (short Map, string Monster)[] Places =
    [
        (0, ""), (2, ""), (1, ""), (4, ""), (7, ""), (8, ""),
        (33, "Death Tree"), (33, "Death Rider"), (33, "Bloody Orc"), (33, "Bloody Witch Queen"),
        (37, "Splinter Wolf"), (37, "Gigantis Warrior"),
        (80, "Bone Scorpion"), (81, "Narcondra"), (56, "Sapi-Unus"), (56, "Ice Napin"),
        (57, "Giant Mammoth"), (57, "Dark Iron Knight"),
    ];

    private static readonly SemaphoreSlim Building = new(1, 1);

    public static async Task RunAsync(GameConfiguration configuration, GameContext gameContext, MapInitializer initializer, int seconds, int atOnce, int perBot, bool onlyStrong, float? strongDamage = null)
    {
        var rules = LiveDuels.SetUp(gameContext);
        rules.StrongMonsterDamage = strongDamage ?? rules.StrongMonsterDamage;
        var potion = rules.PotionHealPercent / 100;
        var results = new ConcurrentBag<Result>();
        var errors = new ConcurrentQueue<string>();
        var places = new List<Place>();
        var fieldsOfMap = new Dictionary<short, ConcurrentQueue<Point>>();
        foreach (var (number, name) in Places.Where(p => !onlyStrong || p.Map is 56 or 57 or 80 or 81))
        {
            var map = await gameContext.GetMapAsync((ushort)number) ?? throw new InvalidOperationException($"sin mapa {number}");
            MonsterDefinition definition;
            if (name.Length == 0)
            {
                var common = map.Definition.MonsterSpawns.Select(s => s.MonsterDefinition!)
                    .Where(d => d.ObjectKind == NpcObjectKind.Monster && d.RespawnDelay < TimeSpan.FromMinutes(1))
                    .Distinct().OrderBy(d => d[Stats.Level]).ToList();
                definition = common[common.Count / 2];
            }
            else
            {
                definition = configuration.Monsters.Where(m => m.Designation.ToString()!.Contains(name)).OrderBy(m => m.Number).First();
            }

            definition.RespawnDelay = TimeSpan.FromSeconds(3);

            // Claros separados para que los monstruos de uno no alcancen al de al lado; los comparten todos los del mapa.
            if (fieldsOfMap.TryGetValue(number, out var shared))
            {
                places.Add(new Place(map, definition, shared));
                continue;
            }

            var fields = new ConcurrentQueue<Point>();
            for (var x = 16; x < 225; x += 20)
            {
                for (var y = 16; y < 225; y += 20)
                {
                    var spot = Enumerable.Range(0, 8).SelectMany(dx => Enumerable.Range(0, 8).Select(dy => (X: x + dx, Y: y + dy)))
                        .FirstOrDefault(p => Enumerable.Range(0, 3).All(i => Enumerable.Range(0, 3).All(j => map.Terrain.WalkMap[p.X + i, p.Y + j] && !map.Terrain.SafezoneMap[p.X + i, p.Y + j])));
                    if (spot != default)
                    {
                        fields.Enqueue(new Point((byte)(spot.X + 1), (byte)(spot.Y + 1)));
                    }
                }
            }

            fieldsOfMap[number] = fields;
            places.Add(new Place(map, definition, fields));
        }

        var jobs = (from stage in Stages.Where(s => !onlyStrong || s.Resets >= 20) from place in places from family in Enumerable.Range(0, Calibration.Names.Length) select (stage, place, family))
            .OrderBy(_ => Random.Shared.Next()).ToList();
        var total = new SemaphoreSlim(atOnce, atOnce);
        var clock = Stopwatch.StartNew();
        var spawnIndex = 0;
        var done = 0;

        await Task.WhenAll(jobs.Select(async job =>
        {
            var (stage, place, family) = job;
            await total.WaitAsync();
            Point field;
            while (!place.Fields.TryDequeue(out field))
            {
                await Task.Delay(500);
            }

            var monsters = new List<Monster>();
            LiveDuels.Fighter? fighter = null;
            var kills = 0;
            void Killed(object? sender, DeathInformation info) => Interlocked.Increment(ref kills);
            try
            {
                await Building.WaitAsync();
                try
                {
                    for (var i = 0; i < perBot; i++)
                    {
                        var area = new BasicModel.MonsterSpawnArea
                        {
                            MonsterDefinition = place.Definition, GameMap = place.Map.Definition, Quantity = 1, SpawnTrigger = SpawnTrigger.Automatic,
                            X1 = (byte)(field.X - 3), X2 = (byte)(field.X + 3), Y1 = (byte)(field.Y - 3), Y2 = (byte)(field.Y + 3),
                        };
                        if (await initializer.InitializeSpawnAsync(Interlocked.Increment(ref spawnIndex), place.Map, area) is Monster monster)
                        {
                            monster.Died += Killed;
                            monsters.Add(monster);
                        }
                    }

                    fighter = await LiveDuels.CreateAsync(configuration, gameContext, family, stage.Resets, stage.Level, place.Map.Definition, field);
                }
                finally
                {
                    Building.Release();
                }

                if (monsters.Count == 0)
                {
                    throw new InvalidOperationException("sin monstruos");
                }

                results.Add(await HuntAsync(fighter, monsters, potion, seconds, stage, place, family, () => kills));
            }
            catch (Exception ex)
            {
                errors.Enqueue(ex.ToString());
            }
            finally
            {
                await Task.Delay(500);
                await Building.WaitAsync();
                try
                {
                    if (fighter is not null)
                    {
                        await fighter.DisposeAsync();
                    }

                    foreach (var monster in monsters)
                    {
                        monster.Died -= Killed;
                        await place.Map.RemoveAsync(monster);
                        monster.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    errors.Enqueue("al desarmar: " + ex.Message);
                }
                finally
                {
                    Building.Release();
                    place.Fields.Enqueue(field);
                    total.Release();
                    var finished = Interlocked.Increment(ref done);
                    if (finished % 200 == 0)
                    {
                        Console.WriteLine($"{finished}/{jobs.Count} en {clock.Elapsed.TotalMinutes:0.0} min");
                    }
                }
            }
        }));

        var culture = CultureInfo.InvariantCulture;
        await File.WriteAllLinesAsync("caza.csv", results
            .OrderBy(r => r.Resets).ThenBy(r => r.Level).ThenBy(r => r.Map).ThenBy(r => r.MonsterLevel)
            .Select(r => string.Join(';', r.Resets, r.Level, r.Map, r.Monster, r.MonsterLevel.ToString(culture), r.Family, r.Seconds.ToString("0.0", culture), r.Kills, r.Died ? 1 : 0, r.LowestLife.ToString("0.00", culture)))
            .Prepend("resets;nivel;mapa;monstruo;nivel_monstruo;clase;segundos;muertos;murio;vida_minima"));
        Console.WriteLine($"{results.Count} pruebas en {clock.Elapsed.TotalMinutes:0.0} min");
        foreach (var error in errors.GroupBy(e => e).OrderByDescending(g => g.Count()).Take(8))
        {
            Console.WriteLine($"ERROR x{error.Count()} {error.Key}");
        }
    }

    private static async Task<Result> HuntAsync(LiveDuels.Fighter fighter, List<Monster> monsters, double potionShare, int seconds, (int Resets, int Level) stage, Place place, int family, Func<int> kills)
    {
        var bot = fighter.Bot;
        var attributes = bot.Attributes!;
        var clock = Stopwatch.StartNew();
        var potion = Stopwatch.StartNew();
        var lowest = 1.0;
        var due = TimeSpan.Zero;
        Monster? target = null;
        while (bot.IsAlive && clock.Elapsed.TotalSeconds < seconds)
        {
            attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
            attributes[Stats.CurrentAbility] = attributes[Stats.MaximumAbility];
            lowest = Math.Min(lowest, (attributes[Stats.CurrentHealth] + attributes[Stats.CurrentShield]) / (attributes[Stats.MaximumHealth] + attributes[Stats.MaximumShield]));
            if (potion.Elapsed.TotalSeconds >= 1)
            {
                potion.Restart();
                attributes[Stats.CurrentHealth] = Math.Min(attributes[Stats.MaximumHealth], attributes[Stats.CurrentHealth] + (float)(attributes[Stats.MaximumHealth] * potionShare));
                attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.MaximumShield], attributes[Stats.CurrentShield] + (float)(attributes[Stats.MaximumShield] * potionShare));
            }

            if (target is not { IsAlive: true })
            {
                target = monsters.Where(m => m.IsAlive).OrderBy(m => m.GetDistanceTo(bot)).FirstOrDefault();
                if (target is not null && fighter.HasRaven && bot.PetCommandManager is { } raven)
                {
                    await raven.SetBehaviourAsync(PetBehaviour.AttackTarget, target);
                }
            }

            if (target is not null && attributes[Stats.IsStunned] <= 0 && attributes[Stats.IsAsleep] <= 0)
            {
                if (target.GetDistanceTo(bot) > 3)
                {
                    await bot.MoveAsync(target.Position);
                }

                await LiveDuels.PerformAsync(bot, target, fighter.Skill);
            }

            due += TimeSpan.FromSeconds(1 / 1.2);
            var wait = due - clock.Elapsed;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait);
            }
        }

        var died = !bot.IsAlive;
        return new Result(stage.Resets, stage.Level, place.Map.Definition.Number, place.Definition.Designation.ToString()!, place.Definition[Stats.Level], Calibration.Names[family], Math.Min(seconds, clock.Elapsed.TotalSeconds), kills(), died, died ? 0 : lowest);
    }

    private sealed record Place(GameMap Map, MonsterDefinition Definition, ConcurrentQueue<Point> Fields);

    private sealed record Result(int Resets, int Level, short Map, string Monster, float MonsterLevel, string Family, double Seconds, int Kills, bool Died, double LowestLife);
}
