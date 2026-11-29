// <copyright file="MobaF10Probe.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;

/// <summary>
/// The probe of the "everything matters" test of F10 (2026-11-29): makes ONE element of the build of ONE champion bigger by a relative step (0.10 = the element
/// gives 10 % more than it does), at the single place where the game reads that element, so it moves both the model and whatever the element does live.
/// Rule to check: +10 % of any element must move the wins by 1.5 to 6 points. Only the balance duels set a probe; without one every factor is 1.
/// </summary>
public static class MobaF10Probe
{
    /// <summary>The step of the analysis written in the duel reports.</summary>
    public const double ReportStep = 0.10;

    /// <summary>Reference: the damage of the hits, directly.</summary>
    public const string ReferenceDamage = "ref:dano";

    /// <summary>Reference: the maximum life, directly.</summary>
    public const string ReferenceLife = "ref:vida";

    private static readonly string[] TraitKeys = Enumerable.Range(0, 1 + (int)Enum.GetValues<MobaArchetypeTrait>().Max()).Select(i => $"rasgo:{(MobaArchetypeTrait)i}").ToArray();

    private static readonly string[] TreeKeys = Enumerable.Range(0, 1 + (int)Enum.GetValues<MobaTreeKind>().Max()).Select(i => $"arbol:{(MobaTreeKind)i}").ToArray();

    private static readonly ConditionalWeakTable<Player, Setting> Probes = new();

    // The analysis tries one element after another on a champion which may be in use by other threads: its trial only exists on the thread which runs it.
    [ThreadStatic]
    private static Setting? _trial;

    [ThreadStatic]
    private static Player? _trialChampion;

    /// <summary>Gets the elements which can be probed.</summary>
    public static IReadOnlyList<string> Elements { get; } = new[]
        {
            ReferenceDamage, ReferenceLife,
            "stat:principal", "stat:vitalidad", "stat:agilidad",
            "objetos:arma", "objetos:armadura",
            "velocidad", "critico", "buffs", "mascota:dano",
            "arma:anticura", "arma:perforaSD", "alas:saltaSD", "pieza:guardaSD", "pieza:resisteCC",
        }
        .Concat(new[] { MobaTreeKind.Offense, MobaTreeKind.Health, MobaTreeKind.Defense, MobaTreeKind.Durability, MobaTreeKind.Mana, MobaTreeKind.Crit }.Select(Tree))
        .Concat(Enum.GetValues<MobaArchetypeTrait>().Select(Trait))
        .ToArray();

    /// <summary>The element of a trait of the pieces.</summary>
    /// <param name="trait">The trait.</param>
    /// <returns>The element.</returns>
    public static string Trait(MobaArchetypeTrait trait) => TraitKeys[(int)trait];

    /// <summary>The element of a kind of master tree nodes.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The element.</returns>
    public static string Tree(MobaTreeKind kind) => TreeKeys[(int)kind];

    /// <summary>Probes one element of a champion for the rest of its life.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="element">The element, one of <see cref="Elements"/>.</param>
    /// <param name="step">The relative step.</param>
    public static void Set(Player champion, string element, double step) => Probes.AddOrUpdate(champion, new Setting(element, step));

    /// <summary>The factor on an element of a champion: 1 unless it is probed.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="element">The element.</param>
    /// <returns>The factor.</returns>
    public static double Of(Player champion, string element)
    {
        var factor = Probes.TryGetValue(champion, out var probe) && probe.Element == element ? 1.0 + probe.Step : 1.0;
        if (_trial is { } trial && ReferenceEquals(_trialChampion, champion) && trial.Element == element)
        {
            factor *= 1.0 + trial.Step;
        }

        return factor;
    }

    /// <summary>
    /// What <see cref="ReportStep"/> of every element is worth to a champion according to the model, without fighting: for each one, the change of its damage and
    /// of its effective life in percent (logarithmic, so they add up). Elements which only act during the fight (speed, cooldown...) show nothing or only their
    /// part in the model: those are measured with duels.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns>Element -> [damage %, effective life %].</returns>
    public static Dictionary<string, double[]> Analyze(Player champion)
    {
        var result = new Dictionary<string, double[]>();
        var (damage, life) = Measure(champion);
        try
        {
            _trialChampion = champion;
            foreach (var element in Elements)
            {
                _trial = new Setting(element, ReportStep);
                var (probedDamage, probedLife) = Measure(champion);
                result[element] = new[] { Math.Round(100.0 * Math.Log(probedDamage / damage), 4), Math.Round(100.0 * Math.Log(probedLife / life), 4) };
            }
        }
        finally
        {
            _trial = null;
            _trialChampion = null;
        }

        return result;
    }

    private static (double Damage, double Life) Measure(Player champion)
    {
        var (mitigation, taken) = MobaF10.DefenseOf(champion);
        return (MobaF10.DamageFactor(champion), MobaF10.HealthOf(champion) / Math.Max(0.01, (1.0 - mitigation) * taken));
    }

    private sealed record Setting(string Element, double Step);
}
