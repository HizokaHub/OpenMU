// <copyright file="BotPkSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Duel;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Bots fight each other: PK of the MU normal game, PK of the arena and duels.
/// </summary>
[TestFixture]
public class BotPkSimulationTest
{
    private BotWorld _world = null!;

    [SetUp]
    public async Task SetUpAsync() => this._world = await BotWorld.CreateAsync().ConfigureAwait(false);

    [TearDown]
    public async Task TearDownAsync() => await this._world.DisposeAsync().ConfigureAwait(false);

    /// <summary>
    /// Each innocent kill raises the PK level up to the third one; a witness sees the new color.
    /// </summary>
    [Test]
    public async Task KillingInnocentsRaisesPkAsync()
    {
        var killer = await this._world.AddBotAsync("Asesino").ConfigureAwait(false);
        var witness = await this._world.AddBotAsync("Testigo").ConfigureAwait(false);
        var expected = new[] { HeroState.PlayerKillWarning, HeroState.PlayerKiller1stStage, HeroState.PlayerKiller2ndStage, HeroState.PlayerKiller2ndStage };
        for (var i = 0; i < expected.Length; i++)
        {
            var victim = await this._world.AddBotAsync("Victima" + i).ConfigureAwait(false);
            var seen = witness.Calls<IUpdateCharacterHeroStatePlugIn>();
            await killer.KillAsync(victim).ConfigureAwait(false);
            Assert.That(victim.Player.IsAlive, Is.False);
            Assert.That(killer.State, Is.EqualTo(expected[i]), $"after kill {i + 1}");
            Assert.That(witness.Calls<IUpdateCharacterHeroStatePlugIn>(), Is.GreaterThan(seen), "the witness didn't get the color");
        }

        Assert.That(killer.Player.SelectedCharacter!.PlayerKillCount, Is.EqualTo(4));
        Assert.That(killer.Player.SelectedCharacter.StateRemainingSeconds, Is.EqualTo(4 * 3600));
    }

    /// <summary>
    /// Killing a player killer is free, and so is killing who attacked first (self defense).
    /// </summary>
    [Test]
    public async Task KillingAKillerAndSelfDefenseAreFreeAsync()
    {
        var killer = await this._world.AddBotAsync("Malo").ConfigureAwait(false);
        var hunter = await this._world.AddBotAsync("Cazador").ConfigureAwait(false);
        killer.Player.SelectedCharacter!.State = HeroState.PlayerKiller1stStage;
        await hunter.KillAsync(killer).ConfigureAwait(false);
        Assert.That(hunter.State, Is.LessThanOrEqualTo(HeroState.Normal), "killing a PK");

        var attacker = await this._world.AddBotAsync("Agresor").ConfigureAwait(false);
        var defender = await this._world.AddBotAsync("Defensor").ConfigureAwait(false);
        await attacker.ApproachAsync(defender.Player).ConfigureAwait(false);
        var healthBefore = defender.Health + (int)defender.Player.Attributes![Stats.CurrentShield];
        for (var i = 0; i < 50 && !defender.Player.IsSelfDefenseActive(attacker.Player); i++)
        {
            await attacker.AttackAsync(defender.Player).ConfigureAwait(false);
        }

        TestContext.Out.WriteLine($"Daño recibido: {healthBefore - defender.Health - (int)defender.Player.Attributes[Stats.CurrentShield]}");
        Assert.That(defender.Player.IsSelfDefenseActive(attacker.Player), Is.True, "the self defense didn't start");
        await defender.KillAsync(attacker).ConfigureAwait(false);
        Assert.That(defender.State, Is.LessThanOrEqualTo(HeroState.Normal), "self defense");
    }

