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

    private static readonly ConcurrentDictionary<string, int> Notes = new();

    // El juego no aguanta que se armen o desarmen muchos personajes a la vez; las peleas si van en paralelo.
    private static readonly SemaphoreSlim Building = new(1, 1);

    public static async Task RunAsync(GameConfiguration configuration, GameContext gameContext, int duels, IReadOnlyList<(int Resets, int Level)> points, int atOnce, string output)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        feature.Configuration = new MuNormalConfiguration { UseStatCurve = true, JournalDirectory = string.Empty, BossRooms = false };

        var count = Calibration.Names.Length;
        var pairs = (from a in Enumerable.Range(0, count) from b in Enumerable.Range(a + 1, count - a - 1) select (A: a, B: b)).ToList();

        // Por rondas: si se corta antes, todos los niveles y cruces tienen casi la misma cantidad.
        var jobs = new ConcurrentQueue<(int Resets, int Level, int A, int B)>(
            from round in Enumerable.Range(0, duels) from point in points from pair in pairs select (point.Resets, point.Level, pair.A, pair.B));
        var total = jobs.Count;
        var fields = await FindFieldsAsync(gameContext, atOnce);
        atOnce = Math.Min(Math.Min(atOnce, fields.Count), total);

        var results = new ConcurrentBag<Result>();
        var errors = new ConcurrentBag<string>();

        // Un duelo solo antes de repartir: la primera vez el juego prepara cosas que no aguantan partir a la vez.
        await DuelAsync(configuration, gameContext, fields[0], 0, 1, points[0].Resets, points[0].Level);
        var clock = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        var usedBefore = process.TotalProcessorTime;
        long peakMemory = 0;
        using var finished = new CancellationTokenSource();
        var watch = Task.Run(async () =>
        {
            var lastLine = 0.0;
            while (!finished.IsCancellationRequested)
            {
                await Task.WhenAny(Task.Delay(1000, finished.Token));
                process.Refresh();
                peakMemory = Math.Max(peakMemory, process.WorkingSet64);
                if (clock.Elapsed.TotalSeconds - lastLine >= 60)
                {
                    lastLine = clock.Elapsed.TotalSeconds;
                    Console.WriteLine($"... {results.Count}/{total} duelos en {clock.Elapsed.TotalMinutes:0} min");
                }
            }
        });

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
                    errors.Add($"{Calibration.Names[job.A]}-{Calibration.Names[job.B]}: {ex.Message} | {ex.StackTrace?.Split('\n').Take(3).Aggregate(string.Empty, (all, line) => all + line.Trim() + " / ")}");
                }
            }
        }));

        await finished.CancelAsync();
        await watch;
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
        Console.WriteLine($"RENDIMIENTO: {results.Count} duelos, {atOnce} a la vez, {clock.Elapsed.TotalMinutes:0.0} min = {results.Count / clock.Elapsed.TotalMinutes:0} duelos/min; "
                          + $"procesador {100 * cpu:0} %; memoria {peakMemory / (1024.0 * 1024 * 1024):0.0} GB; "
                          + $"ataques por segundo (meta {AttacksPerSecond}): mediana {(rates.Count == 0 ? 0 : rates[rates.Count / 2]):0.00}, peor 5 % {(rates.Count == 0 ? 0 : rates[rates.Count / 20]):0.00}");
        foreach (var note in Notes.Keys.Order())
        {
            Console.WriteLine("NOTA " + note);
        }

        foreach (var error in errors.GroupBy(e => e).OrderByDescending(g => g.Count()).Take(5))
        {
            Console.WriteLine($"ERROR x{error.Count()} {error.Key}");
        }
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
            await done.CancelAsync();
            await Task.WhenAll(fights);
            return new Result(resets, level, familyA, familyB, win, seconds, Taken(two.Bot), Taken(one.Bot), one.Casts / seconds, two.Casts / seconds);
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
                    await PerformAsync(bot, target, attacker.Skill);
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

    private static async Task PerformAsync(OfflinePlayer bot, OfflinePlayer target, Skill skill)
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

    private static async Task<Fighter> CreateAsync(GameConfiguration configuration, GameContext gameContext, int family, int resets, int level, GameMapDefinition map, Point point)
    {
        var progress = (resets * 400) + level;
        var name = "V" + Interlocked.Increment(ref created);
        var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(0) };
        var account = bot.PersistenceContext.CreateNew<Account>();
        account.LoginName = "v" + name;
        account.Vault = bot.PersistenceContext.CreateNew<ItemStorage>();
        bot.Account = account;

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

        character.CurrentMap = map;
        character.PositionX = point.X;
        character.PositionY = point.Y;
        character.Inventory = bot.PersistenceContext.CreateNew<ItemStorage>();
        account.Characters.Add(character);

        var tier = progress <= 150 ? 0 : progress <= 300 ? 1 : 2;
        var attackNumber = Calibration.Skills[family][tier];
        var curses = family == 5 && progress >= 150 ? new[] { 221, 222 } : [];
        foreach (var number in curses.Append(attackNumber))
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

        // El juego no deja usar una habilidad sin sus requisitos: como un jugador, pone los puntos que le pide su ataque.
        foreach (var requirement in configuration.Skills.First(s => s.Number == attackNumber).Requirements)
        {
            var stat = requirement.Attribute == Stats.TotalEnergy ? Stats.BaseEnergy
                : requirement.Attribute == Stats.TotalLeadership ? Stats.BaseLeadership
                : requirement.Attribute == Stats.TotalStrength ? Stats.BaseStrength
                : requirement.Attribute == Stats.TotalAgility ? Stats.BaseAgility
                : null;
            if (stat is not null && bot.Attributes![requirement.Attribute!] < requirement.MinimumValue)
            {
                bot.Attributes[stat] += requirement.MinimumValue - bot.Attributes[requirement.Attribute!] + 1;
            }
        }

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

        if (progress >= 150)
        {
            foreach (var number in Calibration.Buffs[family])
            {
                await bot.ApplyMagicEffectAsync(bot, new SkillEntry { Skill = configuration.Skills.First(s => s.Number == number), Level = 0 });
            }
        }

        var attributes = bot.Attributes!;
        attributes[Stats.CurrentHealth] = attributes[Stats.MaximumHealth];
        attributes[Stats.CurrentShield] = attributes[Stats.MaximumShield];
        attributes[Stats.CurrentMana] = attributes[Stats.MaximumMana];
        attributes[Stats.CurrentAbility] = attributes[Stats.MaximumAbility];

        bool CanUse(int number) => configuration.Skills.First(s => s.Number == number).Requirements.All(r => attributes[r.Attribute] >= r.MinimumValue);
        if (!CanUse(attackNumber))
        {
            throw new InvalidOperationException($"{Calibration.Names[family]} nivel {progress} no puede usar su ataque {attackNumber}");
        }

        // Las maldiciones que todavia no puede usar, se las salta.
        foreach (var number in curses.Where(n => !CanUse(n)))
        {
            Notes[$"{Calibration.Names[family]} nivel {progress} aun no puede usar {configuration.Skills.First(s => s.Number == number).Name}"] = 0;
        }

        curses = curses.Where(CanUse).ToArray();

        SkillEntry Find(int number) => character.LearnedSkills.First(s => s.Skill!.Number == number);
        return new Fighter(bot, Find(attackNumber).Skill!, curses.Select(n => Find(n).Skill!).ToArray(), family == 4);
    }

    private static double Taken(OfflinePlayer victim)
    {
        var attributes = victim.Attributes!;
        var maximum = attributes[Stats.MaximumHealth] + attributes[Stats.MaximumShield];
        var left = victim.IsAlive ? attributes[Stats.CurrentHealth] + attributes[Stats.CurrentShield] : 0;
        return Math.Max(0, 1 - (left / maximum));
    }

    private sealed record Result(int Resets, int Level, int A, int B, double Win, double Seconds, double PartA, double PartB, double RateA, double RateB);

    private sealed record Fighter(OfflinePlayer Bot, Skill Skill, Skill[] Curses, bool HasRaven) : IAsyncDisposable
    {
        public int Casts { get; set; }

        public async ValueTask DisposeAsync()
        {
            await this.Bot.DisconnectAsync();
            await this.Bot.DisposeAsync();
        }
    }
}
