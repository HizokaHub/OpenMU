// <copyright file="MobaEclipseMapTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Checks the geometry of the new MOBA arena. Runs only with <c>MOBA_MAPA=eclipse</c>, as the map is chosen once per process.
/// </summary>
[TestFixture]
public class MobaEclipseMapTest
{
    /// <summary>Ignores the fixture on the current arena.</summary>
    [SetUp]
    public void RequireEclipse()
    {
        if (!MobaMapVariant.IsEclipse)
        {
            Assert.Ignore("Set MOBA_MAPA=eclipse to check the new arena.");
        }
    }

    /// <summary>Every turret, inhibitor, camp, fountain, totem, lane point and shop is on walkable ground.</summary>
    [Test]
    public void EverythingStandsOnWalkableGround()
    {
        var points = MobaLayout.Towers.Select(t => ((int)t.Position.X, (int)t.Position.Y))
            .Concat(MobaLayout.Inhibitors.Select(i => ((int)i.Position.X, (int)i.Position.Y)))
            .Concat(MobaLayout.Lanes.SelectMany(l => l.Waypoints).Select(p => ((int)p.X, (int)p.Y)))
            .Concat(MobaJungle.Spots.Select(s => (s.X, s.Y)))
            .Concat(MobaFountains.Positions.Concat(MobaFountains.TotemPositions).Select(p => ((int)p.X, (int)p.Y)))
            .Concat(new[] { MobaTeam.Blue, MobaTeam.Red }.Select(t => ((int)MobaLayout.ShopOf(t).X, (int)MobaLayout.ShopOf(t).Y)));

        Assert.That(points.Where(p => !MobaLayout.IsWalkable(p.Item1, p.Item2)), Is.Empty);
    }

    /// <summary>Each team has three turrets per lane, mirrored, and both nexuses are connected to every camp.</summary>
    [Test]
    public void TeamsAreMirroredAndConnected()
    {
        Assert.That(MobaLayout.Towers.Count, Is.EqualTo(18));
        Assert.That(MobaJungle.Spots.Count, Is.EqualTo(16));
        foreach (var tower in MobaLayout.Towers.Where(t => t.Team == MobaTeam.Blue))
        {
            Assert.That(MobaLayout.Towers.Any(o => o.Team == MobaTeam.Red && o.Lane == tower.Lane && o.Tier == tower.Tier && o.Position.X == tower.Position.X && o.Position.Y == 255 - tower.Position.Y), Is.True);
        }

        var seen = new HashSet<(int, int)>();
        var open = new Queue<(int X, int Y)>();
        var start = MobaLayout.NexusOf(MobaTeam.Blue);
        open.Enqueue((start.X, start.Y));
        seen.Add((start.X, start.Y));
        while (open.Count > 0)
        {
            var (x, y) = open.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (MobaLayout.IsWalkable(x + dx, y + dy) && seen.Add((x + dx, y + dy)))
                {
                    open.Enqueue((x + dx, y + dy));
                }
            }
        }

        var red = MobaLayout.NexusOf(MobaTeam.Red);
        Assert.That(seen, Does.Contain(((int)red.X, (int)red.Y)));
        Assert.That(MobaJungle.Spots.Where(s => !seen.Contains((s.X, s.Y))), Is.Empty);
    }
}
