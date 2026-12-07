// <copyright file="MobaBarrierTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the barrier and the buffs, which go once per cooldown, and what the practice fight of a person records about them.
/// </summary>
[TestFixture]
public class MobaBarrierTests
{
    /// <summary>The shield skill and the buffs open no grace window, so they cannot be recast to get their shield back.</summary>
    /// <param name="skill">The skill number.</param>
    [TestCase((short)210)] // barrier of the shields
    [TestCase((short)16)] // Soul Barrier
    [TestCase((short)18)] // Defense
    [TestCase((short)27)] // Greater Defense
    [TestCase((short)28)] // Greater Damage
    [TestCase((short)234)] // Recovery
    public void TheBarrierAndTheBuffsGoOncePerCooldown(short skill)
    {
        Assert.That(MobaCooldowns.GraceOf(skill), Is.EqualTo(TimeSpan.Zero));
    }

    /// <summary>The attacks keep their window, and so does the Teleport, which is movement.</summary>
    /// <param name="skill">The skill number.</param>
    [TestCase((short)6)] // Teleport
    [TestCase((short)41)] // Twisting Slash
    [TestCase((short)224)] // Requiem, the skill of a Summoner's book
    public void TheAttacksAndTheTeleportKeepTheirWindow(short skill)
    {
        Assert.That(MobaCooldowns.GraceOf(skill), Is.EqualTo(MobaCooldowns.GraceWindow));
    }

    /// <summary>
    /// The attacks of a Blade Knight family champion stay castable for ten seconds after the first cast, up to the cap of casts of the window; the cooldown starts
    /// with the last cast or when the window closes.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheAttacksOfABladeKnightHaveALongWindowWithACapAsync()
    {
        const short Slash = 41;
        Player champion = await PlayerTestHelper.CreatePlayerAsync();
        champion.IsMobaClone = true;
        champion.SelectedCharacter!.CharacterClass!.Number = 7;
        var start = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var cooldown = TimeSpan.FromSeconds(4);
        var casts = MobaCooldowns.CastsPerWindow;

        Assert.That(MobaCooldowns.HasLongWindow(champion, Slash), Is.True);
        Assert.That(MobaCooldowns.RegisterCast(champion, Slash, cooldown, start), Is.EqualTo(MobaCooldowns.KnightWindow));
        for (var cast = 2; cast < casts; cast++)
        {
            var at = start.AddSeconds(cast);
            Assert.That(MobaCooldowns.IsOnCooldown(champion, Slash, at), Is.False, $"cast {cast}");
            Assert.That(MobaCooldowns.RegisterCast(champion, Slash, cooldown, at), Is.Null, $"cast {cast}");
        }

        // the last cast of the window starts the cooldown at once
        var last = start.AddSeconds(casts);
        Assert.That(MobaCooldowns.RegisterCast(champion, Slash, cooldown, last), Is.EqualTo(TimeSpan.Zero));
        Assert.That(MobaCooldowns.IsOnCooldown(champion, Slash, last), Is.True);
        Assert.That(MobaCooldowns.IsOnCooldown(champion, Slash, last + cooldown), Is.False);

        // a new cycle: with a single cast the cooldown starts when the ten seconds are over
        var again = last + cooldown;
        Assert.That(MobaCooldowns.RegisterCast(champion, Slash, cooldown, again), Is.EqualTo(MobaCooldowns.KnightWindow));
        Assert.That(MobaCooldowns.IsOnCooldown(champion, Slash, again + MobaCooldowns.KnightWindow - TimeSpan.FromMilliseconds(1)), Is.False);
        Assert.That(MobaCooldowns.IsOnCooldown(champion, Slash, again + MobaCooldowns.KnightWindow), Is.True);
    }

    /// <summary>The other classes keep the window of three seconds, and the buffs and the barrier of a Blade Knight go once per cooldown.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyTheAttacksOfTheBladeKnightHaveTheLongWindowAsync()
    {
        Player champion = await PlayerTestHelper.CreatePlayerAsync();
        champion.IsMobaClone = true;
        champion.SelectedCharacter!.CharacterClass!.Number = 3;
        var start = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

        Assert.That(MobaCooldowns.HasLongWindow(champion, 39), Is.False);
        Assert.That(MobaCooldowns.RegisterCast(champion, 39, TimeSpan.FromSeconds(5), start), Is.EqualTo(MobaCooldowns.GraceWindow));

        champion.SelectedCharacter!.CharacterClass!.Number = 6;
        Assert.That(MobaCooldowns.HasLongWindow(champion, 18), Is.False);
        Assert.That(MobaCooldowns.HasLongWindow(champion, 210), Is.False);
    }

