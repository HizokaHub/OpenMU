// <copyright file="MuNormalIceRingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests for the marks on the ground of the ice ring of the Ice Queen.
/// </summary>
[TestFixture]
public class MuNormalIceRingTest
{
    private const int MaximumMarksInAPacket = 62;

    private static readonly Point Center = new(60, 190);

    /// <summary>
    /// The marks cover exactly the tiles which hit, and they fit in one packet.
    /// </summary>
    /// <param name="isNear">Whether it's the near ring.</param>
    [TestCase(true)]
    [TestCase(false)]
    public void MarksCoverExactlyTheTilesWhichHit(bool isNear)
    {
        var marks = MuNormalIceRing.Show(Center, isNear, false);
        Assert.That(marks.Count, Is.InRange(1, MaximumMarksInAPacket));

        var marked = new HashSet<Point>();
        foreach (var mark in marks)
        {
            for (var x = mark.X - mark.Radius; x <= mark.X + mark.Radius; x++)
            {
                for (var y = mark.Y - mark.Radius; y <= mark.Y + mark.Radius; y++)
                {
                    Assert.That(marked.Add(new Point((byte)x, (byte)y)), Is.True, "a tile is marked twice");
                }
            }
        }

        for (var x = Center.X - 10; x <= Center.X + 10; x++)
        {
            for (var y = Center.Y - 10; y <= Center.Y + 10; y++)
            {
                var distance = new Point((byte)x, (byte)y).EuclideanDistanceTo(Center);
                Assert.That(marked.Contains(new Point((byte)x, (byte)y)), Is.EqualTo(MuNormalIceRing.IsHit(distance, isNear)), $"tile {x},{y}");
            }
        }
    }

    /// <summary>
    /// The announcement is blue and does not burn; the hit does. The Queen's own tile is never in the far ring.
    /// </summary>
    [Test]
    public void AnnouncementIsBlueAndHitBurns()
    {
        Assert.That(MuNormalIceRing.Show(Center, true, false).All(m => !m.IsBurning && m.IsWater), Is.True);
        Assert.That(MuNormalIceRing.Show(Center, true, true).All(m => m.IsBurning && m.IsWater), Is.True);
        Assert.That(MuNormalIceRing.IsHit(0, false), Is.False);
        Assert.That(MuNormalIceRing.IsHit(0, true), Is.True);
        Assert.That(MuNormalIceRing.IsHit(8, false), Is.False);
    }

    /// <summary>
    /// Near the edge of the map the marks outside it are left out.
    /// </summary>
    [Test]
    public void MarksOutsideTheMapAreLeftOut()
    {
        var marks = MuNormalIceRing.Show(new Point(2, 2), false, false);
        Assert.That(marks, Is.Not.Empty);
        Assert.That(marks.Count, Is.LessThan(MuNormalIceRing.Show(Center, false, false).Count));
    }
}
