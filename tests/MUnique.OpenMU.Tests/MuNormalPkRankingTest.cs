// <copyright file="MuNormalPkRankingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>The ranking of kills of players in the room of a boss.</summary>
[TestFixture]
public class MuNormalPkRankingTest
{
    /// <summary>The one with most kills is first, each boss has its own table.</summary>
    [Test]
    public void RankingIsPerBossAndOrderedByKills()
    {
        var vault = new MuNormalBossVault(null);
        vault.AddPkKill(8, "Ana");
        vault.AddPkKill(8, "Beto");
        vault.AddPkKill(8, "Beto");
        vault.AddPkKill(3, "Carla");

        var ranking = vault.GetPkRanking(8, 10);

        Assert.That(ranking, Has.Count.EqualTo(2));
        Assert.That(ranking[0], Is.EqualTo(("Beto", 2)));
        Assert.That(ranking[1], Is.EqualTo(("Ana", 1)));
        Assert.That(vault.GetPkRanking(3, 10).Single().Character, Is.EqualTo("Carla"));
    }

    /// <summary>The ranking shows only as many places as asked.</summary>
    [Test]
    public void RankingKeepsOnlyTheBest()
    {
        var vault = new MuNormalBossVault(null);
        foreach (var name in new[] { "a", "b", "c" })
        {
            vault.AddPkKill(8, name);
        }

        Assert.That(vault.GetPkRanking(8, 2), Has.Count.EqualTo(2));
    }
}
