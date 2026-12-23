// <copyright file="MuNormalHellMaineTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// Tests for the room of Hell Maine, the fruit of the boss and the horn of the quest.
/// </summary>
[TestFixture]
public class MuNormalHellMaineTest
{
    /// <summary>
    /// He charges at the farthest fighter in range, and the line reaches from him to that place.
    /// </summary>
    [Test]
    public void ChargesAtTheFarthestInRange()
    {
        var boss = new Point(100, 100);
        Assert.That(MuNormalHellMaineRoom.GetChargeTarget(boss, [new(103, 100), new(100, 110), new(140, 100)]), Is.EqualTo(new Point(100, 110)));
        Assert.That(MuNormalHellMaineRoom.GetChargeTarget(boss, [boss, new(140, 100)]), Is.Null);

        var now = DateTime.UtcNow;
        var line = new MuNormalBurstLines();
        line.MarkPath(boss, new Point(104, 102), now);
        Assert.That(line.TryHit(now), Is.Null);
        var hit = line.TryHit(now + MuNormalBurstLines.Warning)!;
        Assert.That(hit, Has.Count.EqualTo(MuNormalBurstLines.MinimumPathLength));
        Assert.That(hit, Does.Contain(new Point(108, 104)));
        Assert.That(hit, Does.Contain(new Point(104, 102)));
        Assert.That(hit, Does.Not.Contain(boss));
    }

    /// <summary>
    /// A fruit gives 200 points, up to 10,000 for a character and never past the maximum of the stat.
    /// </summary>
    [Test]
    public void FruitPoints()
    {
        Assert.That(MuNormalBossFruit.GetPoints(0, 1000), Is.EqualTo(200));
        Assert.That(MuNormalBossFruit.GetPoints(9900, 1000), Is.EqualTo(100));
        Assert.That(MuNormalBossFruit.GetPoints(10000, 1000), Is.EqualTo(0));
        Assert.That(MuNormalBossFruit.GetPoints(0, 30), Is.EqualTo(30));
    }

    /// <summary>
    /// The fifth boss of the order is Hell Maine, and his common versions are gone from the maps.
    /// </summary>
    [Test]
    public void HellMaineIsProgrammed()
    {
        Assert.That(MuNormalBossSchedule.IsProgrammed(MuNormalHellMaineRoom.Order), Is.True);
        var hellMaine = new Mock<MonsterDefinition>();
        hellMaine.SetupAllProperties();
        hellMaine.Object.Number = MuNormalHellMaineRoom.Monster;
        Assert.That(MuNormalBosses.IsReplacedByRoom(hellMaine.Object), Is.True);
    }

    /// <summary>
    /// The quest for the 3rd class needs the horn until the character has it.
    /// </summary>
    [Test]
    public async Task QuestNeedsTheHornAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var quest = configuration.Monsters.SelectMany(m => m.Quests).First(q => q.Name == "Evidence of Strength");

        var missing = MuNormalQuestBosses.GetMissingItem([quest], MuNormalHellMaineRoom.Monster, _ => false);
        Assert.That(missing?.Item, Is.Not.Null);
        var feather = MuNormalQuestBosses.GetMissingItem([quest], MuNormalDarkPhoenixRoom.Monster, _ => false);
        Assert.That(feather?.Item, Is.Not.Null.And.Not.EqualTo(missing!.Item));
        Assert.That(MuNormalQuestBosses.GetMissingItem([quest], MuNormalHellMaineRoom.Monster, item => item == missing!.Item), Is.Null);
        Assert.That(MuNormalQuestBosses.GetMissingItem([], MuNormalHellMaineRoom.Monster, _ => false), Is.Null);
    }
}
