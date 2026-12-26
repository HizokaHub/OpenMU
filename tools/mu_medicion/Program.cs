// Medidor del MU normal. Un proceso = un escenario; los datos se crean en memoria (como "-demo").
// Uso: mu_medicion zona <clase> <skill> <cantidad> <segundos_por_muerte> <segundos_de_medicion> [grupo]
//      clase: Dk | Dw | Elf | Dl | Mg   skill: numero (0 = golpe basico)   grupo: 1 (solo) o 5
//      mu_medicion combate   (formulas nuevas: segundos por monstruo y para morir, por clase y avance)
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuHelper;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization;
using MUnique.OpenMU.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// "vivo" tiene sus propios argumentos.
string[] positional = args.ElementAtOrDefault(0)?.StartsWith("vivo", StringComparison.Ordinal) == true || args.ElementAtOrDefault(0) is "caza" or "equipos" ? [] : args;
var clase = positional.ElementAtOrDefault(1) ?? "Dk";
var skillNumber = int.Parse(positional.ElementAtOrDefault(2) ?? "41");
var count = int.Parse(positional.ElementAtOrDefault(3) ?? "8");
var killSeconds = double.Parse(positional.ElementAtOrDefault(4) ?? "3", CultureInfo.InvariantCulture);
var measureSeconds = int.Parse(positional.ElementAtOrDefault(5) ?? "60");
var groupSize = int.Parse(positional.ElementAtOrDefault(6) ?? "1");

// Zonas aprobadas de Aida (mu-normal-zonas-altas.md): 4 = (226,59) de 12, 2 = (180,18) de 8, 5 = (169,127) de 5.
var (x, y) = count switch { >= 12 => ((byte)226, (byte)59), >= 8 => ((byte)180, (byte)18), _ => ((byte)169, (byte)127) };
const short MapNumber = 33; // Aida

var loggerFactory = NullLoggerFactory.Instance;
var provider = new InMemoryPersistenceContextProvider();
var services = new ServiceContainer();
services.AddService(typeof(ILoggerFactory), loggerFactory);
services.AddService(typeof(IPersistenceContextProvider), provider);
var referenceHandler = new ByDataSourceReferenceHandler(new GameConfigurationDataSource(NullLogger<GameConfigurationDataSource>.Instance, provider));
_ = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization.Id;
var initPlugins = new PlugInManager(null, loggerFactory, services, referenceHandler);
initPlugins.DiscoverAndRegisterPlugInsOf<IDataInitializationPlugIn>();
var initialization = initPlugins.GetStrategy<IDataInitializationPlugIn>("season6") ?? throw new InvalidOperationException("sin datos season6");
await initialization.CreateInitialDataAsync(1, true);

using var context = provider.CreateNewContext();
var configuration = (await context.GetAsync<GameConfiguration>()).First();

var plugInManager = new PlugInManager(null, loggerFactory, services, referenceHandler);
plugInManager.DiscoverAndRegisterPlugIns();
var realInitializer = new MapInitializer(configuration, NullLogger<MapInitializer>.Instance, NullDropGenerator.Instance, null);
var initializer = new EmptyMapInitializer(realInitializer);
var gameContext = new GameContext(configuration, provider, initializer, loggerFactory, plugInManager, NullDropGenerator.Instance, new ConfigurationChangeMediator());
realInitializer.PlugInManager = gameContext.PlugInManager;
realInitializer.PathFinderPool = gameContext.PathFinderPool;

if (args.ElementAtOrDefault(0) == "combate")
{
    await Combat.MeasureAsync(configuration, gameContext, realInitializer);
    return 0;
}

if (args.ElementAtOrDefault(0) == "buffs")
{
    await Buffs.MeasureAsync(configuration, gameContext, realInitializer, (await context.GetAsync<Account>()).ToList());
    return 0;
}

if (args.ElementAtOrDefault(0) is "calibrar" or "verificar")
{
    await Calibration.RunAsync(configuration, gameContext, (await context.GetAsync<Account>()).ToList(), args[0] == "verificar");
    return 0;
}

