// <copyright file="MobaMap200GeometryTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Guards the geometry of the current arena (map 200): it must stay identical while the new arena (map 201) is added.
/// The expected text is <c>MobaMap200Geometry.txt</c>, taken before that work started. Delete it only to accept a wanted change.
/// </summary>
[TestFixture]
public class MobaMap200GeometryTest
{
    /// <summary>Everything placed on map 200 is where it was.</summary>
    [Test]
    public void GeometryDidNotChange()
    {
        var file = Path.Combine(Path.GetDirectoryName(SourceFile())!, "MobaMap200Geometry.txt");
        var actual = Describe();
        if (!File.Exists(file))
        {
            File.WriteAllText(file, actual);
            Assert.Fail($"The expected geometry did not exist and was written to {file}. Run again.");
        }

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(File.ReadAllText(file).ReplaceLineEndings("\n")));
    }

    private static string SourceFile([CallerFilePath] string path = "") => path;

    private static string Describe()
    {
        var text = new StringBuilder();
        void Line(FormattableString line) => text.Append(line.ToString(CultureInfo.InvariantCulture)).Append('\n');

        foreach (var team in new[] { MobaTeam.Blue, MobaTeam.Red })
        {
            var nexus = MobaLayout.NexusOf(team);
            var shop = MobaLayout.ShopOf(team);
            Line($"{team} nexus {nexus.X},{nexus.Y} shop {shop.X},{shop.Y}");
        }

        foreach (var tower in MobaLayout.Towers)
        {
            Line($"tower {tower.Team} lane {tower.Lane} tier {tower.Tier} {tower.Position.X},{tower.Position.Y}");
        }

        foreach (var inhibitor in MobaLayout.Inhibitors)
        {
            Line($"inhibitor {inhibitor.Team} lane {inhibitor.Lane} {inhibitor.Position.X},{inhibitor.Position.Y}");
        }

        foreach (var lane in MobaLayout.Lanes)
        {
            Line($"lane {lane.Name} {string.Join(' ', lane.Waypoints.Select(p => $"{p.X},{p.Y}"))}");
        }

        foreach (var spot in MobaJungle.Spots)
        {
            var members = MobaJungle.MembersOf(spot).Select(m => $"{m.Kind}/{m.Group}@{m.Slot}");
            Line($"camp {spot.Name} {spot.X},{spot.Y} {string.Join(' ', members)}");
        }

        for (var i = 0; i < MobaFountains.PointCount; i++)
        {
            var (x, y) = MobaFountains.PositionOf(i);
            Line($"point {i} {x},{y} sight {MobaFountains.SightRadiusOf(i)}");
        }

        Line($"golden dragons {MobaGolden.BlueDragonSpot.X},{MobaGolden.BlueDragonSpot.Y} {MobaGolden.RedDragonSpot.X},{MobaGolden.RedDragonSpot.Y}");
        Line($"centre {MobaLaneWalls.CenterX}");

        for (var y = 0; y < 256; y++)
        {
            text.Append("walk ");
            for (var x = 0; x < 256; x++)
            {
                text.Append(MobaLayout.IsWalkable(x, y) ? '.' : '#');
            }

            text.Append('\n');
        }

        return text.ToString();
    }
}
