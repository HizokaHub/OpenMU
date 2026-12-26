// "equipos <duelos por cruce> [reset:nivel ...] [--sin-compartir] [--tamanos 2,3,4,5]": equipos de razas distintas, todos los
// cruces posibles, en partida de verdad (party) y con los buffs que cada uno puede poner a los demas. Cada bot pega al
// enemigo con menos vida. Supuestos: 1,2 ataques por segundo, sin moverse, sin curar, pocion del 1 %.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.Pathfinding;

internal static class Equipos
{
    private const double AttacksPerSecond = 1.2;
    private const int LimitSeconds = 90;

    private static readonly SemaphoreSlim Building = new(1, 1);

    public static async Task RunAsync(GameConfiguration configuration, GameContext gameContext, int duels, IReadOnlyList<(int Resets, int Level)> points, IReadOnlyList<int> sizes, bool share, int atOnce)
    {
        LiveDuels.SetUp(gameContext);
        var names = Calibration.Names;
        var fields = await FindFieldsAsync(gameContext, atOnce);
        var errors = new ConcurrentQueue<string>();
        var results = new ConcurrentBag<Result>();
        var clock = Stopwatch.StartNew();

        var jobs = new List<(int Resets, int Level, int[] A, int[] B)>();
        foreach (var size in sizes)
        {
            var teams = Enumerable.Range(0, 1 << names.Length)
                .Select(mask => Enumerable.Range(0, names.Length).Where(i => (mask & (1 << i)) != 0).ToArray())
                .Where(team => team.Length == size)
                .ToList();
            var crosses = (from a in Enumerable.Range(0, teams.Count) from b in Enumerable.Range(a + 1, teams.Count - a - 1) select (teams[a], teams[b])).ToList();
            jobs.AddRange(from round in Enumerable.Range(0, duels) from point in points from cross in crosses select (point.Resets, point.Level, cross.Item1, cross.Item2));
        }

        var queue = new ConcurrentQueue<(int Resets, int Level, int[] A, int[] B)>(jobs.OrderBy(_ => Random.Shared.Next()));
        if (queue.TryDequeue(out var first))
        {
            results.Add(await DuelAsync(configuration, gameContext, fields[0], first.A, first.B, first.Resets, first.Level, share));
        }

        await Task.WhenAll(fields.Select(async field =>
        {
            await Task.Delay(Random.Shared.Next(5000));
            while (queue.TryDequeue(out var job))
            {
                try
                {
                    results.Add(await DuelAsync(configuration, gameContext, field, job.A, job.B, job.Resets, job.Level, share));
                }
                catch (Exception ex)
                {
                    errors.Enqueue(ex.Message);
                }
            }
        }));

        string Team(int[] team) => string.Join('+', team.Select(i => names[i]));
        var culture = CultureInfo.InvariantCulture;
        await File.WriteAllLinesAsync("equipos.csv", results
            .Select(r => string.Join(';', r.Resets, r.Level, r.A.Length, Team(r.A), Team(r.B), r.Win.ToString(culture), r.Seconds.ToString("0.00", culture), r.AliveA, r.AliveB, r.Deaths, r.Friendly))
            .Prepend("resets;nivel;tamano;a;b;gana_a;segundos;vivos_a;vivos_b;muertes;muertes_por_companero"));
        Console.WriteLine($"{results.Count} duelos por equipos en {clock.Elapsed.TotalMinutes:0.0} min ({fields.Count} a la vez); buffs compartidos: {(share ? "si" : "no")}");

        foreach (var group in results.GroupBy(r => (r.Resets, r.Level, r.A.Length)).OrderBy(g => g.Key))
        {
            var perClass = names.Select((name, i) =>
            {
                // Solo cruces donde la clase esta en un equipo y no en el otro.
                var own = group.Where(r => r.A.Contains(i) != r.B.Contains(i)).ToList();
                return own.Count == 0 ? $"{name} -" : $"{name} {100 * own.Average(r => r.A.Contains(i) ? r.Win : 1 - r.Win):0}";
            });
            var ranking = group.SelectMany(r => new[] { (Team: Team(r.A), r.Win), (Team: Team(r.B), Win: 1 - r.Win) })
                .GroupBy(t => t.Team).Select(g => (g.Key, Wins: 100 * g.Average(t => t.Win))).OrderByDescending(t => t.Wins).ToList();
            var seconds = group.Select(r => r.Seconds).Order().ToList();
            Console.WriteLine($"=== {group.Key.Item1}:{group.Key.Item2} {group.Key.Item3}v{group.Key.Item3}: {group.Count()} duelos, mediana {seconds[seconds.Count / 2]:0} s, sin ganador {seconds.Count(s => s >= LimitSeconds)}");
            Console.WriteLine($"   muertes causadas por un companero: {100.0 * group.Sum(r => r.Friendly) / Math.Max(1, group.Sum(r => r.Deaths)):0} %");
            Console.WriteLine($"   victorias % con la clase en el equipo: {string.Join(", ", perClass)}");
            Console.WriteLine($"   mejores: {string.Join(", ", ranking.Take(3).Select(t => $"{t.Key} {t.Wins:0}"))} | peores: {string.Join(", ", ranking.TakeLast(3).Select(t => $"{t.Key} {t.Wins:0}"))}");
        }

        foreach (var error in errors.GroupBy(e => e).OrderByDescending(g => g.Count()).Take(5))
        {
            Console.WriteLine($"ERROR x{error.Count()} {error.Key}");
        }
    }

