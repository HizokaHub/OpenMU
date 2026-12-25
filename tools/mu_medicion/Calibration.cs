// Calibra los duelos entre clases por tramo de nivel y de reset, con el calculo de dano real del juego.
// "calibrar": genera la tabla de ajuste (duel_table.txt). "verificar": mide con la tabla puesta.
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.Pet;

internal static class Calibration
{
    private const double TargetSeconds = 18;
    private const double HitsPerSecond = 1.2;
    private const double PotionShare = 0.01;
    private const double CurseCastSeconds = 1.7;
    private const double ComboBonus = 1.12; // la mitad de las veces con combo
    private const int Samples = 600;
    private const int Duels = 400;

    // Pruebas aparte: "verificar sin-maldiciones", "verificar mg-energia" y "verificar sin-mascotas".
    private static readonly bool NoCurses = Environment.GetCommandLineArgs().Contains("sin-maldiciones");
    private static readonly bool EnergyMg = Environment.GetCommandLineArgs().Contains("mg-energia");
    private static readonly bool NoPets = Environment.GetCommandLineArgs().Contains("sin-mascotas");

    // Orden de las familias del juego (numero de clase / 4).
    internal static readonly string[] Names = ["Dw", "Dk", "Elf", "Mg", "Dl", "Sum", "Rf"];
    private const int Dk = 1;
    private const int Dl = 4;
    private const int Sum = 5;

    // Puntos calibrados: cada tramo de nivel, los dos lados de cada salto de equipo o habilidad, y los resets.
    internal static readonly (int Resets, int Level)[] Anchors =
    [
        .. new[] { 20, 50, 51, 75, 100, 125, 149, 150, 151, 175, 200, 225, 250, 275, 299, 300, 301, 350, 400 }.Select(level => (0, level)),
        (1, 100), (1, 200), (1, 300), (1, 400), (2, 1),
        .. new[] { 2, 3, 4, 6, 8, 10 }.Select(resets => (resets, 400)),
        (11, 1),
        .. new[] { 12, 15, 20, 25, 30, 35, 40, 50, 60, 70, 80, 90, 100, 110, 120, 132 }.Select(resets => (resets, 400)),
    ];

    // Puntos que no se calibraron, para comprobar lo de en medio.
    private static readonly (int Resets, int Level)[] Between =
    [
        .. new[] { 35, 63, 88, 112, 137, 163, 188, 212, 237, 262, 288, 325, 375 }.Select(level => (0, level)),
        (1, 200), (5, 400), (9, 200),
        .. new[] { 11, 17, 22, 27, 33, 45, 55, 65, 75, 85, 95, 105, 115, 126 }.Select(resets => (resets, 400)),
    ];

    internal static readonly int[][] Skills =
        [[17, 9, 14], [23, 42, 43], [24, 235, 46], [23, 55, 236], [60, 61, 65], [214, 215, 230], [260, 262, 270]];

    internal static readonly int[][] Buffs = [[16, 233], [48], [28, 27], [], [64], [218, 217], [267, 268, 266]];

    private static readonly (int Group, int Number)[][] Wings =
    [
        [(12, 1), (12, 4), (12, 37)], [(12, 2), (12, 5), (12, 36)], [(12, 0), (12, 3), (12, 38)], [(12, 2), (12, 6), (12, 39)],
        [(13, 30), (13, 30), (12, 40)], [(12, 41), (12, 42), (12, 43)], [(12, 49), (12, 49), (12, 50)],
    ];

    public static async Task RunAsync(GameConfiguration configuration, GameContext gameContext, IReadOnlyCollection<Account> accounts, bool verify)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        var table = !verify ? string.Empty : File.Exists("duel_table.txt") ? await File.ReadAllTextAsync("duel_table.txt") : new MuNormalConfiguration().DuelTable;
        var rules = new MuNormalConfiguration { UseStatCurve = true, DuelTable = table };
        feature.Configuration = rules;