if (args.ElementAtOrDefault(0) is "vivo" or "vivo-ajustar" or "vivo-afinar" or "vivo-ajustar-equipo" or "vivo-ajustar-clase" or "equipos" or "caza")
{
    // Con los datos que el servidor del MU normal tiene aplicados.
    foreach (var update in new MUnique.OpenMU.Persistence.Initialization.Updates.UpdatePlugInBase[]
    {
        new MUnique.OpenMU.Persistence.Initialization.Updates.MuNormalRulesUpdatePlugIn(),
        new MUnique.OpenMU.Persistence.Initialization.Updates.MuNormalPotionsUpdatePlugIn(),
        new MUnique.OpenMU.Persistence.Initialization.Updates.MuNormalShopsUpdatePlugIn(),
        new MUnique.OpenMU.Persistence.Initialization.Updates.MuNormalSocialUpdatePlugIn(),
    })
    {
        await update.ApplyUpdateAsync(context, configuration);
    }

    if (args[0] == "caza")
    {
        var at = Array.IndexOf(args, "--segundos");
        var many = Array.IndexOf(args, "--a-la-vez");
        await Caza.RunAsync(configuration, gameContext, realInitializer, at >= 0 ? int.Parse(args[at + 1]) : 45, many >= 0 ? int.Parse(args[many + 1]) : 200, Array.IndexOf(args, "--monstruos") is var per and >= 0 ? int.Parse(args[per + 1]) : 8, args.Contains("--fuertes"), Array.IndexOf(args, "--dano") is var dmg and >= 0 ? float.Parse(args[dmg + 1]) : null);
        return 0;
    }

    if (args[0] == "equipos")
    {
        var places = args.Skip(2).Where(p => p.Contains(':')).Select(p => p.Split(':')).Select(p => (int.Parse(p[0]), int.Parse(p[1]))).ToList();
        var sizes = Array.IndexOf(args, "--tamanos") is var s and >= 0 ? args[s + 1].Split(',').Select(int.Parse).ToList() : [2, 3, 4, 5];
        var many = Array.IndexOf(args, "--a-la-vez") is var m and >= 0 ? int.Parse(args[m + 1]) : 300;
        await Equipos.RunAsync(configuration, gameContext, int.Parse(args[1]), places.Count == 0 ? [(132, 400)] : places, sizes, !args.Contains("--sin-compartir"), many);
        return 0;
    }

    // vivo <duelos por cruce> [resets:nivel ...] [--a-la-vez N]
    // vivo-ajustar <duelos por cruce> <vueltas> [--a-la-vez N]: ajusta la tabla en duel_table_vivo.txt
    // vivo-afinar <duelos por cruce> <vueltas> resets:nivel ...: corrige por victorias solo esos puntos de la tabla.
    var points = args.Skip(2).Where(p => p.Contains(':')).Select(p => p.Split(':')).Select(p => (int.Parse(p[0]), int.Parse(p[1]))).ToList();
    if (points.Count == 0)
    {
        points = [(0, 50), (0, 150), (0, 200), (0, 300), (0, 400), (2, 400), (10, 400), (50, 400), (132, 400)];
    }

    var option = Array.IndexOf(args, "--a-la-vez");
    var atOnce = option >= 0 ? int.Parse(args[option + 1]) : 4000;
    if (args[0] == "vivo-ajustar-clase")
    {
        // vivo-ajustar-clase <clase> <duelos> <vueltas> resets:nivel ...
        await LiveDuels.CalibrateClassAsync(configuration, gameContext, Array.IndexOf(Calibration.Names, args[1]), int.Parse(args[2]), int.Parse(args[3]), points, atOnce, "duel_class_vivo.txt");
        return 0;
    }

    if (args[0] == "vivo-ajustar-equipo")
    {
        await LiveDuels.CalibrateGearAsync(configuration, gameContext, int.Parse(args[1]), int.Parse(args[2]), points, atOnce, "duel_gear_vivo.txt");
        return 0;
    }

    if (args[0] is "vivo-ajustar" or "vivo-afinar")
    {
        var fine = args[0] == "vivo-afinar";
        await LiveDuels.CalibrateAsync(configuration, gameContext, int.Parse(args[1]), int.Parse(args[2]), fine ? points : Calibration.Anchors, atOnce, "duel_table_vivo.txt", fine);
        return 0;
    }

    await LiveDuels.RunAsync(configuration, gameContext, int.Parse(args[1]), points, atOnce, "duelos_vivo.csv");
    return 0;
}

if (args.ElementAtOrDefault(0) == "tiendas")
{
    // Lista lo que vende cada comerciante: numero del NPC, nombre, objeto, nivel, suerte, opcion y precio de compra.
    var calculator = new ItemPriceCalculator();
    var lines = new List<string>();
    foreach (var npc in configuration.Monsters.Where(m => m.MerchantStore is { Items.Count: > 0 }).OrderBy(m => m.Number))
    {
        foreach (var item in npc.MerchantStore!.Items.OrderBy(i => i.ItemSlot))
        {
            var luck = item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck) ? 1 : 0;
            var option = item.ItemOptions.Where(o => o.ItemOption?.OptionType == ItemOptionTypes.Option).Sum(o => o.Level);
            lines.Add(string.Join(';', npc.Number, npc.Designation, item.ItemSlot, item.Definition?.Group, item.Definition?.Number, item.Definition?.Name, item.Level, luck, option, item.Durability, calculator.CalculateFinalBuyingPrice(item), item.Definition?.DropLevel));
        }
    }

    File.WriteAllLines("tiendas.csv", lines.Prepend("npc;nombre;casilla;grupo;numero;objeto;nivel;suerte;opcion;durabilidad;precio;nivel_de_caida"));
    var skillLines = new List<string>();
    foreach (var def in configuration.Items.Where(i => i.Skill != null).OrderBy(i => i.Group).ThenBy(i => i.Number))
    {
        var probe = context.CreateNew<Item>();
        probe.Definition = def;
        probe.Durability = 1;
        skillLines.Add(string.Join(';', def.Group, def.Number, def.Name, def.Skill!.Number, def.Skill.Name, def.Width, def.Height, string.Join(',', def.QualifiedCharacters.Select(c => c.Name)), def.Requirements.FirstOrDefault(r => r.Attribute == Stats.Level)?.MinimumValue, calculator.CalculateFinalBuyingPrice(probe), def.DropsFromMonsters));
    }

    File.WriteAllLines("habilidades.csv", skillLines.Prepend("grupo;numero;objeto;habilidad;nombre_habilidad;ancho;alto;clases;nivel;precio;cae"));
    var kitLines = new List<string>();
    foreach (var def in configuration.Items.Where(i => i.Group <= 11 && i.DropLevel <= 60).OrderBy(i => i.Group).ThenBy(i => i.Number))
    {
        kitLines.Add(string.Join(';', def.Group, def.Number, def.Name, def.DropLevel, def.Width, def.Height, string.Join(',', def.QualifiedCharacters.Select(c => c.Number)), string.Join(',', def.Requirements.Select(r => r.Attribute?.Designation + "=" + r.MinimumValue))));
    }

    File.WriteAllLines("kit.csv", kitLines.Prepend("grupo;numero;objeto;nivel_de_caida;ancho;alto;clases;requisitos"));
    Console.WriteLine(lines.Count + " objetos en " + configuration.Monsters.Count(m => m.MerchantStore is { Items.Count: > 0 }) + " tiendas -> tiendas.csv");
    return 0;
}

