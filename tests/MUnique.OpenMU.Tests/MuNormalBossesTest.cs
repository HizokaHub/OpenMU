// <copyright file="MuNormalBossesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for what counts as a boss in the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalBossesTest
{
    /// <summary>
    /// The ten designed bosses are bosses, even the ones which respawn within seconds; so is everything with a very long respawn.
    /// </summary>
    /// <param name="number">The number of the monster.</param>
    /// <param name="respawnSeconds">The respawn delay in seconds.</param>
    /// <param name="expected">Whether it's a boss.</param>
    [TestCase(25, 50, true)]
    [TestCase(38, 150, true)]
    [TestCase(77, 15, true)]
    [TestCase(459, 10, true)]
    [TestCase(161, 10800, true)]
    [TestCase(35, 10, false)]
    [TestCase(549, 300, false)]
    public void RecognizesBosses(short number, int respawnSeconds, bool expected)
    {
        var monster = new Mock<MonsterDefinition>();
        monster.SetupAllProperties();
        monster.Object.Number = number;
        monster.Object.RespawnDelay = TimeSpan.FromSeconds(respawnSeconds);
        Assert.That(MuNormalBosses.IsBoss(monster.Object), Is.EqualTo(expected));
    }
}
