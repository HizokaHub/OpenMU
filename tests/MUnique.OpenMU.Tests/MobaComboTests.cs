// <copyright file="MobaComboTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests the combo of the champions of the MOBA, which tolerates the repeats of a held attack button, against the one of the normal game.
/// </summary>
[TestFixture]
public class MobaComboTests
{
    private readonly Skill _starter = new Skill();

    private readonly Skill _second = new Skill();

    private readonly Skill _third = new Skill();

    private DateTime _now;

    /// <summary>Repeating the skill of the current step does not break the combo of a champion.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepeatsDoNotBreakTheComboOfAChampionAsync()
    {
        var combo = this.CreateCombo(tolerant: true);
        foreach (var skill in new[] { this._starter, this._starter, this._starter, this._second, this._second })
        {
            Assert.That(await this.CastAsync(combo, skill, 0.4).ConfigureAwait(false), Is.False);
        }

        Assert.That(await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false), Is.True);
    }

    /// <summary>Outside of the MOBA a repeat still breaks the combo.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ARepeatBreaksTheComboOfTheNormalGameAsync()
    {
        var combo = this.CreateCombo(tolerant: false);
        await this.CastAsync(combo, this._starter, 0.4).ConfigureAwait(false);
        await this.CastAsync(combo, this._starter, 0.4).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 0.4).ConfigureAwait(false);

        Assert.That(await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false), Is.False);
    }

    /// <summary>A champion has the whole time for each new step; the normal game has it for the whole combo.</summary>
    /// <param name="tolerant">Whether it is the combo of a champion.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheTimeCountsPerStepOnlyForAChampionAsync(bool tolerant)
    {
        var combo = this.CreateCombo(tolerant);
        await this.CastAsync(combo, this._starter, 0).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 2.5).ConfigureAwait(false);

        Assert.That(await this.CastAsync(combo, this._third, 2.5).ConfigureAwait(false), Is.EqualTo(tolerant));
    }

    /// <summary>Repeats do not buy more time for the next step.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ARepeatDoesNotExtendTheTimeAsync()
    {
        var combo = this.CreateCombo(tolerant: true);
        await this.CastAsync(combo, this._starter, 0).ConfigureAwait(false);
        await this.CastAsync(combo, this._starter, 2).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 2).ConfigureAwait(false);

        Assert.That(await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false), Is.False);
    }

    /// <summary>The repeats of the last skill after a combo do not complete another one.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheRepeatsAfterAComboDoNotCompleteAnotherAsync()
    {
        var combo = this.CreateCombo(tolerant: true);
        await this.CastAsync(combo, this._starter, 0).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 0.4).ConfigureAwait(false);
        await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false);

        Assert.That(await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false), Is.False);
    }

    /// <summary>Going back to the first step in the middle of a combo starts a new one for a champion; in the normal game it only breaks it.</summary>
    /// <param name="tolerant">Whether it is the combo of a champion.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheStarterInTheMiddleRestartsTheComboOfAChampionAsync(bool tolerant)
    {
        var combo = this.CreateCombo(tolerant);
        await this.CastAsync(combo, this._starter, 0).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 0.4).ConfigureAwait(false);
        await this.CastAsync(combo, this._starter, 0.4).ConfigureAwait(false);
        await this.CastAsync(combo, this._second, 0.4).ConfigureAwait(false);

        Assert.That(await this.CastAsync(combo, this._third, 0.4).ConfigureAwait(false), Is.EqualTo(tolerant));
    }

    /// <summary>Only the Cyclone of a champion leaves its target in place; the other skills which move it still do.</summary>
    /// <param name="isChampion">Whether a champion casts it.</param>
    /// <param name="skill">The skill number.</param>
    /// <param name="stays">Whether the target stays.</param>
    [TestCase(true, (short)22, true)] // Cyclone
    [TestCase(false, (short)22, false)] // Cyclone of the normal game
    [TestCase(true, (short)23, false)] // Slash
    public void OnlyTheCycloneOfAChampionLeavesTheTargetInPlace(bool isChampion, short skill, bool stays)
    {
        Assert.That(MobaSkills.KeepsTargetInPlace(isChampion, skill), Is.EqualTo(stays));
    }

    /// <summary>With the rush, the rush opens the combo in place of the Cyclone and the Cyclone no longer does.</summary>
    [Test]
    public void TheRushTakesThePlaceOfTheCyclone()
    {
        var rush = new Skill { Number = MobaRush.SkillNumber };
        var cyclone = new Skill { Number = MobaRush.ReplacedComboSkill };
        var other = new Skill { Number = 43 };
        Skill? Find(short number) => number == rush.Number ? rush : number == cyclone.Number ? cyclone : null;

        Assert.That(MobaRush.ComboStandIn(true, rush, Find), Is.SameAs(cyclone));
        Assert.That(MobaRush.ComboStandIn(true, cyclone, Find), Is.SameAs(rush));
        Assert.That(MobaRush.ComboStandIn(true, other, Find), Is.SameAs(other));
        Assert.That(MobaRush.ComboStandIn(false, cyclone, Find), Is.SameAs(cyclone));
        Assert.That(MobaRush.InPlaceOf(true, MobaRush.ReplacedComboSkill), Is.EqualTo(MobaRush.SkillNumber));
        Assert.That(MobaRush.InPlaceOf(false, MobaRush.ReplacedComboSkill), Is.EqualTo(MobaRush.ReplacedComboSkill));
    }

    /// <summary>The rush waits like the Cyclone it replaces; its jump has no wait of its own.</summary>
    /// <param name="rank">The rank.</param>
    [TestCase(1)]
    [TestCase(5)]
    public void TheRushWaitsLikeTheCyclone(int rank)
    {
        Assert.That(MobaCooldowns.SecondsOf(MobaRush.SkillNumber, rank), Is.EqualTo(MobaCooldowns.SecondsOf(MobaRush.ReplacedComboSkill, rank)));
        Assert.That(MobaCooldowns.GraceOf(MobaRush.SkillNumber), Is.EqualTo(MobaCooldowns.GraceWindow));
    }

    /// <summary>Five casts of an attack of the Blade Knight family take five seconds, and Rageful Blow keeps the time of its own pose.</summary>
    [Test]
    public void FiveCastsTakeFiveSeconds()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MobaCastPace.CastSeconds * MobaCooldowns.UsesPerCycle, Is.EqualTo(5.0));
            Assert.That(MobaCastPace.RagefulBlowSeconds, Is.GreaterThan(MobaCastPace.CastSeconds));
            Assert.That(MobaCastPace.RagefulBlowSeconds * MobaCooldowns.UsesPerCycle, Is.LessThan(MobaCooldowns.UsesWindow.TotalSeconds));
        });
    }

    /// <summary>Swell Life gives a fifth of the life at rank 1 and two fifths at rank 5; Increase Health keeps its own share.</summary>
    /// <param name="rank">The rank.</param>
    /// <param name="swell">The share of Swell Life.</param>
    /// <param name="increase">The share of Increase Health.</param>
    [TestCase(0, 0.0, 0.0)]
    [TestCase(1, 0.20, 0.12)]
    [TestCase(5, 0.40, 0.24)]
    public void SwellLifeGivesAShareOfTheLife(int rank, double swell, double increase)
    {
        Assert.That(MobaBuffPower.SwellLifeShare(rank), Is.EqualTo(swell).Within(1e-9));
        Assert.That(MobaBuffPower.LifeBoostShare(rank), Is.EqualTo(increase).Within(1e-9));
    }

    private ValueTask<bool> CastAsync(ComboStateMachine combo, Skill skill, double secondsLater)
    {
        this._now = this._now.AddSeconds(secondsLater);
        return combo.RegisterSkillAsync(skill);
    }

    private ComboStateMachine CreateCombo(bool tolerant)
    {
        this._now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var definition = new ThreeStepCombo { MaximumCompletionTime = TimeSpan.FromSeconds(3) };
        definition.Steps.Add(new SkillComboStep { Skill = this._starter, Order = 1 });
        definition.Steps.Add(new SkillComboStep { Skill = this._second, Order = 2 });
        definition.Steps.Add(new SkillComboStep { Skill = this._third, Order = 3, IsFinalStep = true });
        return ComboStateMachine.Create(definition, () => tolerant, () => this._now);
    }

    private sealed class ThreeStepCombo : SkillComboDefinition
    {
        public ThreeStepCombo()
        {
            this.Steps = new List<SkillComboStep>();
        }
    }
}