if (args.ElementAtOrDefault(0) == "duelos")
{
    await Duels.MeasureAsync(configuration, gameContext, (await context.GetAsync<Account>()).ToList());
    return 0;
}

var map = await gameContext.GetMapAsync((ushort)MapNumber) ?? throw new InvalidOperationException("sin mapa");

// Personajes de la cuenta de prueba nivel 400 (equipados), puestos en el centro de la zona.
var names = groupSize > 1 ? new[] { "test400Dk", "test400Dw", "test400Elf", "test400Dl", "test400Mg" } : new[] { "test400" + clase };
var account = (await context.GetAsync<Account>()).First(a => a.LoginName == "test400");
var bots = new List<OfflinePlayer>();
foreach (var name in names)
{
    var character = account.Characters.First(c => c.Name == name);
    character.CurrentMap = map.Definition;
    character.PositionX = x;
    character.PositionY = y;
    var cls = name["test400".Length..];
    var skill = groupSize > 1 ? cls switch { "Dk" => 41, "Dw" => 9, "Elf" => 24, "Dl" => 61, _ => 56 } : skillNumber;
    if (skill > 0 && character.LearnedSkills.All(s => s.Skill?.Number != skill))
    {
        var entry = context.CreateNew<SkillEntry>();
        entry.Skill = configuration.Skills.First(s => s.Number == skill);
        entry.Level = 0;
        character.LearnedSkills.Add(entry);
    }

    var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(skill) };
    if (!await bot.InitializeAsync("test400", name))
    {
        throw new InvalidOperationException("no parte " + name);
    }

    bots.Add(bot);
}

if (bots.Count > 1)
{
    var party = gameContext.PartyManager.CreateParty();
    foreach (var bot in bots)
    {
        if (!await party.AddAsync(bot))
        {
            throw new InvalidOperationException("no entra al grupo " + bot.Name);
        }
    }
}

// Los monstruos casi no hacen dano: se mide el ritmo de matar, no el peligro.
var template = configuration.Monsters.First(m => m.Number == 549 || m.Designation.ToString()!.Contains("Death Tree"));
var damageSum = 0L;
var damageHits = 0;
var kills = 0;
var spawnIndex = 0;

async Task<List<Monster>> SpawnAsync(int amount, float health, int spread)
{
    var definition = MonsterFactory.Create(template, health);
    var list = new List<Monster>();
    for (var i = 0; i < amount; i++)
    {
        var area = new BasicModel.MonsterSpawnArea
        {
            MonsterDefinition = definition,
            GameMap = map.Definition,
            X1 = (byte)Math.Clamp(x - spread, 0, 255),
            X2 = (byte)Math.Clamp(x + spread, 0, 255),
            Y1 = (byte)Math.Clamp(y - spread, 0, 255),
            Y2 = (byte)Math.Clamp(y + spread, 0, 255),
            Quantity = 1,
            SpawnTrigger = SpawnTrigger.Automatic,
        };
        if (await realInitializer.InitializeSpawnAsync(spawnIndex++, map, area) is Monster monster)
        {
            list.Add(monster);
        }
    }

    return list;
}

// Sin recargas: mana, AG y vida al maximo todo el tiempo.
using var refill = new Timer(_ =>
{
    foreach (var bot in bots)
    {
        if (bot.Attributes is { } a)
        {
            a[Stats.CurrentMana] = a[Stats.MaximumMana];
            a[Stats.CurrentAbility] = a[Stats.MaximumAbility];
            a[Stats.CurrentHealth] = a[Stats.MaximumHealth];
            a[Stats.CurrentShield] = a[Stats.MaximumShield];
        }
    }
}, null, 100, 200);

// 1) Calibracion: un muneco con vida enorme para saber el dano por golpe y los golpes por segundo.
var dummy = (await SpawnAsync(1, 2_000_000_000f, 1)).Single();
dummy.DamageReceived += (_, damage) => { Interlocked.Add(ref damageSum, damage); Interlocked.Increment(ref damageHits); };
await Task.Delay(TimeSpan.FromSeconds(3));
damageSum = 0;
damageHits = 0;
var clock = Stopwatch.StartNew();
await Task.Delay(TimeSpan.FromSeconds(12));
var totalDamage = Interlocked.Read(ref damageSum);
var totalHits = damageHits;
var calibration = clock.Elapsed.TotalSeconds;
await map.RemoveAsync(dummy);
dummy.Dispose();
if (totalHits == 0)
{
    Console.WriteLine($"ERROR sin golpes clase={clase} skill={skillNumber}");
    return 1;
}

