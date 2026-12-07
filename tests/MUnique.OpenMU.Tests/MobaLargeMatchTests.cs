// <copyright file="MobaLargeMatchTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// What large matches need: the shared picture of the map (<see cref="MobaMapSnapshot"/>) and the summary log (<see cref="MobaLog"/>).
/// </summary>
[TestFixture]
public class MobaLargeMatchTests
{
    /// <summary>In automatic mode a match is detailed up to 12 champions; the command forces either way; a duel is always detailed.</summary>
    /// <param name="mode">The mode.</param>
    /// <param name="champions">The champions in the match.</param>
    /// <param name="duel">Whether a duelist is involved.</param>
    /// <param name="detailed">The expected answer.</param>
    [TestCase("Auto", 10, false, true)]
    [TestCase("Auto", 12, false, true)]
    [TestCase("Auto", 13, false, false)]
    [TestCase("Auto", 100, false, false)]
    [TestCase("Auto", 100, true, true)]
    [TestCase("Full", 100, false, true)]
    [TestCase("Summary", 2, false, false)]
    [TestCase("Summary", 2, true, true)]
    public void WhenTheDetailIsWritten(string mode, int champions, bool duel, bool detailed)
    {
        Assert.That(MobaLog.IsDetailed(Enum.Parse<MobaLogMode>(mode), champions, duel), Is.EqualTo(detailed));
    }

    /// <summary>The picture holds the champions of the map, is shared until it gets old, and is renewed afterwards.</summary>
    [Test]
    public async Task ThePictureOfTheMapIsSharedAndRenewed()
    {
        var context = GameContextTestHelper.CreateGameContext();
        var map = (await context.CreateInstanceMapAsync(0))!;
        var first = await OnMapAsync(context, map, 100, 100);

        var picture = MobaMapSnapshot.Champions(map);
        Assert.That(picture, Is.EquivalentTo(new[] { first }));
        Assert.That(MobaMapSnapshot.MatchChampions(map), Is.EqualTo(1));
        Assert.That(MobaMapSnapshot.Structures(map), Is.Empty);

        var second = await OnMapAsync(context, map, 20, 200);
        await Task.Delay((int)MobaMapSnapshot.MaxAgeMs + 100);

        Assert.That(MobaMapSnapshot.Champions(map), Is.EquivalentTo(new[] { first, second }));
        Assert.That(MobaMapSnapshot.MatchChampions(map), Is.EqualTo(2));
        Assert.That(picture, Has.Count.EqualTo(1), "an old picture is not changed under its reader");

        MobaMapSnapshot.Forget(map);
        Assert.That(MobaMapSnapshot.Champions(map), Has.Count.EqualTo(2));
    }

    private static async Task<Player> OnMapAsync(IGameContext context, GameMap map, byte x, byte y)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(context);
        player.IsMobaClone = true;
        player.CurrentMap = map;
        player.IsAlive = true;
        player.Position = new Point(x, y);
        await map.AddAsync(player);
        return player;
    }
}
