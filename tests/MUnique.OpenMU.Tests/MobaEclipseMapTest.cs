// <copyright file="MobaEclipseMapTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Checks the geometry of the new MOBA arena.
/// </summary>
[TestFixture]
public class MobaEclipseMapTest
{
    /// <summary>Every turret, inhibitor, camp, fountain, totem, lane point and shop is on walkable ground.</summary>
    [Test]
    public void EverythingStandsOnWalkableGround()
    {
        var points = MobaLayout.Of(201).Towers.Select(t => ((int)t.Position.X, (int)t.Position.Y))
            .Concat(MobaLayout.Of(201).Inhibitors.Select(i => ((int)i.Position.X, (int)i.Position.Y)))
            .Concat(MobaLayout.Of(201).Lanes.SelectMany(l => l.Waypoints).Select(p => ((int)p.X, (int)p.Y)))
            .Concat(MobaJungle.SpotsOf(201).Select(s => (s.X, s.Y)))
            .Concat(MobaFountains.PositionsOf(201).Concat(MobaFountains.TotemPositionsOf(201)).Select(p => ((int)p.X, (int)p.Y)))
            .Concat(new[] { MobaTeam.Blue, MobaTeam.Red }.Select(t => ((int)MobaLayout.Of(201).ShopOf(t).X, (int)MobaLayout.Of(201).ShopOf(t).Y)));

        Assert.That(points.Where(p => !MobaLayout.Of(201).IsWalkable(p.Item1, p.Item2)), Is.Empty);
    }

    /// <summary>Each team has three turrets per lane, mirrored, and both nexuses are connected to every camp.</summary>
    [Test]
    public void TeamsAreMirroredAndConnected()
    {
        Assert.That(MobaLayout.Of(201).Towers.Count, Is.EqualTo(18));
        Assert.That(MobaJungle.SpotsOf(201).Count, Is.EqualTo(16));
        foreach (var tower in MobaLayout.Of(201).Towers.Where(t => t.Team == MobaTeam.Blue))
        {
            Assert.That(MobaLayout.Of(201).Towers.Any(o => o.Team == MobaTeam.Red && o.Lane == tower.Lane && o.Tier == tower.Tier && o.Position.X == tower.Position.X && o.Position.Y == 255 - tower.Position.Y), Is.True);
        }

        var seen = new HashSet<(int, int)>();
        var open = new Queue<(int X, int Y)>();
        var start = MobaLayout.Of(201).NexusOf(MobaTeam.Blue);
        open.Enqueue((start.X, start.Y));
        seen.Add((start.X, start.Y));
        while (open.Count > 0)
        {
            var (x, y) = open.Dequeue();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (MobaLayout.Of(201).IsWalkable(x + dx, y + dy) && seen.Add((x + dx, y + dy)))
                {
                    open.Enqueue((x + dx, y + dy));
                }
            }
        }

        var red = MobaLayout.Of(201).NexusOf(MobaTeam.Red);
        Assert.That(seen, Does.Contain(((int)red.X, (int)red.Y)));
        Assert.That(MobaJungle.SpotsOf(201).Where(s => !seen.Contains((s.X, s.Y))), Is.Empty);
    }
}