// En grupo, la vida se fija segun el primer personaje (lo que aguantaria contra uno solo).
var dps = totalDamage / calibration / bots.Count;
var health = (float)(dps * killSeconds);

// 2) Medicion.
var monsters = await SpawnAsync(count, health, 3);
foreach (var monster in monsters)
{
    monster.Died += (_, _) => Interlocked.Increment(ref kills);
}

await Task.Delay(TimeSpan.FromSeconds(10));
kills = 0;
clock.Restart();
await Task.Delay(TimeSpan.FromSeconds(measureSeconds));
var measured = kills;

var elapsed = clock.Elapsed.TotalSeconds;
var perHour = measured * 3600.0 / elapsed;

Console.WriteLine(string.Join(';', "RESULTADO", clase, skillNumber, count, killSeconds, groupSize, (int)perHour, measured, (int)elapsed, (totalHits / calibration / bots.Count).ToString("0.00"), (long)dps, (long)health));
return 0;

/// <summary>Mapa sin los monstruos normales: solo los que pone el medidor.</summary>
internal sealed class EmptyMapInitializer(MapInitializer inner) : IMapInitializer
{
    public Func<MonsterDefinition, bool>? SpawnFilter { get => inner.SpawnFilter; set => inner.SpawnFilter = value; }

    public GameMap? CreateGameMap(ushort mapNumber) => inner.CreateGameMap(mapNumber);

    public GameMap CreateGameMap(GameMapDefinition mapDefinition) => inner.CreateGameMap(mapDefinition);

    public ValueTask InitializeStateAsync(GameMap createdMap) => ValueTask.CompletedTask;

    public ValueTask<NonPlayerCharacter?> InitializeSpawnAsync(int spawnIndex, GameMap gameMap, MonsterSpawnArea spawnArea, IEventStateProvider? eventStateProvider = null, IDropGenerator? dropGenerator = null)
        => inner.InitializeSpawnAsync(spawnIndex, gameMap, spawnArea, eventStateProvider, dropGenerator);

    public ValueTask InitializeNpcsOnEventStartAsync(GameMap createdMap, IEventStateProvider eventStateProvider) => ValueTask.CompletedTask;

    public ValueTask InitializeNpcsOnWaveStartAsync(GameMap createdMap, IEventStateProvider eventStateProvider, byte waveNumber) => ValueTask.CompletedTask;
}

internal static class MonsterFactory
{
    public static MonsterDefinition Create(MonsterDefinition source, float health)
    {
        var copy = new BasicModel.MonsterDefinition
        {
            Id = Guid.NewGuid(),
            Number = source.Number,
            Designation = source.Designation,
            ObjectKind = source.ObjectKind,
            MoveRange = source.MoveRange,
            AttackRange = source.AttackRange,
            ViewRange = source.ViewRange,
            MoveDelay = source.MoveDelay,
            AttackDelay = source.AttackDelay,
            RespawnDelay = TimeSpan.FromSeconds(3),
            Attribute = source.Attribute,
            NumberOfMaximumItemDrops = 0,
        };
        foreach (var attribute in source.Attributes)
        {
            var value = attribute.AttributeDefinition == Stats.MaximumHealth ? health : attribute.Value;
            if (attribute.AttributeDefinition == Stats.MinimumPhysBaseDmg || attribute.AttributeDefinition == Stats.MaximumPhysBaseDmg)
            {
                value = 1;
            }

            if (attribute.AttributeDefinition == Stats.DefenseBase || attribute.AttributeDefinition == Stats.DefenseRatePvm)
            {
                value = 0;
            }

            copy.Attributes.Add(new BasicModel.MonsterAttribute { AttributeDefinition = attribute.AttributeDefinition, Value = value });
        }

        return copy;
    }
}

internal sealed class Settings(int skill) : IMuHelperSettings
{
    public int BasicSkillId => skill;
    public int ActivationSkill1Id => 0;
    public int ActivationSkill2Id => 0;
    public int DelayMinSkill1 => 0;
    public int DelayMinSkill2 => 0;
    public bool Skill1UseTimer => false;
    public bool Skill1UseCondition => false;
    public bool Skill1ConditionAttacking => false;
    public int Skill1SubCondition => 0;
    public bool Skill2UseTimer => false;
    public bool Skill2UseCondition => false;
    public bool Skill2ConditionAttacking => false;
    public int Skill2SubCondition => 0;
    public bool UseCombo => false;
    public int HuntingRange => 8;
    public int MaxSecondsAway => 5;
    public bool LongRangeCounterAttack => false;
    public bool ReturnToOriginalPosition => true;
    public int BuffSkill0Id => 0;
    public int BuffSkill1Id => 0;
    public int BuffSkill2Id => 0;
    public bool BuffOnDuration => false;
    public bool BuffDurationForParty => false;
    public int BuffCastIntervalSeconds => 0;
    public bool AutoHeal => false;
    public int HealThresholdPercent => 0;
    public bool UseDrainLife => false;
    public bool UseHealPotion => false;
    public int PotionThresholdPercent => 0;
    public bool SupportParty => false;
    public bool AutoHealParty => false;
    public int HealPartyThresholdPercent => 0;
    public bool UseSelfDefense => false;
    public bool AutoAcceptFriend => false;
    public bool AutoAcceptGuild => false;
    public bool PickAllItems => false;
    public bool PickSelectItems => false;
    public bool PickJewel => false;
    public bool PickAncient => false;
    public bool PickZen => false;
    public bool PickExcellent => false;
    public bool PickExtraItems => false;
    public bool PickUpgradeItems => false;
    public IReadOnlyList<string> ExtraItemNames => [];
    public int ObtainRange => 0;
    public bool RepairItem => false;
    public bool FallbackBasicAttack => true;
    public bool AutoSelectBestSkill => false;
    public bool AutoSelectBuffs => false;
    public bool UseManaPotion => false;
    public bool OnlyHuntSafeMonsters => false;
    public bool UseDarkRaven => false;
    public int DarkRavenMode => 0;
}

