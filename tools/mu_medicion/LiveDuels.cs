// "vivo <duelos por cruce> [reset:nivel ...]": bots de cada clase se pelean en tiempo real con las habilidades del juego.
// A diferencia de "verificar", cada golpe pasa por la accion real de la habilidad (fallos, efectos, mana, mascotas,
// reglas entre jugadores). Siguen siendo supuestos: 1,2 ataques por segundo, sin combo, sin moverse y la pocion del 1 %.
using System.Collections.Concurrent;
using System.Diagnostics;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Pathfinding;

internal static class LiveDuels
{
    private const double AttacksPerSecond = 1.2;
    private const double PotionShare = 0.01;
    private const int LimitSeconds = 60;

    private static readonly TargetedSkillDefaultPlugin DefaultPlugin = new();

    private static int created;

    // El juego no aguanta que se armen o desarmen muchos personajes a la vez; las peleas si van en paralelo.
    private static readonly SemaphoreSlim Building = new(1, 1);

    private static readonly ConcurrentQueue<string> Errors = new();

    public static async Task RunAsync(GameConfiguration configuration, GameContext gameContext, int duels, IReadOnlyList<(int Resets, int Level)> points, int atOnce, string output)
    {
        var rules = SetUp(gameContext);
        var clock = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var usedBefore = process.TotalProcessorTime;
        var results = await BatchAsync(configuration, gameContext, duels, points, atOnce);
        process.Refresh();
        var cpu = (process.TotalProcessorTime - usedBefore) / clock.Elapsed / Environment.ProcessorCount;

        await File.WriteAllLinesAsync(output, results
            .Select(r => string.Join(';', r.Resets, r.Level, Calibration.Names[r.A], Calibration.Names[r.B], r.Win, r.Seconds.ToString("0.00"), r.PartA.ToString("0.000"), r.PartB.ToString("0.000"), r.RateA.ToString("0.00"), r.RateB.ToString("0.00")))
            .Prepend("resets;nivel;a;b;gana_a;segundos;vida_que_quita_a;vida_que_quita_b;ataques_s_a;ataques_s_b"));

        foreach (var point in points)
        {
            Report(results.Where(r => r.Resets == point.Resets && r.Level == point.Level).ToList(), point.Resets, point.Level);
        }

        var rates = results.SelectMany(r => new[] { r.RateA, r.RateB }).Where(r => r > 0).Order().ToList();
        Console.WriteLine($"RENDIMIENTO: {results.Count} duelos, {clock.Elapsed.TotalMinutes:0.0} min = {results.Count / clock.Elapsed.TotalMinutes:0} duelos/min; "
                          + $"procesador {100 * cpu:0} %; memoria {process.PeakWorkingSet64 / (1024.0 * 1024 * 1024):0.0} GB; "
                          + $"ataques por segundo (meta {AttacksPerSecond}): mediana {(rates.Count == 0 ? 0 : rates[rates.Count / 2]):0.00}, peor 5 % {(rates.Count == 0 ? 0 : rates[rates.Count / 20]):0.00}");
        PrintErrors();
    }

