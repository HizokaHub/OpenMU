// <copyright file="MobaAreaTargetsTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Reflection;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Whom the area skill of a champion hits (<see cref="MobaAreaTargets"/>).
/// </summary>
[TestFixture]
public class MobaAreaTargetsTests
{
    /// <summary>An area hits the enemy champions inside it, and never the caster or an ally.</summary>
    [Test]
    public async Task HitsEnemyChampionsAndNeverAllies()
    {
        var caster = await ChampionAsync(MobaTeam.Blue, 100, 100);
        var enemy = await ChampionAsync(MobaTeam.Red, 102, 100);
        var ally = await ChampionAsync(MobaTeam.Blue, 103, 100);

        Assert.That(MobaAreaTargets.CanHit(caster, enemy), Is.True);
        Assert.That(MobaAreaTargets.CanHit(caster, ally), Is.False);
        Assert.That(MobaAreaTargets.CanHit(caster, caster), Is.False);
        Assert.That(MobaAreaTargets.CanHitAimed(caster, enemy), Is.True);
        Assert.That(MobaAreaTargets.CanHitAimed(caster, ally), Is.False);
        Assert.That(MobaAreaTargets.CanHitAimed(caster, caster), Is.False, "a targeted skill without a target is sent aimed at oneself");
    }

    /// <summary>The aimed champion takes the whole damage; without one, the champion nearest to the aim does. The others take their share.</summary>
    [Test]
    public async Task TheAimedOrNearestChampionTakesTheWholeDamage()
    {
        var near = await ChampionAsync(MobaTeam.Red, 101, 100);
        var far = await ChampionAsync(MobaTeam.Red, 104, 100);
        var targets = new List<IAttackable> { far, near };
        var aim = new Point(100, 100);

        Assert.That(MobaAreaTargets.PrimaryChampionOf(targets, null, aim), Is.SameAs(near));
        Assert.That(MobaAreaTargets.PrimaryChampionOf(targets, far, aim), Is.SameAs(far));
        Assert.That(MobaAreaTargets.PrimaryChampionOf(new List<IAttackable>(), far, aim), Is.Null);

        Assert.That(MobaAreaTargets.ShareOf(near, near), Is.EqualTo(1.0));
        Assert.That(MobaAreaTargets.ShareOf(far, near), Is.EqualTo(MobaAreaTargets.SecondaryChampionShare));
        Assert.That(MobaAreaTargets.ShareOf(far, null), Is.EqualTo(1.0));
    }

    /// <summary>The share of the target being hit is restored afterwards.</summary>
    [Test]
    public void TheShareIsRestored()
    {
        Assert.That(MobaAreaTargets.CurrentShare, Is.EqualTo(1.0));
        using (MobaAreaTargets.UseShare(MobaAreaTargets.SecondaryChampionShare))
        {
            Assert.That(MobaAreaTargets.CurrentShare, Is.EqualTo(MobaAreaTargets.SecondaryChampionShare));
        }

        Assert.That(MobaAreaTargets.CurrentShare, Is.EqualTo(1.0));
    }

    /// <summary>The spins and the cones start at the champion; what falls from above lands where the champion aims.</summary>
    /// <param name="number">The skill number.</param>
    /// <param name="startsAtCaster">Whether its area starts at the champion.</param>
    [TestCase(41, true)]    // Twisting Slash
    [TestCase(42, true)]    // Rageful Blow
    [TestCase(9, true)]     // Evil Spirit
    [TestCase(14, true)]    // Inferno
    [TestCase(62, true)]    // Earthshake
    [TestCase(38, false)]   // Decay
    [TestCase(39, false)]   // Ice Storm
    [TestCase(223, false)]  // Explosion
    public void WhereTheAreaStarts(short number, bool startsAtCaster)
    {
        var skill = new MUnique.OpenMU.Persistence.BasicModel.Skill { Number = number };

        Assert.That(MobaAreaTargets.StartsAtCaster(skill), Is.EqualTo(startsAtCaster));
    }

    /// <summary>
    /// Through the targets the area attack itself looks for: without anything under the cursor, a spin hits the enemy champions around the caster
    /// wherever the cursor is, and what falls from above hits the ones around the aim. Allies are left out, and so is who is out of reach.
    /// </summary>
    [Test]
    public async Task TheAreaAttackFindsEnemyChampionsWithoutAnAimedTarget()
    {
        var context = GameContextTestHelper.CreateGameContext();
        var map = (await context.CreateInstanceMapAsync(0))!;
        var caster = await OnMapAsync(context, map, MobaTeam.Blue, 100, 100);
        var beside = await OnMapAsync(context, map, MobaTeam.Red, 101, 100);
        await OnMapAsync(context, map, MobaTeam.Blue, 99, 100);
        var ahead = await OnMapAsync(context, map, MobaTeam.Red, 107, 100);
        await OnMapAsync(context, map, MobaTeam.Red, 120, 100);

        var spin = new MUnique.OpenMU.Persistence.BasicModel.Skill { Number = 41, SkillType = SkillType.AreaSkillAutomaticHits, Range = 2 };
        var fallingFromAbove = new MUnique.OpenMU.Persistence.BasicModel.Skill { Number = 38, SkillType = SkillType.AreaSkillAutomaticHits, Range = 6 };

        Assert.That(TargetsOf(caster, new Point(107, 100), spin), Is.EquivalentTo(new[] { beside }));
        Assert.That(TargetsOf(caster, new Point(107, 100), fallingFromAbove), Is.EquivalentTo(new[] { beside, ahead }));
        Assert.That(TargetsOf(caster, new Point(120, 100), fallingFromAbove), Is.Empty, "aiming far away does not reach past the range of the skill");
    }

    private static List<IAttackable> TargetsOf(Player caster, Point aim, Skill skill)
    {
        var search = typeof(AreaSkillAttackAction).GetMethod("GetTargets", BindingFlags.NonPublic | BindingFlags.Static)!;
        return ((IEnumerable<IAttackable>)search.Invoke(null, new object[] { caster, aim, skill, (byte)0, (ushort)0xFFFF })!).ToList();
    }

    private static async Task<Player> OnMapAsync(IGameContext context, GameMap map, MobaTeam team, byte x, byte y)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(context);
        player.IsMobaClone = true;
        player.CurrentMap = map;
        player.IsAlive = true;
        player.Position = new Point(x, y);
        MobaTeams.Set(player, team);
        await map.AddAsync(player);
        return player;
    }

    private static async Task<Player> ChampionAsync(MobaTeam team, byte x, byte y)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync();
        player.IsMobaClone = true;
        player.Position = new Point(x, y);
        MobaTeams.Set(player, team);
        return player;
    }
}