/// <summary>Mide las formulas nuevas con el calculo de dano real del juego.</summary>
internal static class Combat
{
    public static async Task MeasureAsync(GameConfiguration configuration, GameContext gameContext, MapInitializer initializer)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        feature.Configuration = new MuNormalConfiguration { UseStatCurve = true };

        // Avance: puntos repartidos 40 % al stat principal, 30 % al segundo y 30 % a vitalidad.
        var stages = new (string Name, short Map, int Points)[]
        {
            ("Lorencia nv 10", 0, 50), ("Lost Tower nv 100", 4, 500), ("Aida nv 300", 33, 1500), ("Aida nv 400", 33, 2000),
            ("Aida 1 reset", 33, 4000), ("Aida 10 resets", 33, 22000), ("Aida 132 resets", 33, 262000),
            ("Raklion 132 resets", 57, 262000), ("Vulcanus 132 resets", 63, 262000), ("Karutan 132 resets", 80, 262000), ("Swamp 132 resets", 56, 262000),
        };

        Console.WriteLine("equipo;clase;etapa;golpe;vida del personaje;vida del monstruo;golpe del monstruo;segundos por monstruo;segundos para morir contra 8;segundos para morir contra 4 (con su ritmo de golpe);cuervo % del total;caballo puesto");
        var spawnIndex = 0;
        foreach (var (equipped, name) in new[] { true, false }.SelectMany(e => new[] { "test400Dk", "test400Dw", "test400Elf", "test400Dl", "test400Mg" }.Select(n => (e, n))))
        {
            foreach (var stage in stages)
            {
                var map = await gameContext.GetMapAsync((ushort)stage.Map) ?? throw new InvalidOperationException("sin mapa");
                var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(0) };
                if (!await bot.InitializeAsync("test400", name))
                {
                    throw new InvalidOperationException("no parte " + name);
                }

                if (!equipped)
                {
                    foreach (var item in bot.Inventory!.EquippedItems.ToList())
                    {
                        await bot.Inventory.RemoveItemAsync(item);
                    }
                }

                var stats = bot.Attributes!;
                var (main, second) = name["test400".Length..] switch
                {
                    "Dk" => (Stats.BaseStrength, Stats.BaseEnergy),
                    "Dw" => (Stats.BaseEnergy, Stats.BaseAgility),
                    "Elf" => (Stats.BaseAgility, Stats.BaseStrength),
                    "Dl" => (Stats.BaseStrength, Stats.BaseLeadership),
                    _ => (Stats.BaseStrength, Stats.BaseAgility),
                };
                stats[main] = Math.Min(65500, stage.Points * 0.4f);
                stats[second] = Math.Min(65500, stage.Points * 0.3f);
                stats[Stats.BaseVitality] = Math.Min(65500, stage.Points * 0.3f);
                if (stage.Points >= 262000)
                {
                    // Con 132 resets quedan llenos todos los stats.
                    foreach (var stat in new[] { Stats.BaseStrength, Stats.BaseAgility, Stats.BaseVitality, Stats.BaseEnergy, Stats.BaseLeadership })
                    {
                        stats[stat] = 65500;
                    }
                }

                // El monstruo normal mas comun del mapa (el de nivel del medio).
                var definitions = map.Definition.MonsterSpawns
                    .Select(s => s.MonsterDefinition!)
                    .Where(d => d.ObjectKind == NpcObjectKind.Monster && d.RespawnDelay < TimeSpan.FromMinutes(1))
                    .Distinct()
                    .OrderBy(d => d[Stats.Level])
                    .ToList();
                var definition = definitions[definitions.Count / 2];
                var area = new BasicModel.MonsterSpawnArea
                {
                    MonsterDefinition = definition, GameMap = map.Definition, X1 = 100, X2 = 200, Y1 = 100, Y2 = 200, Quantity = 1, SpawnTrigger = SpawnTrigger.Automatic,
                };
                var monster = (Monster)(await initializer.InitializeSpawnAsync(spawnIndex++, map, area))!;

                // La habilidad de la etapa: la inicial, una intermedia en Aida y la mejor con los stats llenos.
                var tier = stage.Points <= 500 ? 0 : stage.Points < 262000 ? 1 : 2;
                var skillNumber = name["test400".Length..] switch
                {
                    "Dk" => new[] { 23, 42, 43 }[tier],
                    "Dw" => new[] { 17, 9, 14 }[tier],
                    "Elf" => new[] { 24, 235, 46 }[tier],
                    "Dl" => new[] { 60, 61, 65 }[tier],
                    _ => new[] { 23, 55, 236 }[tier],
                };
                var entry = new SkillEntry { Skill = configuration.Skills.First(sk => sk.Number == skillNumber), Level = 0 };

                var given = 0.0;
                var taken = 0.0;
                const int Hits = 1000;
                for (var i = 0; i < Hits; i++)
                {
                    var hit = await bot.CalculateDamageAsync(monster, entry, false);
                    given += hit.HealthDamage + hit.ShieldDamage;
                    var counter = await monster.CalculateDamageAsync(bot, null, false);
                    taken += counter.HealthDamage + counter.ShieldDamage;
                }

                var perHit = given / Hits;
                var ravenShare = string.Empty;
                if (name.EndsWith("Dl", StringComparison.Ordinal))
                {
                    var raven = new AttackerSurrogate(bot, new RavenAttributeSystem(bot));
                    var byRaven = 0.0;
                    for (var i = 0; i < Hits; i++)
                    {
                        var hit = await raven.CalculateDamageAsync(monster, null, false);
                        byRaven += hit.HealthDamage + hit.ShieldDamage;
                    }

                    var ravenPerSecond = byRaven / Hits / Math.Max(100, 1500 - (raven.Attributes[Stats.AttackSpeed] * 10)) * 1000;
                    ravenShare = (100 * ravenPerSecond / (ravenPerSecond + (perHit * 1.2))).ToString("0");
                }
                var monsterHit = taken / Hits;
                var monsterLife = monster.Attributes[Stats.MaximumHealth];
                var life = stats[Stats.MaximumHealth];
                Console.WriteLine(string.Join(';',
                    equipped ? "con" : "sin", name["test400".Length..], stage.Name, (long)perHit, (long)life, (long)monsterLife, (long)monsterHit,
                    (monsterLife / (perHit * 1.2 / (ravenShare.Length == 0 ? 1 : 1 - (double.Parse(ravenShare) / 100)))).ToString("0.0"),
                    (life / Math.Max(1, monsterHit * 8 / 1.8)).ToString("0"),
                    (life / Math.Max(1, monsterHit * 4 / definition.AttackDelay.TotalSeconds)).ToString("0"),
                    ravenShare,
                    name.EndsWith("Dl", StringComparison.Ordinal) ? (stats[Stats.IsHorseEquipped] > 0 ? "si" : "no") : string.Empty));
                await map.RemoveAsync(monster);
                monster.Dispose();
                await bot.DisposeAsync();
            }
        }
    }
}