    /// <summary>The attack of a book raises the barrier once per cooldown of a shield, however often it is cast.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheBarrierOfABookHasItsOwnClockAsync()
    {
        Player champion = await PlayerTestHelper.CreatePlayerAsync();
        champion.IsMobaClone = true;
        var start = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        var cooldown = MobaShieldSkills.CooldownOf(champion) * (1 - MobaCooldowns.ReductionOf(champion, MobaShieldSkills.ShieldSkillNumber));

        Assert.That(MobaCastEffects.TryArmBarrier(champion, 224, start), Is.True);
        Assert.That(MobaCastEffects.TryArmBarrier(champion, 224, start.AddSeconds(0.4)), Is.False);
        Assert.That(MobaCastEffects.TryArmBarrier(champion, 224, start + cooldown - TimeSpan.FromMilliseconds(1)), Is.False);
        Assert.That(MobaCastEffects.TryArmBarrier(champion, 224, start + cooldown), Is.True);

        champion.MobaSkillCooldowns.Clear(); // a new fight
        Assert.That(MobaCastEffects.TryArmBarrier(champion, 224, start + cooldown), Is.True);
    }

    /// <summary>The bar carries the skill of the shield after the buffs; the skill of a book is already among the attacks.</summary>
    [Test]
    public void TheBarCarriesTheBarrier()
    {
        Assert.That(MobaPractice.BarSkills(new short[] { 43, 41 }, new short[] { 18 }, 210), Is.EqualTo(new short[] { 43, 41, 18, 210 }));
        Assert.That(MobaPractice.BarSkills(new short[] { 224, 225 }, new short[] { 217 }, 224), Is.EqualTo(new short[] { 224, 225, 217 }));
        Assert.That(MobaPractice.BarSkills(new short[] { 261 }, new short[] { 266 }, null), Is.EqualTo(new short[] { 261, 266 }));
    }

    /// <summary>A practice is only won when the opponent is who killed: a monster or a tower is nobody's win.</summary>
    [Test]
    public void APracticeIsWonOnlyByTheKiller()
    {
        (bool ByOpponent, string Killer)? byOpponent = (true, "rival");
        (bool ByOpponent, string Killer)? byGolem = (false, "Stone Golem");

        Assert.That(MobaPractice.EndingOf(null, byOpponent, false), Is.EqualTo("ganó la persona"));
        Assert.That(MobaPractice.EndingOf(byOpponent, null, false), Is.EqualTo("ganó el bot"));
        Assert.That(MobaPractice.EndingOf(null, byGolem, false), Is.EqualTo("al rival lo mató Stone Golem"));
        Assert.That(MobaPractice.EndingOf(byGolem, null, false), Is.EqualTo("a la persona la mató Stone Golem"));
        Assert.That(MobaPractice.EndingOf(byGolem, byOpponent, false), Is.EqualTo("murieron los dos"));
        Assert.That(MobaPractice.EndingOf(null, null, true), Is.EqualTo("cortada"));
        Assert.That(MobaPractice.EndingOf(null, null, false), Is.EqualTo("sin muertes"));
    }

    /// <summary>The burn and the share of the maximum life arrive marked as poison: they are not basic attacks.</summary>
    [Test]
    public void TheDamageWhichIsNotABlowIsCountedApart()
    {
        Assert.That(MobaPractice.SourceOf(false, DamageAttributes.Undefined), Is.EqualTo(MobaPractice.DamageSource.Basic));
        Assert.That(MobaPractice.SourceOf(true, DamageAttributes.Critical), Is.EqualTo(MobaPractice.DamageSource.Skill));
        Assert.That(MobaPractice.SourceOf(false, DamageAttributes.Poison), Is.EqualTo(MobaPractice.DamageSource.Other));
    }
}
