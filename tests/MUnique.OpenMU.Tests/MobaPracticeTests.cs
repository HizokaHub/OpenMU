// <copyright file="MobaPracticeTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the description of the blows of a practice fight (<see cref="MobaPractice"/>).
/// </summary>
[TestFixture]
public class MobaPracticeTests
{
    /// <summary>A player who weaves: every skill with a next blow is followed by a basic attack.</summary>
    [Test]
    public void DescribesWeaving()
    {
        var pattern = MobaPractice.Describe(new[] { Skill(0.0, 38), Basic(0.5), Skill(1.0, 41), Basic(1.5) });

        Assert.That(pattern.Blows, Is.EqualTo(4));
        Assert.That(pattern.Basics, Is.EqualTo(2));
        Assert.That(pattern.SkillThenBasic, Is.EqualTo(2));
        Assert.That(pattern.SkillThenAny, Is.EqualTo(2));
        Assert.That(pattern.MedianGapSeconds, Is.EqualTo(0.5).Within(0.0001));
        Assert.That(pattern.Sequence, Is.EqualTo("38 B 41 B"));
    }

    /// <summary>A player who only repeats skills; the last blow has no next one.</summary>
    [Test]
    public void DescribesSkillSpam()
    {
        var pattern = MobaPractice.Describe(new[] { Skill(0.0, 38), Skill(0.4, 38), Skill(1.0, 38) });

        Assert.That(pattern.Basics, Is.Zero);
        Assert.That(pattern.SkillThenBasic, Is.Zero);
        Assert.That(pattern.SkillThenAny, Is.EqualTo(2));
        Assert.That(pattern.MedianGapSeconds, Is.EqualTo(0.5).Within(0.0001));
    }

    /// <summary>A fight without blows gives zeros.</summary>
    [Test]
    public void DescribesNothing()
    {
        var pattern = MobaPractice.Describe(Array.Empty<MobaPractice.Blow>());

        Assert.That(pattern.Blows, Is.Zero);
        Assert.That(pattern.MedianGapSeconds, Is.Zero);
        Assert.That(pattern.Sequence, Is.Empty);
    }

    /// <summary>The key configuration puts the skills on the keys 1, 2..., the potions on Q and W and leaves E and R empty.</summary>
    [Test]
    public void BuildsTheKeyConfiguration()
    {
        var configuration = MobaPractice.BuildKeyConfiguration(new short[] { 38, 261 }, (3, 9), (6, 8));

        Assert.That(configuration, Has.Length.EqualTo(30));
        Assert.That(configuration.Take(2), Is.EqualTo(new byte[] { 0xFF, 0xFF }));   // key 0
        Assert.That(configuration.Skip(2).Take(4), Is.EqualTo(new byte[] { 0, 38, 1, 5 }));   // keys 1 and 2: 261 = 1 * 256 + 5
        Assert.That(configuration.Skip(6).Take(14), Is.All.EqualTo((byte)0xFF));
        Assert.That(configuration.Skip(20).Take(6), Is.EqualTo(new byte[] { 0x01, 3, 6, 0xFF, 0, 0xFF }));
        Assert.That(configuration.Skip(26), Is.EqualTo(new byte[] { 0, 0, 8, 9 }));
    }

    private static MobaPractice.Blow Skill(double at, short number) => new(at, MobaPractice.ActionKind.Skill, number);

    private static MobaPractice.Blow Basic(double at) => new(at, MobaPractice.ActionKind.Basic, 0);
}