/// <summary>Lanza cada buff y maldicion de verdad y compara antes y despues.</summary>
internal static class Buffs
{
    public static async Task MeasureAsync(GameConfiguration configuration, GameContext gameContext, MapInitializer initializer, List<Account> accounts)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        feature.Configuration = new MuNormalConfiguration { UseStatCurve = true };
        var families = new Dictionary<string, int> { ["Dw"] = 0, ["Dk"] = 1, ["Elf"] = 2, ["Mg"] = 3, ["Dl"] = 4, ["Sum"] = 5, ["Rf"] = 6 };
        Console.WriteLine("buff;lanza;recibe;vida antes;vida despues;hago antes;hago despues;recibo antes;recibo despues;otros");
        var casts = new (string Label, string Caster, int Skill, bool OnMonster)[]
        {
            ("Swell Life", "Dk", 48, false), ("Barrera del alma", "Dw", 16, false), ("Expansion", "Dw", 233, false),
            ("Greater Damage", "Elf", 28, false), ("Greater Defense", "Elf", 27, false), ("Critico", "Dl", 64, false),
            ("Berserker", "Sum", 218, false), ("Reflexion", "Sum", 217, false), ("Weakness", "Sum", 221, true), ("Innovation", "Sum", 222, true),
            ("Vida RF", "Rf", 267, false), ("Bloqueo RF", "Rf", 268, false), ("Ignorar defensa", "Rf", 266, false),
        };
        var spawnIndex = 0;
        var map = await gameContext.GetMapAsync(33) ?? throw new InvalidOperationException("sin mapa");
        foreach (var cast in casts)
        {
            var skill = configuration.Skills.FirstOrDefault(sk => sk.Number == cast.Skill);
            var owner = accounts
                .SelectMany(a => a.Characters.Select(c => (a.LoginName, Character: c)))
                .Where(x => x.Character.CharacterClass!.Number / 4 == families[cast.Caster])
                .OrderByDescending(x => x.LoginName == "test400")
                .ThenBy(x => x.LoginName, StringComparer.Ordinal)
                .FirstOrDefault();
            if (skill is null || owner.Character is null)
            {
                Console.WriteLine($"{cast.Label};sin {(skill is null ? "habilidad" : "personaje")}");
                continue;
            }

            var bot = new OfflinePlayer(gameContext) { MuHelperSettings = new Settings(0) };
            if (!await bot.InitializeAsync(owner.LoginName, owner.Character.Name))
            {
                throw new InvalidOperationException("no parte " + owner.Character.Name);
            }

            var stats = bot.Attributes!;
            foreach (var stat in new[] { Stats.BaseStrength, Stats.BaseAgility, Stats.BaseVitality, Stats.BaseEnergy, Stats.BaseLeadership })
            {
                if (bot.SelectedCharacter!.Attributes.Any(a => a.Definition == stat))
                {
                    stats[stat] = 65500;
                }
            }

            var definition = map.Definition.MonsterSpawns.Select(sp => sp.MonsterDefinition!)
                .Where(d => d.ObjectKind == NpcObjectKind.Monster && d.RespawnDelay < TimeSpan.FromMinutes(1))
                .OrderByDescending(d => d[Stats.Level]).First();
            var area = new BasicModel.MonsterSpawnArea
            {
                MonsterDefinition = definition, GameMap = map.Definition, X1 = 100, X2 = 200, Y1 = 100, Y2 = 200, Quantity = 1, SpawnTrigger = SpawnTrigger.Automatic,
            };
            var monster = (Monster)(await initializer.InitializeSpawnAsync(spawnIndex++, map, area))!;

            async Task<(double Given, double Taken)> HitsAsync()
            {
                var given = 0.0;
                var taken = 0.0;
                const int Count = 4000;
                for (var i = 0; i < Count; i++)
                {
                    var hit = await bot.CalculateDamageAsync(monster, null, false);
                    given += hit.HealthDamage + hit.ShieldDamage;
                    stats[Stats.CurrentMana] = stats[Stats.MaximumMana];
                    var counter = await monster.CalculateDamageAsync(bot, null, false);
                    taken += counter.HealthDamage + counter.ShieldDamage;
                }

                return (given / Count, taken / Count);
            }

            var lifeBefore = stats[Stats.MaximumHealth];
            var before = await HitsAsync();
            var entry = new SkillEntry { Skill = skill, Level = 0 };
            IAttackable target = cast.OnMonster ? monster : bot;
            var number = skill.MagicEffectDef!.Number;
            for (var i = 0; i < 50 && !target.MagicEffectList.ActiveEffects.ContainsKey(number); i++)
            {
                await target.ApplyMagicEffectAsync(bot, entry);
            }

            var after = await HitsAsync();
            var other = $"activo={target.MagicEffectList.ActiveEffects.ContainsKey(number)} valor={MuNormalBuffs.ValueOn(target, number):0.000} barrera={stats[Stats.SoulBarrierReceiveDecrement]:0.000} ignora={stats[Stats.DefenseIgnoreChance]:0.000} refleja={stats[Stats.DamageReflection]:0.000}";
            Console.WriteLine(string.Join(';', cast.Label, cast.Caster, cast.OnMonster ? "monstruo" : "si mismo",
                (long)lifeBefore, (long)stats[Stats.MaximumHealth], (long)before.Given, (long)after.Given, (long)before.Taken, (long)after.Taken, other));
            await map.RemoveAsync(monster);
            monster.Dispose();
            await bot.DisposeAsync();
        }
    }
}