    /// <summary>
    /// Ajusta la tabla de duelos repitiendo duelos en vivo: en cada vuelta corrige cada cruce para que los dos se quiten
    /// la vida al mismo ritmo y el duelo dure lo que se busca. Deja la tabla en <paramref name="file"/> despues de cada vuelta.
    /// </summary>
    public static async Task CalibrateAsync(GameConfiguration configuration, GameContext gameContext, int duels, int rounds, IReadOnlyList<(int Resets, int Level)> points, int atOnce, string file, bool byWins = false)
    {
        const double TargetSeconds = 20.0;
        var rules = SetUp(gameContext);
        var count = Calibration.Names.Length;
        var start = File.Exists(file) ? await File.ReadAllTextAsync(file) : rules.DuelTable;
        var table = new SortedDictionary<int, double[]>(start.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(row => row.Trim().Split(':'))
            .ToDictionary(v => int.Parse(v[0]), v => v[2].Split(',').Select(f => double.Parse(f) * double.Parse(v[1])).ToArray()));

        var original = table.ToDictionary(row => row.Key, row => row.Value.ToArray());

        string Write() => string.Join(';', table.Select(row =>
        {
            var geometric = Math.Exp(row.Value.Average(Math.Log));
            return $"{row.Key}:{geometric:0.####}:{string.Join(',', row.Value.Select(f => (f / geometric).ToString("0.####")))}";
        }));

        for (var round = 1; round <= rounds; round++)
        {
            rules.DuelTable = Write();
            var results = await BatchAsync(configuration, gameContext, duels, points, atOnce);
            var damping = round <= rounds / 2 ? 0.7 : 0.4;
            foreach (var point in points)
            {
                if (!table.TryGetValue((point.Resets * 400) + point.Level, out var factors))
                {
                    continue;
                }

                var changes = new List<double>[count];
                for (var i = 0; i < count; i++)
                {
                    changes[i] = [];
                }

                foreach (var cross in results.Where(r => r.Resets == point.Resets && r.Level == point.Level).GroupBy(r => (r.A, r.B)))
                {
                    var wins = cross.Average(r => r.Win);
                    var seconds = cross.Sum(r => r.Seconds);

                    // Lo que baja la vida del rival por segundo, ya descontada la pocion.
                    void Correct(int attacker, int defender, double part, double won)
                    {
                        var rate = Math.Max(0.005, part / seconds);
                        var wanted = (1 / TargetSeconds + PotionShare) / (rate + PotionShare);
                        var change = byWins
                            ? Math.Exp(-0.3 * damping * (won - 0.5))
                            : Math.Clamp(Math.Pow(wanted, damping), 0.6, 1.6) * (1 - (0.08 * damping * (won - 0.5)));
                        var index = (attacker * count) + defender;
                        var first = original[(point.Resets * 400) + point.Level][index];
                        factors[index] = Math.Clamp(factors[index] * change, first * 0.35, first * 2.5);
                        changes[attacker].Add(change);
                    }

                    Correct(cross.Key.A, cross.Key.B, cross.Sum(r => r.PartA), wins);
                    Correct(cross.Key.B, cross.Key.A, cross.Sum(r => r.PartB), 1 - wins);
                }

                // Los duelos entre iguales no se miden: siguen al resto de su clase.
                for (var i = 0; i < count; i++)
                {
                    if (changes[i].Count > 0)
                    {
                        factors[(i * count) + i] *= Math.Exp(changes[i].Average(Math.Log));
                    }
                }
            }

            await File.WriteAllTextAsync(file, Write());
            await File.WriteAllTextAsync($"{Path.GetFileNameWithoutExtension(file)}_medida{round}.txt", rules.DuelTable);

            var rates = results.SelectMany(r => new[] { r.RateA, r.RateB }).Where(r => r > 0).Order().ToList();
            using var process = Process.GetCurrentProcess();
            Console.WriteLine($"   {DateTime.Now:HH:mm:ss}; ataques/s {rates[rates.Count / 2]:0.00}; memoria {process.WorkingSet64 / (1024.0 * 1024 * 1024):0.0} GB; "
                              + $"vida quitada/s {results.Average(r => (r.PartA + r.PartB) / 2 / r.Seconds):0.0000}");

            var worstClass = points.Select(point =>
            {
                var here = results.Where(r => r.Resets == point.Resets && r.Level == point.Level).ToList();
                return Enumerable.Range(0, count).Max(i => here.Where(r => r.A == i || r.B == i).Select(r => r.A == i ? r.Win : 1 - r.Win).DefaultIfEmpty(0).Average());
            }).ToList();
            var ordered = results.Select(r => r.Seconds).Order().ToList();
            Console.WriteLine($"vuelta {round}/{rounds}: {results.Count} duelos; duelo mediano {ordered[ordered.Count / 2]:0.0} s; "
                              + $"mejor clase de cada nivel, en promedio {100 * worstClass.Average():0} %, la peor {100 * worstClass.Max():0} %; niveles sobre 60 %: {worstClass.Count(w => w > 0.6)} de {points.Count}");
            PrintErrors();
        }
    }