    private static async Task<List<(GameMapDefinition Map, Point Point)>> FindFieldsAsync(GameContext gameContext, int count)
    {
        var fields = new List<(GameMapDefinition, Point)>();
        foreach (var number in gameContext.Configuration.Maps.Where(m => m.Discriminator == 0).Select(m => (ushort)m.Number).Order())
        {
            var map = await gameContext.GetMapAsync(number);
            if (map is null)
            {
                continue;
            }

            for (var x = 16; x < 225 && fields.Count < count; x += 24)
            {
                for (var y = 16; y < 225 && fields.Count < count; y += 24)
                {
                    var spot = Enumerable.Range(0, 8).SelectMany(dx => Enumerable.Range(0, 8).Select(dy => (X: x + dx, Y: y + dy)))
                        .FirstOrDefault(p => Enumerable.Range(0, 3).All(i => Enumerable.Range(0, 5).All(j => map.Terrain.WalkMap[p.X + i, p.Y + j] && !map.Terrain.SafezoneMap[p.X + i, p.Y + j])));
                    if (spot != default)
                    {
                        fields.Add((map.Definition, new Point((byte)spot.X, (byte)spot.Y)));
                    }
                }
            }
        }

        return fields;
    }

    private static async Task<Result> DuelAsync(GameConfiguration configuration, GameContext gameContext, (GameMapDefinition Map, Point Point) field, int[] familiesA, int[] familiesB, int resets, int level, bool share)
    {
        var teams = new[] { new List<LiveDuels.Fighter>(), new List<LiveDuels.Fighter>() };
        var parties = new List<Party>();
        try
        {
            await Building.WaitAsync();
            try
            {
                for (var side = 0; side < 2; side++)
                {
                    var families = side == 0 ? familiesA : familiesB;
                    for (var i = 0; i < families.Length; i++)
                    {
                        var point = new Point((byte)(field.Point.X + (side * 2)), (byte)(field.Point.Y + i));
                        var fighter = await LiveDuels.CreateAsync(configuration, gameContext, families[i], resets, level, field.Map, point);

                        // Electric Spike le quita 20 % de vida a toda la party en cada uso: en equipo, el Dark Lord usa Fire Burst.
                        teams[side].Add(fighter.Skill.Number == 65 ? fighter with { Skill = configuration.Skills.First(k => k.Number == 61) } : fighter);
                    }

                    var party = gameContext.PartyManager.CreateParty();
                    parties.Add(party);
                    foreach (var member in teams[side])
                    {
                        await party.AddAsync(member.Bot);
                    }

                    if (share)
                    {
                        await ShareBuffsAsync(configuration, teams[side], families);
                    }
                }
            }
            finally
            {
                Building.Release();
            }

            using var done = new CancellationTokenSource(TimeSpan.FromSeconds(LimitSeconds));
            var clock = Stopwatch.StartNew();
            // El muerto revive en el pueblo: se anota la muerte y queda fuera del duelo.
            var fallen = new ConcurrentDictionary<LiveDuels.Fighter, bool>();
            var (deaths, friendly) = (0, 0);
            foreach (var fighter in teams.SelectMany(t => t))
            {
                fighter.Bot.Died += (_, info) =>
                {
                    if (fallen.TryAdd(fighter, true))
                    {
                        Interlocked.Increment(ref deaths);
                        if (teams.First(t => t.Contains(fighter)).Any(mate => mate != fighter && mate.Bot.Name == info.KillerName))
                        {
                            Interlocked.Increment(ref friendly);
                        }
                    }
                };
            }

            bool Stands(LiveDuels.Fighter f) => f.Bot.IsAlive && !fallen.ContainsKey(f);
            // A igual vida, a quien se pega primero va al azar en cada duelo: con el orden fijo, el primero de la lista recibia todo.
            var order = teams.SelectMany(t => t).ToDictionary(f => f, _ => Random.Shared.Next());
            var fights = teams[0].Select(f => FightAsync(f, teams[1], Stands, order, done.Token)).Concat(teams[1].Select(f => FightAsync(f, teams[0], Stands, order, done.Token))).ToList();
            while (teams.All(t => t.Any(Stands)) && !done.IsCancellationRequested)
            {
                await Task.Delay(50);
            }

            var seconds = done.IsCancellationRequested ? LimitSeconds : clock.Elapsed.TotalSeconds;
            var aliveA = teams[0].Count(Stands);
            var aliveB = teams[1].Count(Stands);

            // Sin ganador en el limite: gana el que conserva mas gente.
            var win = aliveA == aliveB ? 0.5 : aliveA > aliveB ? 1.0 : 0.0;
            await done.CancelAsync();
            await Task.WhenAll(fights);
            return new Result(resets, level, familiesA, familiesB, win, seconds, aliveA, aliveB, deaths, friendly);
        }
        finally
        {
            await Task.Delay(500);
            await Building.WaitAsync();
            try
            {
                foreach (var party in parties)
                {
                    await party.DisposeAsync();
                }

                foreach (var fighter in teams.SelectMany(t => t))
                {
                    await fighter.DisposeAsync();
                }
            }
            finally
            {
                Building.Release();
            }
        }
    }