/// <summary>Cada clase con su mejor habilidad contra las demas: stats llenos, sin equipo, sin pociones ni cura.</summary>
internal static class Duels
{
    public static async Task MeasureAsync(GameConfiguration configuration, GameContext gameContext, List<Account> accounts)
    {
        gameContext.PlugInManager.ActivatePlugIn(typeof(MuNormalFeaturePlugIn));
        var feature = gameContext.FeaturePlugIns.GetPlugIn<MuNormalFeaturePlugIn>() ?? throw new InvalidOperationException("sin reglas del MU normal");
        feature.Configuration = new MuNormalConfiguration { UseStatCurve = true };
        var classes = new (string Name, int Family, int Skill)[]
        {
            ("Dk", 1, 43), ("Dw", 0, 14), ("Elf", 2, 46), ("Mg", 3, 236), ("Dl", 4, 65), ("Sum", 5, 230), ("Rf", 6, 270),
        };
        var fighters = new List<(string Name, OfflinePlayer Bot, SkillEntry Skill)>();
        foreach (var (name, family, skillNumber) in classes)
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
                throw new InvalidOperationException("no parte " + name);
            }

            foreach (var item in bot.Inventory!.EquippedItems.ToList())
            {
                await bot.Inventory.RemoveItemAsync(item);
            }

            // El Dark Lord pelea montado en su caballo y con su cuervo, como se disenaron sus partes (75 + 10 + 15 %).
            if (name == "Dl")
            {
                foreach (var (number, slot) in new[] { (4, MUnique.OpenMU.DataModel.InventoryConstants.PetSlot), (5, MUnique.OpenMU.DataModel.InventoryConstants.RightHandSlot) })
                {
                    var pet = bot.PersistenceContext.CreateNew<Item>();
                    pet.Definition = configuration.Items.First(d => d.Group == 13 && d.Number == number);
                    pet.Durability = 255;
                    pet.Level = 50;
                    if (!await bot.Inventory.AddItemAsync(slot, pet))
                    {
                        throw new InvalidOperationException("no entra la mascota " + number);
                    }
                }

                Console.WriteLine($"Dl con caballo: {bot.Attributes![Stats.IsHorseEquipped] > 0}, cuervo: {bot.Inventory.GetItem(MUnique.OpenMU.DataModel.InventoryConstants.RightHandSlot) is not null}");
            }

