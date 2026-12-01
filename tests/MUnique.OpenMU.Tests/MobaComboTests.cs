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
