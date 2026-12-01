// <copyright file="ComboStateMachine.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using System.Collections.Concurrent;
using System.Diagnostics;

/// <summary>
/// A state machine which is dynamically built, based on a <see cref="SkillComboDefinition"/>.
/// For creation, use the factory method <see cref="Create"/>.
/// </summary>
public sealed class ComboStateMachine : StateMachine
{
    private static readonly ConcurrentDictionary<SkillComboDefinition, (ComboState Inital, ComboState Final)> StateCache = new();

    private readonly TimeSpan _maximumCompletionTime;
    private readonly Func<bool>? _isTolerant;
    private readonly Func<DateTime> _clock;
    private readonly Func<Skill, Skill>? _standIn;
    private DateTime _lastStartedCombo;
    private DateTime _lastAdvance;

    /// <summary>
    /// Initializes a new instance of the <see cref="ComboStateMachine"/> class.
    /// </summary>
    /// <param name="initial">The initial state.</param>
    /// <param name="final">The final state.</param>
    /// <param name="maximumCompletionTime">The maximum completion time for combos.</param>
    /// <param name="isTolerant">Tells whether the combo tolerates repeats; see <see cref="Create"/>.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="standIn">What a skill counts as; see <see cref="Create"/>.</param>
    private ComboStateMachine(ComboState initial, ComboState final, TimeSpan maximumCompletionTime, Func<bool>? isTolerant, Func<DateTime>? clock, Func<Skill, Skill>? standIn)
        : base(initial)
    {
        this._maximumCompletionTime = maximumCompletionTime;
        this._isTolerant = isTolerant;
        this._standIn = standIn;
        this._clock = clock ?? (() => DateTime.UtcNow);
        this.InitialState = initial;
        this.FinalState = final;
    }

    /// <summary>
    /// Gets or sets the final state.
    /// When this state is achieved, the state machine will proceed to the <see cref="InitialState"/>
    /// to handle the next combo attempt.
    /// </summary>
    public ComboState FinalState { get; set; }

    /// <summary>
    /// Gets or sets the initial state.
    /// </summary>
    public ComboState InitialState { get; set; }

    /// <summary>
    /// Creates the specified combo definition, based on the <see cref="SkillComboDefinition"/>.
    /// </summary>
    /// <param name="comboDefinition">The combo definition.</param>
    /// <param name="isTolerant">
    /// Asked on every skill. When it returns <see langword="true"/> (the champions of the MOBA, 2026-12-01), casting the skill of the current step again does not
    /// break the combo, and the maximum completion time counts for each new step instead of for the whole combo: a held attack button repeats the skill every
    /// few tenths of a second. A repeat does not extend the time. A first step cast in the middle of a combo starts a new one.
    /// </param>
    /// <param name="clock">The clock, for tests.</param>
    /// <param name="standIn">Maps the base skill which is cast to the one the combo sees, for a skill which takes the place of a step (the Rush of the MOBA).</param>
    /// <returns>The created <see cref="ComboStateMachine"/>.</returns>.
    public static ComboStateMachine Create(SkillComboDefinition comboDefinition, Func<bool>? isTolerant = null, Func<DateTime>? clock = null, Func<Skill, Skill>? standIn = null)
    {
        var states = GetOrCreateStates(comboDefinition);
        return new ComboStateMachine(states.Initial, states.Final, comboDefinition.MaximumCompletionTime, isTolerant, clock, standIn);
    }

    /// <summary>
    /// Registers the skill to trigger potential state advancements.
    /// </summary>
    /// <param name="skill">The performed skill.</param>
    /// <returns><see langword="true"/>, if the combo completed; otherwise, <see langword="false"/>.</returns>
    public async ValueTask<bool> RegisterSkillAsync(Skill skill)
    {
        var seen = skill.GetBaseSkill();
        seen = this._standIn?.Invoke(seen) ?? seen;
        var now = this._clock();
        var tolerant = this._isTolerant?.Invoke() ?? false;
        if (now - (tolerant ? this._lastAdvance : this._lastStartedCombo) > this._maximumCompletionTime)
        {
            // If it took to long, reset to initial state.
            await this.TryAdvanceToAsync(this.InitialState).ConfigureAwait(false);
        }

        if (tolerant && this.CurrentState is ComboState { RequiredSkill: { } currentSkill } && currentSkill == seen)
        {
            return false;
        }

        var nextPossibleSkillState = this.CurrentState?.PossibleTransitions?.OfType<ComboState>().FirstOrDefault(t => t.RequiredSkill == seen);
        if (nextPossibleSkillState is null)
        {
            // If it's the wrong skill, reset to initial state.
            await this.TryAdvanceToAsync(this.InitialState).ConfigureAwait(false);

            // The combo of a champion starts over with it when it is a first step (2026-12-01): going back to the Cyclone opens a new attempt.
            nextPossibleSkillState = tolerant ? this.CurrentState?.PossibleTransitions?.OfType<ComboState>().FirstOrDefault(t => t.RequiredSkill == seen) : null;
            if (nextPossibleSkillState is null)
            {
                return false;
            }
        }

        if (this.CurrentState == this.InitialState)
        {
            this._lastStartedCombo = now;
        }

        this._lastAdvance = now;
        await this.TryAdvanceToAsync(nextPossibleSkillState).ConfigureAwait(false);

        var canComplete = this.CurrentState?.PossibleTransitions?.Contains(this.FinalState) ?? false;
        if (canComplete && await this.TryAdvanceToAsync(this.FinalState).ConfigureAwait(false))
        {
            await this.TryAdvanceToAsync(this.InitialState).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    private static (ComboState Initial, ComboState Final) GetOrCreateStates(SkillComboDefinition comboDefinition)
    {
        return StateCache.GetOrAdd(comboDefinition, BuildStates);
    }

    private static (ComboState Initial, ComboState Final) BuildStates(SkillComboDefinition comboDefinition)
    {
        var initialState = new ComboState(Guid.NewGuid(), null) { Name = "Initial", PossibleTransitions = new List<State>() };
        var finalState = new ComboState(Guid.NewGuid(), null) { Name = "Finished", PossibleTransitions = new List<State> { initialState } };

        var statesPerStep = new Dictionary<int, List<State>>();
        foreach (var groupedSteps in comboDefinition.Steps.GroupBy(s => s.Order).OrderByDescending(s => s.Key))
        {
            foreach (var step in groupedSteps)
            {
                var stepState = new ComboState(Guid.NewGuid(), step.Skill);
                stepState.Name = $"Step {step.Order}: {step.Skill?.Name}";
                stepState.PossibleTransitions = new List<State>();
                stepState.PossibleTransitions.Add(initialState);

                if (step.Order == 1)
                {
                    initialState.PossibleTransitions.Add(stepState);
                }

                if (step.IsFinalStep)
                {
                    stepState.PossibleTransitions.Add(finalState);
                }
                else
                {
                    if (statesPerStep.TryGetValue(step.Order + 1, out var nextSteps))
                    {
                        nextSteps
                            .OfType<ComboState>()
                            .Where(p => p.RequiredSkill != step.Skill)
                            .ForEach(stepState.PossibleTransitions.Add);
                    }
                    else
                    {
                        Debug.Fail("Inconsistent combo data");
                    }
                }

                if (!statesPerStep.TryGetValue(step.Order, out var list))
                {
                    list = new List<State>();
                    statesPerStep[step.Order] = list;
                }

                list.Add(stepState);
            }
        }

        return (initialState, finalState);
    }
}