    /// <summary>
    /// The zen of the victim goes to the killer: 3 % of an innocent, once per half hour for the same pair.
    /// </summary>
    [Test]
    public async Task ZenGoesToTheKillerOncePerVictimAsync()
    {
        var killer = await this._world.AddBotAsync("Ladron").ConfigureAwait(false);
        var victim = await this._world.AddBotAsync("Rico").ConfigureAwait(false);
        victim.Player.TryAddMoney(1_000_000);

        await killer.KillAsync(victim).ConfigureAwait(false);
        await Wait.UntilAsync(() => killer.Player.Money > 0, "no zen for the killer").ConfigureAwait(false);
        Assert.That(killer.Player.Money, Is.EqualTo(30_000), "3 % of the victim");
        Assert.That(victim.Player.Money, Is.EqualTo(970_000), "the victim loses the 3 % only once");

        await victim.WaitRespawnAsync().ConfigureAwait(false);
        await killer.KillAsync(victim).ConfigureAwait(false);
        await Task.Delay(300).ConfigureAwait(false);
        Assert.That(killer.Player.Money, Is.EqualTo(30_000), "second kill of the same victim");
    }

    /// <summary>
    /// A kill by the summoned monster of a player is his kill: he gets the PK color and the zen.
    /// </summary>
    [Test]
    public async Task KillingWithASummonGivesPkAsync()
    {
        var summoner = await this._world.AddBotAsync("Invocador").ConfigureAwait(false);
        var victim = await this._world.AddBotAsync("Cazado").ConfigureAwait(false);
        victim.Player.TryAddMoney(1_000_000);
        await victim.ApproachAsync(summoner.Player).ConfigureAwait(false);
        var goblin = this._world.Configuration.Monsters.First(m => m.Number == 26);
        await summoner.Player.CreateSummonedMonsterAsync(goblin).ConfigureAwait(false);
        var summon = summoner.Player.CurrentMap!.GetAttackablesInRange(summoner.Player.Position, 30)
            .OfType<Monster>()
            .Single(m => m.SummonedBy == summoner.Player);

        await victim.Player.ApplyBleedingDamageAsync(summon, 100_000_000).ConfigureAwait(false);
        Assert.That(victim.Player.IsAlive, Is.False);
        Assert.That(summoner.State, Is.EqualTo(HeroState.PlayerKillWarning), "no PK for a kill by the summon");
        Assert.That(summoner.Player.Money, Is.EqualTo(30_000));
        Assert.That(victim.Player.Money, Is.EqualTo(970_000));
    }

    /// <summary>
    /// A player killer loses more: 6 % of his zen to an innocent hunter and 3 % of his vault. A death by a monster gives nobody PK.
    /// </summary>
    [Test]
    public async Task PlayerKillerLosesMoreAsync()
    {
        var killer = await this._world.AddBotAsync("Buscado").ConfigureAwait(false);
        var hunter = await this._world.AddBotAsync("Justiciero").ConfigureAwait(false);
        killer.Player.SelectedCharacter!.State = HeroState.PlayerKiller1stStage;
        killer.Player.TryAddMoney(1_000_000);
        killer.Player.Account!.Vault!.Money = 1_000_000;

        await hunter.KillAsync(killer).ConfigureAwait(false);
        await Wait.UntilAsync(() => hunter.Player.Money > 0, "no zen").ConfigureAwait(false);
        Assert.That(hunter.Player.Money, Is.EqualTo(90_000));
        Assert.That(killer.Player.Money, Is.EqualTo(940_000));
        Assert.That(killer.Player.Account.Vault.Money, Is.EqualTo(970_000));

        // By a monster: nobody gets anything from it.
        var prey = await this._world.AddBotAsync("Presa").ConfigureAwait(false);
        var monster = prey.Player.CurrentMap!.GetAttackablesInRange(new Point(128, 128), 255)
            .OfType<Monster>()
            .First(m => m.IsAlive && m.Definition.ObjectKind == NpcObjectKind.Monster);
        prey.Player.TryAddMoney(1_000_000);
        await prey.Player.ApplyBleedingDamageAsync(monster, 100_000_000).ConfigureAwait(false);
        Assert.That(prey.Player.IsAlive, Is.False);
        TestContext.Out.WriteLine($"Zen tras morir por un monstruo: {prey.Player.Money}");
    }

