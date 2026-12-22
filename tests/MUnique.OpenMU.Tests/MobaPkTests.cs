// <copyright file="MobaPkTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests for the PK of the arena and the streak behind it.
/// </summary>
[TestFixture]
public class MobaPkTests
{
    /// <summary>
    /// The name changes with the streak.
    /// </summary>
    [TestCase(0, HeroState.Normal)]
    [TestCase(2, HeroState.Normal)]
    [TestCase(3, HeroState.PlayerKillWarning)]
    [TestCase(5, HeroState.PlayerKiller1stStage)]
    [TestCase(7, HeroState.PlayerKiller2ndStage)]
    [TestCase(20, HeroState.PlayerKiller2ndStage)]
    public void StateFollowsTheStreak(int streak, HeroState expected)
    {
        Assert.That(MobaPk.StateFor(streak), Is.EqualTo(expected));
    }

    /// <summary>
    /// A death ends the streak and the color, and still tells how long the streak was: the shutdown gold depends on it.
    /// </summary>
    [Test]
    public async Task DeathEndsTheStreakAsync()
    {
        var champion = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        champion.IsMobaClone = true;
        champion.MobaState.KillStreak = 5;
        await MobaPk.ApplyAsync(champion).ConfigureAwait(false);
        Assert.That(champion.SelectedCharacter!.State, Is.EqualTo(HeroState.PlayerKiller1stStage));

        var before = MobaGold.ResetStreak(champion);
        await MobaPk.ApplyAsync(champion).ConfigureAwait(false);

        Assert.That(before, Is.EqualTo(5));
        Assert.That(champion.SelectedCharacter.State, Is.EqualTo(HeroState.Normal));
    }
}