    // Cada uno pone a sus companeros los buffs que el juego deja poner a otros, con su propia energia.
    private static async Task ShareBuffsAsync(GameConfiguration configuration, List<LiveDuels.Fighter> team, int[] families)
    {
        for (var caster = 0; caster < team.Count; caster++)
        {
            foreach (var number in Calibration.Buffs[families[caster]])
            {
                var skill = configuration.Skills.First(s => s.Number == number);
                var shared = skill.Target == SkillTarget.ImplicitParty || (skill.Target == SkillTarget.Explicit && skill.TargetRestriction != SkillTargetRestriction.Self);
                if (!shared)
                {
                    continue;
                }

                foreach (var member in team)
                {
                    if (member != team[caster])
                    {
                        await member.Bot.ApplyMagicEffectAsync(team[caster].Bot, new SkillEntry { Skill = skill, Level = 0 });
                    }
                }
            }
        }

        foreach (var fighter in team)
        {
            var attributes = fighter.Bot.Attributes!;
            attributes[Stats.CurrentHealth] = attributes[Stats.MaximumHealth];
            attributes[Stats.CurrentShield] = attributes[Stats.MaximumShield];
        }
    }

    private static async Task FightAsync(LiveDuels.Fighter attacker, List<LiveDuels.Fighter> enemies, Func<LiveDuels.Fighter, bool> stands, Dictionary<LiveDuels.Fighter, int> order, CancellationToken token)
    {
        var bot = attacker.Bot;
        var attributes = bot.Attributes!;
        try
        {
            await Task.Delay(Random.Shared.Next((int)(1000 / AttacksPerSecond)), token);
            var curses = new Queue<Skill>(attacker.Curses);
            var potion = Stopwatch.StartNew();
            var queued = new Queue<Skill>();
            var next = Stopwatch.StartNew();
            var due = TimeSpan.Zero;
            OfflinePlayerTarget? current = null;
            while (!token.IsCancellationRequested && stands(attacker))
            {
                var target = enemies.Where(stands)
                    .OrderBy(e => (e.Bot.Attributes![Stats.CurrentHealth] + e.Bot.Attributes[Stats.CurrentShield]) / (e.Bot.Attributes[Stats.MaximumHealth] + e.Bot.Attributes[Stats.MaximumShield]))
                    .ThenBy(e => order[e])
                    .FirstOrDefault()?.Bot;
                if (target is null)
                {
                    break;
                }

                if (attacker.HasRaven && current?.Bot != target && bot.PetCommandManager is { } raven)
                {
                    current = new OfflinePlayerTarget(target);
                    await raven.SetBehaviourAsync(PetBehaviour.AttackTarget, target);
                }

                attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
                attributes[Stats.CurrentAbility] = attributes[Stats.MaximumAbility];
                if (potion.Elapsed.TotalSeconds >= 1)
                {
                    potion.Restart();
                    attributes[Stats.CurrentHealth] = Math.Min(attributes[Stats.MaximumHealth], attributes[Stats.CurrentHealth] + (attributes[Stats.MaximumHealth] * 0.01f));
                    attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.MaximumShield], attributes[Stats.CurrentShield] + (attributes[Stats.MaximumShield] * 0.01f));
                }

                if (attributes[Stats.IsStunned] <= 0 && attributes[Stats.IsAsleep] <= 0)
                {
                    if (curses.Count > 0)
                    {
                        await LiveDuels.PerformAsync(bot, target, curses.Dequeue());
                    }
                    else
                    {
                        if (queued.Count == 0)
                        {
                            foreach (var skill in attacker.Combo.Length > 0 && Random.Shared.Next(2) == 0 ? attacker.Combo : [attacker.Skill])
                            {
                                queued.Enqueue(skill);
                            }
                        }

                        await LiveDuels.PerformAsync(bot, target, queued.Dequeue());
                    }
                }

                due += TimeSpan.FromSeconds(1 / AttacksPerSecond);
                var wait = due - next.Elapsed;
                if (wait > TimeSpan.Zero)
                {
                    await Task.Delay(wait, token);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // termino el duelo
        }
    }

    private sealed record OfflinePlayerTarget(MUnique.OpenMU.GameLogic.Offline.OfflinePlayer Bot);

    private sealed record Result(int Resets, int Level, int[] A, int[] B, double Win, double Seconds, int AliveA, int AliveB, int Deaths, int Friendly);
}