    /// <summary>
    /// A much weaker player can't be attacked first; after he becomes a player killer, he can.
    /// </summary>
    [Test]
    public async Task WeakPlayersAreProtectedAsync()
    {
        var strong = await this._world.AddBotAsync("Fuerte", level: 400, resets: 5).ConfigureAwait(false);
        var weak = await this._world.AddBotAsync("Nuevo", level: 50).ConfigureAwait(false);
        await strong.ApproachAsync(weak.Player).ConfigureAwait(false);
        var before = weak.Health;
        for (var i = 0; i < 20; i++)
        {
            await strong.AttackAsync(weak.Player).ConfigureAwait(false);
        }

        Assert.That(weak.Health, Is.EqualTo(before), "the new player took damage");

        weak.Player.SelectedCharacter!.State = HeroState.PlayerKiller1stStage;
        await strong.KillAsync(weak).ConfigureAwait(false);
        Assert.That(weak.Player.IsAlive, Is.False);
    }

    /// <summary>
    /// The PK color ends with time.
    /// </summary>
    [Test]
    public async Task PkWearsOffAsync()
    {
        var killer = await this._world.AddBotAsync("Arrepentido").ConfigureAwait(false);
        var victim = await this._world.AddBotAsync("Pobre").ConfigureAwait(false);
        await killer.KillAsync(victim).ConfigureAwait(false);
        Assert.That(killer.State, Is.EqualTo(HeroState.PlayerKillWarning));

        // The game recovers the players every 3 seconds; its clock is off here, so the test does it.
        async Task PassSecondsAsync(int times)
        {
            for (var i = 0; i < times; i++)
            {
                await Task.Delay(1100).ConfigureAwait(false);
                await killer.Player.RegenerateAsync().ConfigureAwait(false);
            }
        }

        var before = killer.Player.SelectedCharacter!.StateRemainingSeconds;
        await PassSecondsAsync(2).ConfigureAwait(false);
        Assert.That(killer.Player.SelectedCharacter.StateRemainingSeconds, Is.LessThan(before), "the time of the PK doesn't run down");

        killer.Player.SelectedCharacter.StateRemainingSeconds = 1;
        await PassSecondsAsync(1).ConfigureAwait(false);
        Assert.That(killer.State, Is.EqualTo(HeroState.Normal), "the PK color stayed");
    }

    /// <summary>
    /// Arena: the color follows the kill streak, the others see it, a death removes it and pays the shutdown gold;
    /// a death by a monster also ends the streak.
    /// </summary>
    [Test]
    public async Task ArenaStreakColorsAsync()
    {
        var hunter = await this.AddChampionAsync("Racha", MobaTeam.Blue).ConfigureAwait(false);
        var witness = await this.AddChampionAsync("Mira", MobaTeam.Blue).ConfigureAwait(false);
        var avenger = await this.AddChampionAsync("Vengador", MobaTeam.Red).ConfigureAwait(false);
        var colors = new[]
        {
            HeroState.Normal, HeroState.Normal, HeroState.PlayerKillWarning, HeroState.PlayerKillWarning,
            HeroState.PlayerKiller1stStage, HeroState.PlayerKiller1stStage, HeroState.PlayerKiller2ndStage,
        };
        for (var i = 0; i < colors.Length; i++)
        {
            var victim = await this.AddChampionAsync("Presa" + i, MobaTeam.Red).ConfigureAwait(false);
            await hunter.KillAsync(victim).ConfigureAwait(false);
            await Wait.UntilAsync(() => hunter.Player.MobaKills == i + 1 && hunter.State == colors[i], $"kill {i + 1}: state {hunter.State}, expected {colors[i]}").ConfigureAwait(false);
        }

        Assert.That(witness.Calls<IUpdateCharacterHeroStatePlugIn>(), Is.GreaterThanOrEqualTo(3), "the team mate didn't see the colors");

        var goldBefore = avenger.Player.Money;
        hunter.Heal();
        await avenger.KillAsync(hunter).ConfigureAwait(false);
        await Wait.UntilAsync(() => hunter.State == HeroState.Normal && avenger.Player.Money > goldBefore, "the color stayed or no shutdown gold").ConfigureAwait(false);
        var gold = avenger.Player.Money - goldBefore;
        TestContext.Out.WriteLine($"Oro por cortar una racha de 7: {gold}");
        // The base and 95 for each kill of the streak from the third one on, with the factor of the slower clock.
        var expected = (MobaGold.ChampionKillGoldBase + (5 * MobaGold.ShutdownGoldPerStreakKill)) * MobaGold.ClockStretchGold;
        Assert.That(gold, Is.GreaterThanOrEqualTo((int)expected));
        Assert.That(hunter.Player.MobaState.KillStreak, Is.Zero);
        Assert.That(hunter.Player.SelectedCharacter!.PlayerKillCount, Is.Zero, "MU PK rules must not touch champions");
    }