            foreach (var stat in new[] { Stats.BaseStrength, Stats.BaseAgility, Stats.BaseVitality, Stats.BaseEnergy, Stats.BaseLeadership })
            {
                if (bot.SelectedCharacter!.Attributes.Any(a => a.Definition == stat))
                {
                    bot.Attributes![stat] = 65500;
                }
            }

            fighters.Add((name, bot, new SkillEntry { Skill = configuration.Skills.First(sk => sk.Number == skillNumber), Level = 0 }));
        }

        async Task<double> SecondsToKillAsync((string Name, OfflinePlayer Bot, SkillEntry Skill) attacker, (string Name, OfflinePlayer Bot, SkillEntry Skill) defender)
        {
            var total = 0.0;
            const int Count = 3000;
            for (var i = 0; i < Count; i++)
            {
                defender.Bot.Attributes![Stats.CurrentMana] = defender.Bot.Attributes[Stats.MaximumMana];
                var hit = await attacker.Bot.CalculateDamageAsync(defender.Bot, attacker.Skill, false);
                total += hit.HealthDamage + hit.ShieldDamage;
            }

            var life = defender.Bot.Attributes![Stats.MaximumHealth] + defender.Bot.Attributes[Stats.MaximumShield];
            var perSecond = total / Count * Math.Max(1, (int)attacker.Skill.Skill!.NumberOfHitsPerAttack) * 1.2;

            // El cuervo del Dark Lord pega por su cuenta, con su propio ritmo.
            if (attacker.Name == "Dl")
            {
                var raven = new AttackerSurrogate(attacker.Bot, new RavenAttributeSystem(attacker.Bot));
                var byRaven = 0.0;
                for (var i = 0; i < Count; i++)
                {
                    defender.Bot.Attributes![Stats.CurrentMana] = defender.Bot.Attributes[Stats.MaximumMana];
                    var hit = await raven.CalculateDamageAsync(defender.Bot, null, false);
                    byRaven += hit.HealthDamage + hit.ShieldDamage;
                }

                perSecond += byRaven / Count / Math.Max(100, 1500 - (raven.Attributes[Stats.AttackSpeed] * 10)) * 1000;
            }

            return life / perSecond;
        }

        var summoner = fighters.First(f => f.Name == "Sum");

        // Cada uno se pone sus propios buffs. Barrera y mana: el mana se rellena antes de cada golpe.
        if (Environment.GetCommandLineArgs().Contains("buffs-puestos"))
        {
            var own = new Dictionary<string, int[]> { ["Dk"] = [48], ["Dw"] = [16, 233], ["Elf"] = [28, 27], ["Dl"] = [64], ["Sum"] = [218], ["Rf"] = [267, 268, 266] };
            foreach (var fighter in fighters)
            {
                foreach (var number in own.GetValueOrDefault(fighter.Name, []))
                {
                    await fighter.Bot.ApplyMagicEffectAsync(fighter.Bot, new SkillEntry { Skill = configuration.Skills.First(sk => sk.Number == number), Level = 0 });
                }

                fighter.Bot.Attributes![Stats.CurrentHealth] = fighter.Bot.Attributes[Stats.MaximumHealth];
                Console.WriteLine($"buffs de {fighter.Name}: {fighter.Bot.MagicEffectList.ActiveEffects.Count}");
            }
        }

        // Segundos con pocion: cada segundo recupera una parte de su vida y escudo maximos.
        string WithPotion(double seconds, OfflinePlayer defender, double share)
        {
            var life = defender.Attributes![Stats.MaximumHealth] + defender.Attributes[Stats.MaximumShield];
            var net = (life / seconds) - (life * share);
            return net <= 0 ? "nunca" : (life / net).ToString("0");
        }

        Console.WriteLine("clase;vida+escudo;contra;segundos que tarda en matar;segundos que tarda en morir;con maldiciones: mata en;muere en");
        foreach (var fighter in fighters)
        {
            foreach (var rival in fighters.Where(r => r.Name != fighter.Name && (fighter.Name == "Sum" || r.Name != "Sum")))
            {
                var kill = await SecondsToKillAsync(fighter, rival);
                var die = await SecondsToKillAsync(rival, fighter);
                var cursedKill = string.Empty;
                var cursedDie = string.Empty;
                if (fighter.Name == "Sum")
                {
                    foreach (var curse in new[] { 221, 222 })
                    {
                        await rival.Bot.ApplyMagicEffectAsync(summoner.Bot, new SkillEntry { Skill = configuration.Skills.First(sk => sk.Number == curse), Level = 0 });
                    }

                    cursedKill = (await SecondsToKillAsync(fighter, rival)).ToString("0.0");
                    cursedDie = (await SecondsToKillAsync(rival, fighter)).ToString("0.0") + $" (maldiciones activas: {rival.Bot.MagicEffectList.ActiveEffects.Count})";
                    await rival.Bot.MagicEffectList.ClearAllEffectsAsync();
                }

                Console.WriteLine(string.Join(';', fighter.Name, (long)(fighter.Bot.Attributes![Stats.MaximumHealth] + fighter.Bot.Attributes[Stats.MaximumShield]), rival.Name,
                    kill.ToString("0.0"), die.ToString("0.0"), cursedKill, cursedDie,
                    "con pocion 1%: mata en " + WithPotion(kill, rival.Bot, 0.01), "muere en " + WithPotion(die, fighter.Bot, 0.01)));
            }
        }
    }
}