        var rows = new List<string>();
        foreach (var (resets, level) in verify ? Between : Anchors)
        {
            var progress = (resets * 400) + level;
            var fighters = new Fighter[Names.Length];
            for (var family = 0; family < Names.Length; family++)
            {
                fighters[family] = await CreateAsync(configuration, gameContext, accounts, family, resets, level);
            }

            var sides = new Side[Names.Length, Names.Length];
            for (var a = 0; a < Names.Length; a++)
            {
                for (var d = 0; d < Names.Length; d++)
                {
                    sides[a, d] = await SampleAsync(configuration, fighters, a, d, progress);
                }
            }

            if (verify)
            {
                Report(sides, resets, level);
            }
            else
            {
                rows.Add(Calibrate(sides, progress, resets, level));
            }

            foreach (var fighter in fighters)
            {
                await fighter.Bot.DisposeAsync();
            }
        }

        if (!verify)
        {
            await File.WriteAllTextAsync("duel_table.txt", string.Join(';', rows));
            Console.WriteLine("tabla escrita en duel_table.txt");
        }
    }

    private static async Task<Fighter> CreateAsync(GameConfiguration configuration, GameContext gameContext, IReadOnlyCollection<Account> accounts, int family, int resets, int level)
    {
        var owner = accounts
            .SelectMany(a => a.Characters.Select(c => (a.LoginName, Character: c)))
            .Where(x => x.Character.CharacterClass!.Number / 4 == family)
            .OrderByDescending(x => x.LoginName == "test400")
            .ThenBy(x => x.LoginName, StringComparer.Ordinal)
            .First();
        var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(0) };
        if (!await bot.InitializeAsync(owner.LoginName, owner.Character.Name))
        {
            throw new InvalidOperationException("no parte " + Names[family]);
        }

        foreach (var item in bot.Inventory!.Items.ToList())
        {
            await bot.Inventory.RemoveItemAsync(item);
        }

        var progress = (resets * 400) + level;
        var characterClass = bot.SelectedCharacter!.CharacterClass!;
        bot.Attributes![Stats.Level] = level;
        bot.Attributes[Stats.Resets] = resets;
        SetStats(bot, characterClass, family, progress);
        await EquipAsync(configuration, bot, characterClass, family, progress);

        if (progress >= 150)
        {
            foreach (var number in Buffs[family])
            {
                await bot.ApplyMagicEffectAsync(bot, new SkillEntry { Skill = configuration.Skills.First(s => s.Number == number), Level = 0 });
            }
        }

        bot.Attributes[Stats.CurrentHealth] = bot.Attributes[Stats.MaximumHealth];
        var tier = progress <= 150 ? 0 : progress <= 300 ? 1 : 2;
        var skill = EnergyMg && family == 3 ? Skills[0][tier] : Skills[family][tier];
        return new Fighter(bot, new SkillEntry { Skill = configuration.Skills.First(s => s.Number == skill), Level = 0 });
    }

    internal static void SetStats(OfflinePlayer bot, CharacterClass characterClass, int family, int progress)
    {
        var all = new[] { Stats.BaseStrength, Stats.BaseAgility, Stats.BaseVitality, Stats.BaseEnergy, Stats.BaseLeadership }
            .Where(stat => characterClass.StatAttributes.Any(s => s.Attribute == stat))
            .ToList();
        var shares = (EnergyMg && family == 3 ? 0 : family) switch
        {
            0 => new[] { (Stats.BaseEnergy, 0.4), (Stats.BaseAgility, 0.3), (Stats.BaseVitality, 0.3) },
            1 => new[] { (Stats.BaseStrength, 0.4), (Stats.BaseEnergy, 0.3), (Stats.BaseVitality, 0.3) },
            2 => new[] { (Stats.BaseAgility, 0.4), (Stats.BaseStrength, 0.3), (Stats.BaseVitality, 0.3) },
            4 => new[] { (Stats.BaseStrength, 0.4), (Stats.BaseLeadership, 0.3), (Stats.BaseVitality, 0.3) },
            5 => new[] { (Stats.BaseEnergy, 0.4), (Stats.BaseAgility, 0.3), (Stats.BaseVitality, 0.3) },
            _ => new[] { (Stats.BaseStrength, 0.4), (Stats.BaseAgility, 0.3), (Stats.BaseVitality, 0.3) },
        };

        var values = all.ToDictionary(stat => stat, stat => (double)characterClass.StatAttributes.First(s => s.Attribute == stat).BaseValue);
        var total = (double)bot.Attributes![Stats.PointsPerLevelUp] * progress;
        var left = total;
        foreach (var (stat, share) in shares)
        {
            var add = Math.Min(total * share, 65500 - values[stat]);
            values[stat] += add;
            left -= add;
        }

        // Lo que no cabe (tope 65.500) va a los otros stats.
        foreach (var stat in all)
        {
            var add = Math.Max(0, Math.Min(left, 65500 - values[stat]));
            values[stat] += add;
            left -= add;
        }

        foreach (var (stat, value) in values)
        {
            bot.Attributes[stat] = (float)value;
        }
    }

    internal static async Task EquipAsync(GameConfiguration configuration, OfflinePlayer bot, CharacterClass characterClass, int family, int progress)
    {
        // El equipo de un jugador gratis segun mu_sim (tools/mu_sim/equipo.py, aprobado el 25/12/2026); progreso =
        // resets x 400 + nivel. El tope es el nivel de caida: 15 kit, 48 tienda, 126, 132 y 140 (Dragon Knight y similares).
        var (dropLevel, itemLevel, wingTier, excellent) = progress switch
        {
            <= 150 => (15, 0, 0, 0),
            <= 250 => (48, 1, 0, 0),
            <= 1600 => (48, 2, 0, 0),
            <= 2400 => (126, 1, 0, 1),
            <= 3600 => (132, 1, 0, 1),
            <= 7600 => (132, 2, 0, 2),
            < 28000 => (132, 3, 0, 3),
            _ => (140, 4, 2, 4),
        };

        // EQUIPO15=1: el mejor caso del nivel full, todo en +15.
        if (progress >= 28000 && Environment.GetEnvironmentVariable("EQUIPO15") == "1")
        {
            (itemLevel, excellent) = (15, 5);
        }

        ItemDefinition? Best(int group, Func<ItemDefinition, bool>? filter = null)
        {
            var candidates = configuration.Items
                .Where(d => d.Group == group && d.QualifiedCharacters.Contains(characterClass) && (filter is null || filter(d)))
                .OrderBy(d => d.DropLevel)
                .ThenBy(d => d.Number)
                .ToList();
            return candidates.LastOrDefault(d => d.DropLevel <= dropLevel) ?? candidates.FirstOrDefault();
        }

        async Task WearAsync(ItemDefinition? definition, byte slot, int levelOfItem, int? excellentNumber = null)
        {
            if (definition is null)
            {
                return;
            }

            var item = bot.PersistenceContext.CreateNew<Item>();
            item.Definition = definition;
            item.Durability = 255;
            item.Level = (byte)Math.Min(levelOfItem, definition.MaximumItemLevel);
            if (excellentNumber is { } number)
            {
                var options = definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions)
                    .Where(o => o.OptionType == ItemOptionTypes.Excellent).OrderBy(o => o.Number).ToList();
                if (options.Count > 0)
                {
                    var link = bot.PersistenceContext.CreateNew<ItemOptionLink>();
                    link.ItemOption = options[number % options.Count];
                    item.ItemOptions.Add(link);
                }
            }

            if (!await bot.Inventory!.AddItemAsync(slot, item))
            {
                throw new InvalidOperationException($"no entra {definition.Name} en {slot}");
            }
        }

        for (var group = 7; group <= 11; group++)
        {
            // Cada pieza excelente lleva una opcion distinta.
            await WearAsync(Best(group), (byte)(group - 5), itemLevel, group - 7 < excellent ? group - 7 : null);
        }

        var weapon = family switch
        {
            0 or 5 => Best(5),
            2 => Best(4, d => d.Number is not (7 or 15)),
            4 => Best(2),
            3 when EnergyMg => Best(5),
            _ => Best(0),
        };
        await WearAsync(weapon, family == 2 ? InventoryConstants.RightHandSlot : InventoryConstants.LeftHandSlot, itemLevel);

        if (wingTier > 0)
        {
            var (group, number) = Wings[family][wingTier - 1];
            await WearAsync(configuration.Items.FirstOrDefault(d => d.Group == group && d.Number == number), InventoryConstants.WingsSlot, itemLevel);
        }

        ItemDefinition Pet(int number) => configuration.Items.First(d => d.Group == 13 && d.Number == number);

        // Mascotas: todas a la vez. Diablillo y Angel los vende el NPC; el DL monta su caballo y los lleva en la mochila.
        if (family == Dl)
        {
            await WearAsync(Pet(4), InventoryConstants.PetSlot, 15);
            await WearAsync(Pet(5), InventoryConstants.RightHandSlot, 15);
        }
        else if (!NoPets)
        {
            await WearAsync(Pet(1), InventoryConstants.PetSlot, 0);
        }

        if (!NoPets)
        {
            byte slot = InventoryConstants.EquippableSlotsCount;
            foreach (var number in family == Dl ? new[] { 0, 1 } : new[] { 0 })
            {
                await WearAsync(Pet(number), slot++, 0);
            }
        }
    }

    private static async Task<Side> SampleAsync(GameConfiguration configuration, Fighter[] fighters, int a, int d, int progress)
    {
        var attacker = fighters[a];
        var defender = fighters[d];

        // La Summoner maldice al rival: pega menos y recibe mas.
        var cursed = new List<OfflinePlayer>();
        if (!NoCurses && progress >= 150 && (a == Sum || d == Sum))
        {
            var other = a == Sum ? defender.Bot : attacker.Bot;
            foreach (var curse in new[] { 221, 222 })
            {
                await other.ApplyMagicEffectAsync(fighters[Sum].Bot, new SkillEntry { Skill = configuration.Skills.First(s => s.Number == curse), Level = 0 });
            }

            cursed.Add(other);
        }

        void Refill() => defender.Bot.Attributes![Stats.CurrentMana] = defender.Bot.Attributes[Stats.MaximumMana];

        var hitsPerCast = Math.Max(1, (int)attacker.Skill.Skill!.NumberOfHitsPerAttack);
        var comboBonus = a == Dk && progress >= 300 ? ComboBonus : 1;
        var casts = new double[Samples];
        for (var i = 0; i < Samples; i++)
        {
            for (var h = 0; h < hitsPerCast; h++)
            {
                Refill();
                var hit = await attacker.Bot.CalculateDamageAsync(defender.Bot, attacker.Skill, false);
                casts[i] += (hit.HealthDamage + hit.ShieldDamage) * comboBonus;
            }
        }

        double[] ravenHits = [];
        var ravenDelay = 1.0;
        if (a == Dl)
        {
            var raven = new AttackerSurrogate(attacker.Bot, new RavenAttributeSystem(attacker.Bot));
            ravenDelay = Math.Max(100, 1500 - (raven.Attributes[Stats.AttackSpeed] * 10)) / 1000.0;
            ravenHits = new double[Samples];
            for (var i = 0; i < Samples; i++)
            {
                Refill();
                var hit = await raven.CalculateDamageAsync(defender.Bot, null, false);
                ravenHits[i] = hit.HealthDamage + hit.ShieldDamage;
            }
        }

        var life = (double)defender.Bot.Attributes![Stats.MaximumHealth] + defender.Bot.Attributes[Stats.MaximumShield];
        var start = !NoCurses && a == Sum && progress >= 150 ? CurseCastSeconds : 0;

        foreach (var bot in cursed)
        {
            foreach (var number in new[] { MuNormalBuffs.WeaknessSummoner, MuNormalBuffs.Weakness, MuNormalBuffs.Innovation })
            {
                if (bot.MagicEffectList.ActiveEffects.TryGetValue(number, out var effect))
                {
                    await effect.DisposeAsync();
                }
            }
        }

        return new Side(casts, ravenHits, ravenDelay, life, start);
    }

    private static string Calibrate(Side[,] sides, int progress, int resets, int level)
    {
        var count = Names.Length;
        var factors = new double[count, count];
        for (var a = 0; a < count; a++)
        {
            for (var d = 0; d < count; d++)
            {
                var side = sides[a, d];
                var perSecond = (side.Casts.Average() * HitsPerSecond) + (side.Raven.Length > 0 ? side.Raven.Average() / side.RavenDelay : 0);
                factors[a, d] = side.DefenderLife * (1 + (PotionShare * TargetSeconds)) / (perSecond * (TargetSeconds - side.Start));
            }
        }

        // La varianza y las pociones no son exactas: se afina cada cruce con duelos simulados.
        for (var round = 0; round < 12; round++)
        {
            for (var a = 0; a < count; a++)
            {
                for (var d = a + 1; d < count; d++)
                {
                    var (wins, seconds) = Fight(sides[a, d], factors[a, d], sides[d, a], factors[d, a]);
                    var correction = (wins - 0.5) * 0.06;
                    var length = Math.Pow(seconds / TargetSeconds, 0.3);
                    factors[a, d] *= (1 - correction) * length;
                    factors[d, a] *= (1 + correction) * length;
                }
            }
        }

        var geometric = Math.Exp(factors.Cast<double>().Average(Math.Log));
        var pairs = new List<string>();
        for (var a = 0; a < count; a++)
        {
            for (var d = 0; d < count; d++)
            {
                pairs.Add((factors[a, d] / geometric).ToString("0.###"));
            }
        }

        Console.WriteLine($"{resets} resets nivel {level}: largo {geometric:0.###}; cruces de {pairs.Select(double.Parse).Min():0.##} a {pairs.Select(double.Parse).Max():0.##}");
        return $"{progress}:{geometric:0.####}:{string.Join(',', pairs)}";
    }

    private static void Report(Side[,] sides, int resets, int level)
    {
        var results = new List<(int A, int D, double Wins, double Seconds)>();
        for (var a = 0; a < Names.Length; a++)
        {
            for (var d = a + 1; d < Names.Length; d++)
            {
                var (wins, seconds) = Fight(sides[a, d], 1, sides[d, a], 1);
                results.Add((a, d, wins, seconds));
            }
        }

        var perClass = Names.Select((name, i) => $"{name} {100 * results.Where(r => r.A == i || r.D == i).Average(r => r.A == i ? r.Wins : 1 - r.Wins):0}");
        var outside = results.Where(r => r.Wins is < 0.4 or > 0.6).Select(r => $"{Names[r.A]}-{Names[r.D]} {100 * r.Wins:0}");
        var ordered = results.Select(r => r.Seconds).Order().ToList();
        Console.WriteLine($"{resets} resets nivel {level}: duelo {ordered[0]:0}-{ordered[^1]:0} s (medio {ordered[ordered.Count / 2]:0}); victorias por clase %: {string.Join(' ', perClass)}; cruces fuera de 40-60: {string.Join(", ", outside)}");
    }

    // Gana a: parte de los duelos; y los segundos medios.
    private static (double Wins, double Seconds) Fight(Side a, double factorA, Side b, double factorB)
    {
        var random = new Random(1234);
        var wins = 0.0;
        var total = 0.0;
        for (var i = 0; i < Duels; i++)
        {
            var lifeA = b.DefenderLife; // la vida de a es la del defensor cuando b ataca
            var lifeB = a.DefenderLife;
            var maximumA = lifeA;
            var maximumB = lifeB;
            var nextA = a.Start + (random.NextDouble() / HitsPerSecond);
            var nextB = b.Start + (random.NextDouble() / HitsPerSecond);
            var ravenA = a.Raven.Length > 0 ? random.NextDouble() * a.RavenDelay : double.MaxValue;
            var ravenB = b.Raven.Length > 0 ? random.NextDouble() * b.RavenDelay : double.MaxValue;
            var potion = 1.0;
            var time = 0.0;
            while (lifeA > 0 && lifeB > 0 && time < 300)
            {
                time = Math.Min(Math.Min(Math.Min(nextA, nextB), Math.Min(ravenA, ravenB)), potion);
                if (time == potion)
                {
                    lifeA = Math.Min(maximumA, lifeA + (maximumA * PotionShare));
                    lifeB = Math.Min(maximumB, lifeB + (maximumB * PotionShare));
                    potion += 1;
                }
                else if (time == nextA)
                {
                    lifeB -= a.Casts[random.Next(a.Casts.Length)] * factorA;
                    nextA += 1 / HitsPerSecond;
                }
                else if (time == nextB)
                {
                    lifeA -= b.Casts[random.Next(b.Casts.Length)] * factorB;
                    nextB += 1 / HitsPerSecond;
                }
                else if (time == ravenA)
                {
                    lifeB -= a.Raven[random.Next(a.Raven.Length)] * factorA;
                    ravenA += a.RavenDelay;
                }
                else
                {
                    lifeA -= b.Raven[random.Next(b.Raven.Length)] * factorB;
                    ravenB += b.RavenDelay;
                }
            }

            wins += lifeB <= 0 ? 1 : lifeA <= 0 ? 0 : 0.5;
            total += time;
        }

        return (wins / Duels, total / Duels);
    }

    private sealed record Fighter(OfflinePlayer Bot, SkillEntry Skill);

    private sealed record Side(double[] Casts, double[] Raven, double RavenDelay, double DefenderLife, double Start);
}