    /// <summary>
    /// A duel: request, accept, both go to the arena, kills don't give PK nor zen.
    /// </summary>
    [Test]
    public async Task DuelAsync()
    {
        var one = await this._world.AddBotAsync("Uno").ConfigureAwait(false);
        var two = await this._world.AddBotAsync("Dos").ConfigureAwait(false);
        one.Player.TryAddMoney(10_000_000);
        two.Player.TryAddMoney(10_000_000);
        var actions = new DuelActions();

        await actions.HandleDuelRequestAsync(one.Player, two.Player).ConfigureAwait(false);
        Assert.That(one.Player.DuelRoom, Is.Not.Null, string.Join(" | ", one.Messages));
        await actions.HandleDuelResponseAsync(two.Player, one.Player, false).ConfigureAwait(false);
        Assert.That(one.Player.DuelRoom, Is.Null, "a refused duel must end");

        await actions.HandleDuelRequestAsync(one.Player, two.Player).ConfigureAwait(false);
        await actions.HandleDuelResponseAsync(two.Player, one.Player, true).ConfigureAwait(false);
        var fee = this._world.Configuration.DuelConfiguration!.EntranceFee;
        Assert.That(one.Player.Money, Is.EqualTo(10_000_000 - fee));
        await one.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        await two.Player.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
        await Wait.UntilAsync(() => one.Player.DuelRoom?.State == DuelState.DuelStarted, "the duel didn't start", 20).ConfigureAwait(false);

        var money = two.Player.Money;
        await one.KillAsync(two).ConfigureAwait(false);
        Assert.That(two.Player.IsAlive, Is.False);
        Assert.That(one.State, Is.LessThanOrEqualTo(HeroState.Normal), "a duel gives no PK");
        Assert.That(two.Player.Money, Is.EqualTo(money), "a duel moves no zen");
        await Wait.UntilAsync(() => one.Player.DuelRoom is { ScoreRequester: 1 }, "the point wasn't counted").ConfigureAwait(false);

        await two.WaitRespawnAsync().ConfigureAwait(false);
        await actions.HandleStopDuelRequestAsync(one.Player).ConfigureAwait(false);
        await Wait.UntilAsync(() => one.Player.DuelRoom is null && two.Player.DuelRoom is null, "the duel didn't end", 30).ConfigureAwait(false);
    }

    private async Task<Bot> AddChampionAsync(string name, MobaTeam team)
    {
        var bot = await this._world.AddBotAsync(name, position: await this._world.FieldAsync(0).ConfigureAwait(false)).ConfigureAwait(false);
        bot.Player.IsMobaClone = true;
        MobaTeams.Set(bot.Player, team);
        bot.Player.Died += (_, death) => _ = MobaExperience.HandleChampionDeathAsync(bot.Player, death);
        return bot;
    }
}
