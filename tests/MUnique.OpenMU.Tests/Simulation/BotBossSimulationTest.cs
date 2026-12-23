// <copyright file="BotBossSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Bots fight the ten bosses in their rooms: they take their life down step by step and look at what comes out.
/// </summary>
[TestFixture]
public class BotBossSimulationTest
{
    private static readonly string[] JewelsAndPrizes = ["14-13", "14-14", "12-15"];

    private BotWorld _world = null!;
    private DateTime _clock;

    [SetUp]
    public async Task SetUpAsync()
    {
        this._world = await BotWorld.CreateAsync().ConfigureAwait(false);
        this._clock = DateTime.UtcNow;
    }

    [TearDown]
    public async Task TearDownAsync() => await this._world.DisposeAsync().ConfigureAwait(false);

    /// <summary>
    /// Every boss: three bots enter, take him down in steps, he dies, everybody gets prizes and goes back.
    /// </summary>
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(9)]
    [TestCase(10)]
    public async Task ThreeBotsKillTheBossAsync(int order)
    {
        var (room, bots) = await this.OpenRoomAsync(order, 3).ConfigureAwait(false);
        var origin = 0;
        await this.TickAsync(room, bots, 3).ConfigureAwait(false);
        if (order == MuNormalSelupanRoom.Order)
        {
            await this.BreakNestAsync(room, bots).ConfigureAwait(false);
        }

        var boss = Boss(room);
        var fullLife = boss.Health;
        Assert.That(fullLife, Is.GreaterThan(0));
        var everHelpers = 0;
        foreach (var share in new[] { 0.9, 0.74, 0.6, 0.49, 0.35, 0.24, 0.1 })
        {
            await this.DriveDownAsync(room, boss, bots, share).ConfigureAwait(false);
            await this.TickAsync(room, bots, 12).ConfigureAwait(false);
            var others = Others(room, boss);
            everHelpers = Math.Max(everHelpers, others.Count);
            TestContext.Out.WriteLine($"SIM jefe {order} vida {(double)boss.Health / Life(boss):P0} otros monstruos: {string.Join(',', others.GroupBy(m => m.Definition.Designation.ToString()).Select(g => $"{g.Count()}x {g.Key}"))} recibe {boss.DamageTakenShare:P0}");
        }

        await this.KillBossAsync(room, bots).ConfigureAwait(false);
        foreach (var message in bots[0].Messages.Distinct())
        {
            TestContext.Out.WriteLine($"SIM jefe {order} aviso: {message}");
        }

        var vault = MuNormalBossVault.Of(this._world.Context);
        var prizes = bots.ToDictionary(b => b.Name, b => vault.GetPrizes(b.Player.Account!.LoginName));
        TestContext.Out.WriteLine($"SIM jefe {order} premios: {string.Join("; ", prizes.Select(p => p.Key + " = " + string.Join(',', p.Value.Select(x => $"{x.Group}-{x.Number}({x.Level})"))))}");
        var jewels = prizes.Values.SelectMany(p => p).Count(p => JewelsAndPrizes.Contains($"{p.Group}-{p.Number}"));
        Assert.That(jewels, Is.GreaterThanOrEqualTo(MuNormalBossSchedule.GetJewelPot(room.Rank)), "jewels of the pot");
        Assert.That(bots.All(b => b.Player.Money > 0), Is.True, "zen for everybody");
        Assert.That(Others(room, null), Is.Empty, "something of the fight stayed in the room");

        await room.CloseAsync().ConfigureAwait(false);
        foreach (var bot in bots)
        {
            await bot.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
            Assert.That((int)bot.Player.CurrentMap!.MapId, Is.EqualTo(origin), bot.Name + " didn't go back");
        }
    }

    /// <summary>
    /// Zaikan calls helpers at 75, 50 and 25 %; while they live he takes half, afterwards all of it.
    /// </summary>
    [Test]
    public async Task ZaikanIsGuardedByHisHelpersAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalZaikanRoom.Order, 3).ConfigureAwait(false);
        var boss = Boss(room);
        await this.DriveDownAsync(room, boss, bots, 0.74).ConfigureAwait(false);
        await this.TickAsync(room, bots, 2).ConfigureAwait(false);
        var helpers = Others(room, boss);
        Assert.That(helpers, Has.Count.EqualTo(MuNormalZaikanRoom.GetHelperCount(3)));

        var before = boss.Health;
        await boss.ApplyBleedingDamageAsync(bots[0].Player, 1000).ConfigureAwait(false);
        Assert.That(before - boss.Health, Is.EqualTo(500), "half damage");

        foreach (var helper in helpers)
        {
            await helper.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        }

        await this.TickAsync(room, bots, 2).ConfigureAwait(false);
        before = boss.Health;
        await boss.ApplyBleedingDamageAsync(bots[0].Player, 1000).ConfigureAwait(false);
        Assert.That(before - boss.Health, Is.EqualTo(1000), "full damage again");
    }

    /// <summary>
    /// The Red Dragon can't be hit while he flies; he lands when the small dragons are dead.
    /// </summary>
    [Test]
    public async Task RedDragonCannotBeHitInTheAirAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalRedDragonRoom.Order, 3).ConfigureAwait(false);
        var boss = Boss(room);
        await bots[0].ApproachAsync(boss).ConfigureAwait(false);
        var before = boss.Health;
        for (var i = 0; i < 10; i++)
        {
            await bots[0].AttackAsync(boss).ConfigureAwait(false);
        }

        Assert.That(boss.Health, Is.LessThan(before), "on the ground the bots must hurt him");

        await this.DriveDownAsync(room, boss, bots, 0.7).ConfigureAwait(false);
        await this.TickAsync(room, bots, 2).ConfigureAwait(false);
        var helpers = Others(room, boss);
        Assert.That(helpers, Is.Not.Empty, "no small dragons");
        before = boss.Health;
        await bots[0].ApproachAsync(boss).ConfigureAwait(false);
        for (var i = 0; i < 10; i++)
        {
            await bots[0].AttackAsync(boss).ConfigureAwait(false);
        }

        Assert.That(boss.Health, Is.EqualTo(before), "hit while flying");

        foreach (var helper in helpers)
        {
            await helper.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        }

        await this.TickAsync(room, bots, 3).ConfigureAwait(false);
        await bots[0].ApproachAsync(boss).ConfigureAwait(false);
        for (var i = 0; i < 10; i++)
        {
            await bots[0].AttackAsync(boss).ConfigureAwait(false);
        }

        Assert.That(boss.Health, Is.LessThan(before), "still not hittable after landing");
    }

    /// <summary>
    /// The protectors of Erohim take damage away and come back after 40 seconds.
    /// </summary>
    [Test]
    public async Task ErohimProtectorsReviveAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalErohimRoom.Order, 3).ConfigureAwait(false);
        var boss = Boss(room);
        await this.TickAsync(room, bots, 2).ConfigureAwait(false);
        var protectors = Others(room, boss);
        Assert.That(protectors, Has.Count.EqualTo(4));
        Assert.That(boss.DamageTakenShare, Is.EqualTo(0.2).Within(0.001));

        foreach (var protector in protectors)
        {
            await protector.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        }

        await this.TickAsync(room, bots, 2).ConfigureAwait(false);
        Assert.That(boss.DamageTakenShare, Is.EqualTo(1));
        await this.TickAsync(room, bots, 30).ConfigureAwait(false);
        Assert.That(Others(room, boss), Is.Empty, "back too early");
        await this.TickAsync(room, bots, 12).ConfigureAwait(false);
        Assert.That(Others(room, boss), Has.Count.EqualTo(4), "they didn't come back");
    }

    /// <summary>
    /// Kundun and the Dark Phoenix come back once, with half of the life; the prizes come only at the second death.
    /// </summary>
    [TestCase(MuNormalDarkPhoenixRoom.Order)]
    [TestCase(MuNormalKundunRoom.Order)]
    public async Task BossIsBornAgainOnceAsync(int order)
    {
        var (room, bots) = await this.OpenRoomAsync(order, 2).ConfigureAwait(false);
        var boss = Boss(room);
        var life = Life(boss);
        await this.DriveDownAsync(room, boss, bots, 0.01).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        Assert.That(room.IsOver, Is.False, "over at the first death");
        await this.TickAsync(room, bots, 5).ConfigureAwait(false);
        var second = Boss(room);
        Assert.That(second, Is.Not.SameAs(boss));
        Assert.That(Life(second), Is.EqualTo(life / 2).Within(2));
        await second.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        await Wait.UntilAsync(() => room.IsOver && bots[0].Player.Money > 0, "no prizes at the second death").ConfigureAwait(false);
    }

    /// <summary>
    /// A bot which dies leaves the room, comes back and still gets prizes; who did almost nothing gets none.
    /// </summary>
    [Test]
    public async Task DeathReturnAndIdlersAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalIceQueenRoom.Order, 3).ConfigureAwait(false);
        var boss = Boss(room);
        var (hero, fallen, idler) = (bots[0], bots[1], bots[2]);
        await boss.ApplyBleedingDamageAsync(fallen.Player, (uint)(Life(boss) / 4)).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(idler.Player, 10).ConfigureAwait(false);

        await fallen.Player.ApplyBleedingDamageAsync(boss, 100_000_000).ConfigureAwait(false);
        Assert.That(fallen.Player.IsAlive, Is.False);
        await room.TickAsync(this._clock).ConfigureAwait(false);
        await fallen.WaitRespawnAsync().ConfigureAwait(false);
        Assert.That(room.IsInside(fallen.Player), Is.False, "the dead stayed in the room");

        var lifeBefore = Life(boss);
        await room.EnterAsync(fallen.Player).ConfigureAwait(false);
        await fallen.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        Assert.That(room.IsInside(fallen.Player), Is.True, "couldn't come back");
        Assert.That(Life(boss), Is.EqualTo(lifeBefore), "coming back must not give the boss more life");

        await this.DriveDownAsync(room, boss, [hero], 0.01).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(hero.Player, int.MaxValue).ConfigureAwait(false);
        await Wait.UntilAsync(() => room.IsOver && hero.Player.Money > 0, "no prizes").ConfigureAwait(false);
        await Task.Delay(300).ConfigureAwait(false);
        Assert.That(fallen.Player.Money, Is.GreaterThan(0), "the one who died did a quarter of the damage");
        Assert.That(idler.Player.Money, Is.Zero, "almost no damage gets nothing");
    }

    /// <summary>
    /// When the time is over, the boss leaves and nobody gets anything.
    /// </summary>
    [Test]
    public async Task TimeRunsOutAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalBalrogRoom.Order, 2).ConfigureAwait(false);
        var boss = Boss(room);
        await boss.ApplyBleedingDamageAsync(bots[0].Player, (uint)(Life(boss) / 2)).ConfigureAwait(false);
        await room.GiveUpAsync().ConfigureAwait(false);
        Assert.That(room.IsOver, Is.True);
        Assert.That(Others(room, null), Is.Empty);
        Assert.That(bots[0].Player.Money, Is.Zero);
        Assert.That(MuNormalBossVault.Of(this._world.Context).GetPrizes(bots[0].Player.Account!.LoginName), Is.Empty);
        Assert.That(bots[0].Messages, Has.Some.Contains("se retira"));
    }

    /// <summary>
    /// In a PvP room the bots kill each other: the kill gives PK and counts in the ranking of the boss; the one with more damage
    /// gets the bigger share of the zen.
    /// </summary>
    [Test]
    public async Task PvpRoomAsync()
    {
        var (room, bots) = await this.OpenRoomAsync(MuNormalRedDragonRoom.Order, 3).ConfigureAwait(false);
        var boss = Boss(room);
        Assert.That(MuNormalBossRoom.IsPvpMap(room.Map), Is.True);

        await boss.ApplyBleedingDamageAsync(bots[0].Player, (uint)(Life(boss) * 0.6)).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(bots[1].Player, (uint)(Life(boss) * 0.1)).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(bots[2].Player, (uint)(Life(boss) * 0.1)).ConfigureAwait(false);

        await bots[1].KillAsync(bots[2]).ConfigureAwait(false);
        Assert.That(bots[2].Player.IsAlive, Is.False);
        Assert.That(bots[1].State, Is.EqualTo(DataModel.Entities.HeroState.PlayerKillWarning));
        var vault = MuNormalBossVault.Of(this._world.Context);
        Assert.That(vault.GetPkRanking(MuNormalRedDragonRoom.Order, 5), Is.EqualTo(new[] { (bots[1].Name, 1) }));

        await boss.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        await Wait.UntilAsync(() => room.IsOver && bots[0].Player.Money > 0 && bots[1].Player.Money > 0, "no prizes").ConfigureAwait(false);
        TestContext.Out.WriteLine($"SIM reparto PvP del zen: {bots[0].Player.Money} / {bots[1].Player.Money} / {bots[2].Player.Money}");
        Assert.That(bots[0].Player.Money, Is.GreaterThan(bots[1].Player.Money * 2));
        Assert.That(vault.GetDragonSlayerSeconds(bots[0].Name), Is.GreaterThan(0), "title of the Dragon Slayer");
    }

    /// <summary>
    /// The whole way as in the game: the boss is announced, the bots sign up, the clock opens the room and takes them in.
    /// </summary>
    [Test]
    public async Task SignUpAndEnterByTheClockAsync()
    {
        var one = await this._world.AddBotAsync("Anota1").ConfigureAwait(false);
        var two = await this._world.AddBotAsync("Anota2").ConfigureAwait(false);
        var newbie = await this._world.AddBotAsync("Nuevo", level: 10).ConfigureAwait(false);
        this._world.Rules.BossRooms = true;

        await MuNormalBossPlugIn.OpenNowAsync(this._world.Context, MuNormalIceQueenRoom.Order).ConfigureAwait(false);
        await MuNormalBossPlugIn.JoinAsync(one.Player).ConfigureAwait(false);
        await MuNormalBossPlugIn.JoinAsync(two.Player).ConfigureAwait(false);
        await MuNormalBossPlugIn.JoinAsync(newbie.Player).ConfigureAwait(false);
        Assert.That(one.Messages, Has.Some.Contains("Anotado"));
        Assert.That(newbie.Messages, Has.Some.Contains("nivel 30"));

        await Wait.UntilAsync(() => one.Player.CurrentMap is null && two.Player.CurrentMap is null, "the clock didn't take them in", 45).ConfigureAwait(false);
        await one.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        await two.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        await Task.Delay(2500).ConfigureAwait(false);
        Assert.That(one.Player.CurrentMap, Is.Not.Null.And.SameAs(two.Player.CurrentMap));
        Assert.That(one.Player.CurrentMap!.IsInstance, Is.True, "not in the room, or thrown out again");
    }

    private static int Life(Monster monster) => (int)monster.Attributes[Stats.MaximumHealth];

    private static List<Monster> Monsters(MuNormalBossRoom room)
        => room.Map.GetAttackablesInRange(new Point(128, 128), 255).OfType<Monster>().Where(m => m.IsAlive && m.Definition.ObjectKind == DataModel.Configuration.NpcObjectKind.Monster).ToList();

    private static Monster Boss(MuNormalBossRoom room)
    {
        var number = room.Boss switch
        {
            MuNormalIceQueenRoom.Order => MuNormalIceQueenRoom.Monster,
            MuNormalBalrogRoom.Order => MuNormalBalrogRoom.Monster,
            MuNormalHydraRoom.Order => MuNormalHydraRoom.Monster,
            MuNormalZaikanRoom.Order => MuNormalZaikanRoom.Monster,
            MuNormalHellMaineRoom.Order => MuNormalHellMaineRoom.Monster,
            MuNormalDarkPhoenixRoom.Order => MuNormalDarkPhoenixRoom.Monster,
            MuNormalSelupanRoom.Order => MuNormalSelupanRoom.Monster,
            MuNormalRedDragonRoom.Order => MuNormalRedDragonRoom.Monster,
            MuNormalErohimRoom.Order => MuNormalErohimRoom.Monster,
            _ => MuNormalKundunRoom.Monster,
        };
        return Monsters(room).Single(m => m.Definition.Number == number);
    }

    private static List<Monster> Others(MuNormalBossRoom room, Monster? boss) => Monsters(room).Where(m => m != boss).ToList();

    private async Task<(MuNormalBossRoom Room, List<Bot> Bots)> OpenRoomAsync(int order, int count)
    {
        var bots = new List<Bot>();
        for (var i = 0; i < count; i++)
        {
            bots.Add(await this._world.AddBotAsync("Bot" + i, vitality: 30000).ConfigureAwait(false));
        }

        var rank = bots[0].Player.GetRoomRank();
        var room = await MuNormalBossRoom.CreateAsync(this._world.Context, this._world.Rules, order, rank).ConfigureAwait(false);
        Assert.That(room, Is.Not.Null, "the room couldn't be created");
        foreach (var bot in bots)
        {
            await room!.EnterAsync(bot.Player).ConfigureAwait(false);
            await bot.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
            Assert.That(room.IsInside(bot.Player), Is.True, bot.Name + " isn't inside");
        }

        return (room!, bots);
    }

    private async Task TickAsync(MuNormalBossRoom room, IReadOnlyList<Bot> bots, int seconds)
    {
        for (var i = 0; i < seconds; i++)
        {
            foreach (var bot in bots.Where(b => b.Player.IsAlive))
            {
                bot.Heal();
            }

            this._clock = this._clock.AddSeconds(1);
            await room.TickAsync(this._clock).ConfigureAwait(false);
        }
    }

    private async Task DriveDownAsync(MuNormalBossRoom room, Monster boss, IReadOnlyList<Bot> bots, double share)
    {
        var target = (int)(Life(boss) * share);
        for (var i = 0; i < 2000 && boss.IsAlive && boss.Health > target; i++)
        {
            // The dragon in the air and the protectors change what a hit does; a small step never jumps a phase.
            var step = Math.Min(Life(boss) / 100, boss.Health - target);
            var before = boss.Health;
            await boss.ApplyBleedingDamageAsync(bots[i % bots.Count].Player, (uint)Math.Max(1, step / Math.Max(0.1, boss.DamageTakenShare))).ConfigureAwait(false);
            if (boss.Health >= before)
            {
                // Not hittable now: kill what protects him and let time pass.
                foreach (var other in Others(room, boss))
                {
                    await other.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
                }

                await this.TickAsync(room, bots, 2).ConfigureAwait(false);
            }
        }

        Assert.That(boss.Health, Is.LessThanOrEqualTo(target + 2), "couldn't take his life down");
    }

    private async Task BreakNestAsync(MuNormalBossRoom room, IReadOnlyList<Bot> bots)
    {
        var eggs = Monsters(room).Where(m => m.Definition.Number is >= 460 and <= 462).ToList();
        Assert.That(eggs, Has.Count.EqualTo(15), "eggs of the nest");
        foreach (var egg in eggs)
        {
            await egg.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        }

        await this.TickAsync(room, bots, 3).ConfigureAwait(false);
        var spiders = Monsters(room).Count(m => m.Definition.Number == MuNormalSelupanRoom.Spider);
        TestContext.Out.WriteLine($"SIM Selupan: de 15 huevos salieron {spiders} arañas");
        Assert.That(spiders, Is.InRange(15, 45));
        Assert.That(Monsters(room).Count(m => m.Definition.Number == MuNormalSelupanRoom.Monster), Is.EqualTo(1), "Selupan didn't appear");
    }

    private async Task KillBossAsync(MuNormalBossRoom room, IReadOnlyList<Bot> bots)
    {
        var boss = Boss(room);
        await this.DriveDownAsync(room, boss, bots, 0.01).ConfigureAwait(false);
        await boss.ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        if (room.Boss is MuNormalDarkPhoenixRoom.Order or MuNormalKundunRoom.Order)
        {
            await this.TickAsync(room, bots, 5).ConfigureAwait(false);
            await Boss(room).ApplyBleedingDamageAsync(bots[0].Player, int.MaxValue).ConfigureAwait(false);
        }

        await Wait.UntilAsync(() => room.IsOver && bots.All(b => b.Player.Money > 0), "the fight didn't end with prizes").ConfigureAwait(false);
        await Task.Delay(500).ConfigureAwait(false);
    }
}