    /// <summary>
    /// Ajusta solo el dano que hace una clase (sus 6 factores como atacante) en las filas pedidas de la tabla del juego, o en las
    /// de la correccion +15 (con EQUIPO15=1). Lo demas no cambia. Deja la tabla completa en "file".
    /// </summary>
    public static async Task CalibrateClassAsync(GameConfiguration configuration, GameContext gameContext, int family, int duels, int rounds, IReadOnlyList<(int Resets, int Level)> points, int atOnce, string file)
    {
        var rules = SetUp(gameContext);
        var gear = Environment.GetEnvironmentVariable("EQUIPO15") == "1";
        var count = Calibration.Names.Length;
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var start = File.Exists(file) ? await File.ReadAllTextAsync(file) : gear ? rules.TopGearDuelTable : rules.DuelTable;
        var table = start.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(row => row.Trim().Split(':'))
            .ToDictionary(v => int.Parse(v[0]), v => (Length: v[1], Factors: v[2].Split(',').Select(f => double.Parse(f, culture)).ToArray()));
        string Write() => string.Join(';', table.OrderBy(row => row.Key)
            .Select(row => $"{row.Key}:{row.Value.Length}:{string.Join(',', row.Value.Factors.Select(f => f.ToString("0.####", culture)))}"));
        var original = table.ToDictionary(row => row.Key, row => row.Value.Factors.ToArray());

        for (var round = 1; round <= rounds; round++)
        {
            if (gear)
            {
                rules.TopGearDuelTable = Write();
            }
            else
            {
                rules.DuelTable = Write();
            }

            var results = await BatchAsync(configuration, gameContext, duels, points, atOnce, family);
            var damping = round <= rounds / 2 ? 0.8 : 0.4;
            foreach (var point in points)
            {
                if (!table.TryGetValue((point.Resets * 400) + point.Level, out var row))
                {
                    continue;
                }

                foreach (var cross in results.Where(r => r.Resets == point.Resets && r.Level == point.Level).GroupBy(r => (r.A, r.B)))
                {
                    var first = cross.Key.A == family;
                    var other = first ? cross.Key.B : cross.Key.A;
                    var won = cross.Average(r => first ? r.Win : 1 - r.Win);
                    var own = cross.Sum(r => first ? r.PartA : r.PartB);
                    var theirs = cross.Sum(r => first ? r.PartB : r.PartA);
                    var seconds = cross.Sum(r => r.Seconds);

                    // La clase debe bajar la vida del rival tan rapido como el rival la suya.
                    var ratio = ((theirs / seconds) + PotionShare) / ((own / seconds) + PotionShare);
                    var change = Math.Clamp(Math.Pow(ratio, damping * 0.6), 0.75, 1.35) * (1 - (0.25 * damping * (won - 0.5)));
                    var index = (family * count) + other;
                    var before = original[(point.Resets * 400) + point.Level][index];
                    row.Factors[index] = Math.Clamp(row.Factors[index] * change, before * 0.5, before * 3);
                }
            }

            await File.WriteAllTextAsync(file, Write());
            var perPoint = results.GroupBy(r => (r.Resets, r.Level))
                .Select(g => 100 * g.Average(r => r.A == family ? r.Win : 1 - r.Win)).ToList();
            var ordered = results.Select(r => r.Seconds).Order().ToList();
            Console.WriteLine($"vuelta {round}/{rounds}: {results.Count} duelos; mediano {ordered[ordered.Count / 2]:0.0} s; "
                              + $"{Calibration.Names[family]} gana {perPoint.Average():0} % (de {perPoint.Min():0} a {perPoint.Max():0} segun el nivel)");
            PrintErrors();
        }
    }

    /// <summary>Ajusta la correccion del equipo +15 (49 factores, clase contra clase) con duelos en vivo; necesita EQUIPO15=1.</summary>
    public static async Task CalibrateGearAsync(GameConfiguration configuration, GameContext gameContext, int duels, int rounds, IReadOnlyList<(int Resets, int Level)> points, int atOnce, string file)
    {
        const double TargetSeconds = 19.0;
        var rules = SetUp(gameContext);
        var count = Calibration.Names.Length;
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var start = File.Exists(file) ? await File.ReadAllTextAsync(file) : string.Empty;
        var factors = start.Length == 0 ? Enumerable.Repeat(1.0, count * count).ToArray() : start.Split(',').Select(v => double.Parse(v, culture)).ToArray();
        string Write() => string.Join(',', factors.Select(f => f.ToString("0.####", culture)));

        for (var round = 1; round <= rounds; round++)
        {
            rules.TopGearDuelTable = "1:1:" + Write();
            var results = await BatchAsync(configuration, gameContext, duels, points, atOnce);
            var damping = round <= rounds / 2 ? 0.7 : 0.4;
            var changes = Enumerable.Range(0, count).Select(_ => new List<double>()).ToArray();
            foreach (var cross in results.GroupBy(r => (r.A, r.B)))
            {
                var wins = cross.Average(r => r.Win);
                var seconds = cross.Sum(r => r.Seconds);

                void Correct(int attacker, int defender, double part, double won)
                {
                    var rate = Math.Max(0.005, part / seconds);
                    var wanted = ((1 / TargetSeconds) + PotionShare) / (rate + PotionShare);
                    var change = Math.Clamp(Math.Pow(wanted, damping), 0.6, 1.6) * (1 - (0.08 * damping * (won - 0.5)));
                    var index = (attacker * count) + defender;
                    factors[index] = Math.Clamp(factors[index] * change, 0.3, 2.5);
                    changes[attacker].Add(change);
                }

                Correct(cross.Key.A, cross.Key.B, cross.Sum(r => r.PartA), wins);
                Correct(cross.Key.B, cross.Key.A, cross.Sum(r => r.PartB), 1 - wins);
            }

            for (var i = 0; i < count; i++)
            {
                if (changes[i].Count > 0)
                {
                    factors[(i * count) + i] *= Math.Exp(changes[i].Average(Math.Log));
                }
            }

            await File.WriteAllTextAsync(file, Write());
            var ordered = results.Select(r => r.Seconds).Order().ToList();
            var perClass = Enumerable.Range(0, count).Select(i => results.Where(r => r.A == i || r.B == i).Select(r => r.A == i ? r.Win : 1 - r.Win).Average()).ToList();
            Console.WriteLine($"vuelta {round}/{rounds}: {results.Count} duelos; mediano {ordered[ordered.Count / 2]:0.0} s; "
                              + string.Join(' ', perClass.Select((w, i) => $"{Calibration.Names[i]} {100 * w:0}")));
            PrintErrors();
        }
    }

    internal static MuNormalConfiguration SetUp(GameContext gameContext)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        var rules = new MuNormalConfiguration { UseStatCurve = true, JournalDirectory = string.Empty, BossRooms = false };
        if (Environment.GetEnvironmentVariable("SIN_CORRECCION") == "1")
        {
            rules.TopGearDuelTable = string.Empty;
        }

        if (Environment.GetEnvironmentVariable("BUFF_ALIADO") is { } share)
        {
            rules.AllyBuffFactor = double.Parse(share, System.Globalization.CultureInfo.InvariantCulture);
        }

        feature.Configuration = rules;
        return rules;
    }

    private static void PrintErrors()
    {
        foreach (var error in Errors.GroupBy(e => e).OrderByDescending(g => g.Count()).Take(5))
        {
            Console.WriteLine($"ERROR x{error.Count()} {error.Key}");
        }

        Errors.Clear();
    }

    private static async Task<List<Result>> BatchAsync(GameConfiguration configuration, GameContext gameContext, int duels, IReadOnlyList<(int Resets, int Level)> points, int atOnce, int? onlyClass = null)
    {
        var count = Calibration.Names.Length;
        var pairs = (from a in Enumerable.Range(0, count) from b in Enumerable.Range(a + 1, count - a - 1) select (A: a, B: b)).Where(p => onlyClass is null || p.A == onlyClass || p.B == onlyClass).ToList();

        // Por rondas: si se corta antes, todos los niveles y cruces tienen casi la misma cantidad.
        var jobs = new ConcurrentQueue<(int Resets, int Level, int A, int B)>(
            from round in Enumerable.Range(0, duels) from point in points from pair in pairs select (point.Resets, point.Level, pair.A, pair.B));
        var fields = await FindFieldsAsync(gameContext, atOnce);
        atOnce = Math.Min(Math.Min(atOnce, fields.Count), jobs.Count);
        var results = new ConcurrentBag<Result>();

        // Un duelo solo antes de repartir: la primera vez el juego prepara cosas que no aguantan partir a la vez.
        await DuelAsync(configuration, gameContext, fields[0], 0, 1, points[0].Resets, points[0].Level);

        // Cada trabajador tiene su claro: ninguna habilidad de area alcanza a otra pareja.
        await Task.WhenAll(Enumerable.Range(0, atOnce).Select(async worker =>
        {
            await Task.Delay(Random.Shared.Next(5000)); // que no partan todos en el mismo instante
            while (jobs.TryDequeue(out var job))
            {
                try
                {
                    results.Add(await DuelAsync(configuration, gameContext, fields[worker], job.A, job.B, job.Resets, job.Level));
                }
                catch (Exception ex)
                {
                    Errors.Enqueue($"{Calibration.Names[job.A]}-{Calibration.Names[job.B]}: {ex.Message}");
                }
            }
        }));

        return results.ToList();
    }

    private static void Report(IReadOnlyList<Result> results, int resets, int level)
    {
        if (results.Count == 0)
        {
            return;
        }

        var names = Calibration.Names;
        var perClass = names.Select((name, i) =>
        {
            var own = results.Where(r => r.A == i || r.B == i).ToList();
            var wins = own.Count == 0 ? 0 : 100 * own.Average(r => r.A == i ? r.Win : 1 - r.Win);
            var seconds = own.Sum(r => r.Seconds);
            var dealt = seconds <= 0 ? 0 : 100 * own.Sum(r => r.A == i ? r.PartA : r.PartB) / seconds;
            return $"{name} {wins:0} ({dealt:0.0})";
        });
        var crosses = results.GroupBy(r => (r.A, r.B)).OrderBy(g => g.Key)
            .Select(g => $"{names[g.Key.A]}-{names[g.Key.B]} {100 * g.Average(r => r.Win):0} ({g.Average(r => r.Seconds):0} s)");
        var ordered = results.Select(r => r.Seconds).Order().ToList();

        Console.WriteLine($"=== {resets} resets nivel {level}: {results.Count} duelos ===");
        Console.WriteLine($"victorias % (y vida del rival que quita por segundo %): {string.Join(", ", perClass)}");
        Console.WriteLine($"duelo: mediana {ordered[ordered.Count / 2]:0} s; sin ganador en {LimitSeconds} s: {ordered.Count(s => s >= LimitSeconds)}");
        Console.WriteLine($"cruces (victorias % del primero): {string.Join(", ", crosses)}");
    }

    /// <summary>Claros fuera de zona segura, separados 18 casillas, repartidos en varios mapas.</summary>
    private static async Task<List<(GameMapDefinition Map, Point Point)>> FindFieldsAsync(GameContext gameContext, int count)
    {
        var fields = new List<(GameMapDefinition, Point)>();
        // Todos los mapas del juego, los conocidos primero.
        foreach (var number in new ushort[] { 0, 2, 3, 4, 7, 8 }.Concat(gameContext.Configuration.Maps.Where(m => m.Discriminator == 0).Select(m => (ushort)m.Number).Order()).Distinct())
        {
            var map = await gameContext.GetMapAsync(number);
            if (map is null)
            {
                continue;
            }

            for (var x = 16; x < 225 && fields.Count < count; x += 18)
            {
                for (var y = 16; y < 225 && fields.Count < count; y += 18)
                {
                    var spot = Enumerable.Range(0, 6).SelectMany(dx => Enumerable.Range(0, 6).Select(dy => (X: x + dx, Y: y + dy)))
                        .FirstOrDefault(p => Enumerable.Range(0, 3).All(d => map.Terrain.WalkMap[p.X + d, p.Y] && !map.Terrain.SafezoneMap[p.X + d, p.Y]));
                    if (spot != default)
                    {
                        fields.Add((map.Definition, new Point((byte)spot.X, (byte)spot.Y)));
                    }
                }
            }

            if (fields.Count >= count)
            {
                break;
            }
        }

        return fields;
    }

    private static async Task<Result> DuelAsync(GameConfiguration configuration, GameContext gameContext, (GameMapDefinition Map, Point Point) field, int familyA, int familyB, int resets, int level)
    {
        var progress = (resets * 400) + level;
        Fighter one;
        Fighter two;
        await Building.WaitAsync();
        try
        {
            one = await CreateAsync(configuration, gameContext, familyA, resets, level, field.Map, field.Point);
            two = await CreateAsync(configuration, gameContext, familyB, resets, level, field.Map, new Point((byte)(field.Point.X + 2), field.Point.Y));
        }
        finally
        {
            Building.Release();
        }

        try
        {
            using var done = new CancellationTokenSource(TimeSpan.FromSeconds(LimitSeconds));
            var clock = Stopwatch.StartNew();
            var fights = new[] { FightAsync(one, two, done.Token), FightAsync(two, one, done.Token) };
            while (one.Bot.IsAlive && two.Bot.IsAlive && !done.IsCancellationRequested)
            {
                await Task.Delay(50);
            }

            var seconds = done.IsCancellationRequested ? LimitSeconds : clock.Elapsed.TotalSeconds;
            var win = one.Bot.IsAlive == two.Bot.IsAlive ? 0.5 : one.Bot.IsAlive ? 1.0 : 0.0;
            var (takenByTwo, takenByOne) = (Taken(two.Bot), Taken(one.Bot));
            await done.CancelAsync();
            await Task.WhenAll(fights);
            return new Result(resets, level, familyA, familyB, win, seconds, takenByTwo, takenByOne, one.Casts / seconds, two.Casts / seconds);
        }
        finally
        {
            // Los golpes con retraso (habilidades de area) terminan antes de desarmar.
            await Task.Delay(500);
            await Building.WaitAsync();
            try
            {
                await one.DisposeAsync();
                await two.DisposeAsync();
            }
            finally
            {
                Building.Release();
            }
        }
    }

    private static async Task FightAsync(Fighter attacker, Fighter defender, CancellationToken token)
    {
        var bot = attacker.Bot;
        var target = defender.Bot;
        var attributes = bot.Attributes!;
        try
        {
            await Task.Delay(Random.Shared.Next((int)(1000 / AttacksPerSecond)), token);

            // La Summoner empieza maldiciendo, como lo haria una persona.
            foreach (var curse in attacker.Curses)
            {
                await PerformAsync(bot, target, curse);
                await Task.Delay(TimeSpan.FromSeconds(1 / AttacksPerSecond), token);
            }

            if (attacker.HasRaven && bot.PetCommandManager is { } raven)
            {
                await raven.SetBehaviourAsync(PetBehaviour.AttackTarget, target);
            }

            var potion = Stopwatch.StartNew();
            var queued = new Queue<Skill>();
            var next = Stopwatch.StartNew();
            var due = TimeSpan.Zero;
            while (!token.IsCancellationRequested && bot.IsAlive && target.IsAlive)
            {
                attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
                attributes[Stats.CurrentAbility] = attributes[Stats.MaximumAbility];
                if (potion.Elapsed.TotalSeconds >= 1)
                {
                    potion.Restart();
                    attributes[Stats.CurrentHealth] = Math.Min(attributes[Stats.MaximumHealth], attributes[Stats.CurrentHealth] + (float)(attributes[Stats.MaximumHealth] * PotionShare));
                    attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.MaximumShield], attributes[Stats.CurrentShield] + (float)(attributes[Stats.MaximumShield] * PotionShare));
                }

                // Aturdido o dormido no puede atacar.
                if (attributes[Stats.IsStunned] <= 0 && attributes[Stats.IsAsleep] <= 0)
                {
                    if (queued.Count == 0)
                    {
                        var round = attacker.Combo.Length > 0 && Random.Shared.Next(2) == 0 ? attacker.Combo : [attacker.Skill, attacker.Skill, attacker.Skill];
                        foreach (var skill in round)
                        {
                            queued.Enqueue(skill);
                        }
                    }

                    await PerformAsync(bot, target, queued.Dequeue());
                    attacker.Casts++;
                }

                // Por reloj: lo que tarde el golpe no se suma a la espera.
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

    internal static async Task PerformAsync(OfflinePlayer bot, IAttackable target, Skill skill)
    {
        bot.Rotation = bot.GetDirectionTo(target);
        if (skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitTarget or SkillType.AreaSkillExplicitHits)
        {
            var angle = (byte)(bot.Position.GetAngleDegreeTo(target.Position) / 360.0 * 255.0);
            await new AreaSkillAttackAction().AttackAsync(bot, target.Id, (ushort)skill.Number, target.Position, angle, true);
            return;
        }

        var strategy = bot.GameContext.PlugInManager.GetStrategy<short, ITargetedSkillPlugin>(skill.Number) ?? DefaultPlugin;
        await strategy.PerformSkillAsync(bot, target, (ushort)skill.Number);
    }

    internal static async Task<Fighter> CreateAsync(GameConfiguration configuration, GameContext gameContext, int family, int resets, int level, GameMapDefinition map, Point point)
    {
        var progress = (resets * 400) + level;
        var name = "V" + Interlocked.Increment(ref created);
        var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(0) };
        var account = bot.PersistenceContext.CreateNew<Account>();
        account.LoginName = "v" + name;
        account.Vault = bot.PersistenceContext.CreateNew<ItemStorage>();
        bot.Account = account;

        // El combo se abre con la mision de nivel 220: golpe de arma, Twisting y la habilidad fuerte.
        var combo = family == 1 && progress >= 220 ? new[] { 22, 41, Calibration.Skills[family][progress <= 300 ? 1 : 2] } : [];
        var characterClass = configuration.CharacterClasses.Where(c => c.Number / 4 == family).OrderBy(c => c.Number).Last();
        var character = bot.PersistenceContext.CreateNew<Character>();
        character.Id = Guid.NewGuid();
        character.Name = name;
        character.CharacterClass = characterClass;
        foreach (var attribute in characterClass.StatAttributes)
        {
            var value = attribute.Attribute == Stats.Level ? level : attribute.Attribute == Stats.Resets ? resets : attribute.BaseValue;
            character.Attributes.Add(bot.PersistenceContext.CreateNew<StatAttribute>(attribute.Attribute, value));
        }

        if (combo.Length > 0)
        {
            character.Attributes.Add(bot.PersistenceContext.CreateNew<StatAttribute>(Stats.IsSkillComboAvailable, 1));
        }

        character.CurrentMap = map;
        character.PositionX = point.X;
        character.PositionY = point.Y;
        character.Inventory = bot.PersistenceContext.CreateNew<ItemStorage>();
        account.Characters.Add(character);

        var tier = progress <= 150 ? 0 : progress <= 300 ? 1 : 2;
        var attackNumber = Calibration.Skills[family][tier];
        var curses = family == 5 && progress >= 150 ? new[] { 221, 222 } : [];
        var attacks = Calibration.Skills[family].Take(tier + 1).ToArray();
        foreach (var number in curses.Concat(combo).Concat(attacks).Distinct())
        {
            var entry = bot.PersistenceContext.CreateNew<SkillEntry>();
            entry.Skill = configuration.Skills.First(s => s.Number == number);
            character.LearnedSkills.Add(entry);
        }

        await bot.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen);
        await bot.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated);
        await bot.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection);
        await gameContext.AddPlayerAsync(bot);
        await bot.SetSelectedCharacterAsync(character);
        await bot.ClientReadyAfterMapChangeAsync();

        Calibration.SetStats(bot, characterClass, family, progress);

        await Calibration.EquipAsync(configuration, bot, characterClass, family, progress);
        // La elfa sin flechas no dispara.
        if (family == 2)
        {
            var arrows = bot.PersistenceContext.CreateNew<Item>();
            arrows.Definition = configuration.Items.First(d => d.Group == 4 && d.Number == 15);
            arrows.Durability = 255;
            if (!await bot.Inventory!.AddItemAsync(InventoryConstants.LeftHandSlot, arrows))
            {
                throw new InvalidOperationException("no entran las flechas");
            }
        }

        foreach (var number in Calibration.Buffs[family])
        {
            await bot.ApplyMagicEffectAsync(bot, new SkillEntry { Skill = configuration.Skills.First(s => s.Number == number), Level = 0 });
        }

        var attributes = bot.Attributes!;
        attributes[Stats.CurrentHealth] = attributes[Stats.MaximumHealth];
        attributes[Stats.CurrentShield] = attributes[Stats.MaximumShield];
        attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
        attributes[Stats.CurrentAbility] = attributes[Stats.MaximumAbility];

        bool CanUse(int number) => configuration.Skills.First(s => s.Number == number).Requirements
            .All(r => attributes[r.Attribute] >= r.MinimumValue || MuNormalSkillEnergy.IsWaived(bot, r.Attribute));
        attackNumber = attacks.Reverse().FirstOrDefault(CanUse, attacks[0]);
        combo = combo.All(CanUse) ? combo : [];

        SkillEntry Find(int number) => character.LearnedSkills.First(s => s.Skill!.Number == number);
        if (combo.Length > 0 && bot.ComboState is null)
        {
            throw new InvalidOperationException("el bot no tiene combo");
        }

        return new Fighter(bot, Find(attackNumber).Skill!, curses.Select(n => Find(n).Skill!).ToArray(), family == 4)
        {
            Combo = combo.Select(n => Find(n).Skill!).ToArray(),
        };
    }

    private static double Taken(OfflinePlayer victim)
    {
        var attributes = victim.Attributes!;
        var maximum = attributes[Stats.MaximumHealth] + attributes[Stats.MaximumShield];
        var left = victim.IsAlive ? attributes[Stats.CurrentHealth] + attributes[Stats.CurrentShield] : 0;
        return Math.Max(0, 1 - (left / maximum));
    }

    private sealed record Result(int Resets, int Level, int A, int B, double Win, double Seconds, double PartA, double PartB, double RateA, double RateB);

    internal sealed record Fighter(OfflinePlayer Bot, Skill Skill, Skill[] Curses, bool HasRaven) : IAsyncDisposable
    {
        public int Casts { get; set; }

        public Skill[] Combo { get; init; } = [];

        public async ValueTask DisposeAsync()
        {
            await this.Bot.DisconnectAsync();
            await this.Bot.DisposeAsync();
        }
    }
}
