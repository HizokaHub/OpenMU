// <copyright file="MobaAreaTargets.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Threading;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Whom the area skill of a champion hits (approved 2026-11-13, programmed 2026-11-30): every enemy inside the shape of the skill - creeps, jungle,
/// structures, summons and champions, without the cursor on them - and never an ally. Among champions the primary one (the clicked one, or else the one
/// nearest to the aim) takes the whole damage and the others <see cref="SecondaryChampionShare"/>. Creeps and jungle always take the whole damage.
/// </summary>
public static class MobaAreaTargets
{
    /// <summary>The part of the damage a champion takes from an area skill when it is not the primary champion of that cast.</summary>
    public const double SecondaryChampionShare = 0.65;

    // How far beyond the range of the skill an area may still hit: the same margin the clicked target has always had.
    private const int ReachMargin = 2;

    // The skills which start at the champion: the classic client sends its own tile as their centre. The ones with a cone or a line start there too.
    private static readonly HashSet<short> AroundCaster = new()
    {
        9,      // Evil Spirit
        10,     // Hellfire
        14,     // Inferno
        41,     // Twisting Slash
        42,     // Rageful Blow
        62,     // Earthshake
        230,    // Lightning Shock
        236,    // Flame Strike
        237,    // Gigantic Storm
    };

    // The share of the target being hit right now, for the damage which is worked out after the hit (the % of life of some skills).
    private static readonly AsyncLocal<double?> Share = new();

    /// <summary>Gets the share of the damage of the target which is being hit right now.</summary>
    public static double CurrentShare => Share.Value ?? 1.0;

    /// <summary>Sets the share of the target which is about to be hit. The value stays in the calling asynchronous flow.</summary>
    /// <param name="share">The share.</param>
    /// <returns>An object which restores the previous value.</returns>
    public static IDisposable UseShare(double share)
    {
        var previous = Share.Value;
        Share.Value = share;
        return new Restore(previous);
    }

    /// <summary>Whether the skill spreads from the champion; otherwise its area is where the champion aims.</summary>
    /// <param name="skill">The skill.</param>
    /// <returns><see langword="true"/> if the centre of the area is the champion.</returns>
    public static bool StartsAtCaster(Skill skill)
        => skill.AreaSkillSettings is { UseFrustumFilter: true } || AroundCaster.Contains((short)skill.Number);

    /// <summary>Whether a champion hits something which is merely inside the area of its skill.</summary>
    /// <param name="caster">The champion.</param>
    /// <param name="target">What is inside the area.</param>
    /// <returns><see langword="true"/> for an enemy.</returns>
    public static bool CanHit(Player caster, IAttackable target)
    {
        if (ReferenceEquals(caster, target) || BelongsToAnotherDuel(caster, target))
        {
            return false;
        }

        return target switch
        {
            Player champion => MobaTeams.AreEnemies(caster, champion),
            Monster { SummonedBy: { } owner } summon => !ReferenceEquals(owner, caster) && !MobaTeams.AreAllies(caster, owner) && !MobaTeams.AreAllies(caster, summon),
            _ => !MobaTeams.AreAllies(caster, target),
        };
    }

    /// <summary>Whether a champion hits the target it aimed at. Unlike <see cref="CanHit"/> it does not ask for teams: it only refuses itself and its allies.</summary>
    /// <param name="caster">The champion.</param>
    /// <param name="target">The aimed target.</param>
    /// <returns><see langword="true"/> if it may be hit.</returns>
    public static bool CanHitAimed(Player caster, IAttackable target)
        => !ReferenceEquals(caster, target) && !MobaTeams.AreAllies(caster, target) && !BelongsToAnotherDuel(caster, target);

    /// <summary>Whether something is close enough to the champion for an area of the skill, wherever the cursor is.</summary>
    /// <param name="caster">The champion.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="target">The target.</param>
    /// <returns><see langword="true"/> if it is within reach.</returns>
    public static bool IsInReach(Player caster, Skill skill, IAttackable target) => caster.IsInRange(target.Position, skill.Range + ReachMargin);

    /// <summary>The champion which takes the whole damage of a cast: the aimed one if it is among the targets, otherwise the one nearest to the aim.</summary>
    /// <param name="targets">Everything the cast may hit.</param>
    /// <param name="aimed">The aimed target, if any.</param>
    /// <param name="aim">Where the champion aimed.</param>
    /// <returns>The primary champion, <see langword="null"/> if no champion is hit.</returns>
    public static Player? PrimaryChampionOf(IReadOnlyCollection<IAttackable> targets, IAttackable? aimed, Point aim)
    {
        if (aimed is Player aimedChampion && targets.Contains(aimedChampion))
        {
            return aimedChampion;
        }

        return targets.OfType<Player>().OrderBy(champion => champion.GetDistanceTo(aim)).FirstOrDefault();
    }

    /// <summary>The part of the damage a target takes.</summary>
    /// <param name="target">The target.</param>
    /// <param name="primary">The primary champion of the cast.</param>
    /// <returns><see cref="SecondaryChampionShare"/> for the other champions, 1 for everything else.</returns>
    public static double ShareOf(IAttackable target, Player? primary)
        => target is Player && primary is not null && !ReferenceEquals(target, primary) ? SecondaryChampionShare : 1.0;

    // The balance duels run many at once in the same arena: an area must not reach the duel next to it, or the measurement is worthless.
    private static bool BelongsToAnotherDuel(Player caster, IAttackable target)
    {
        if (caster is MobaBotPlayer { DuelMode: true } duelist)
        {
            return target is Player && !ReferenceEquals(duelist.DuelOpponent, target);
        }

        return target is MobaBotPlayer { DuelMode: true } other && !ReferenceEquals(other.DuelOpponent, caster);
    }

    private sealed class Restore : IDisposable
    {
        private readonly double? _previous;

        public Restore(double? previous) => this._previous = previous;

        public void Dispose() => Share.Value = this._previous;
    }
}
