// <copyright file="MobaLevels.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Champion level / experience constants for the MOBA mode. All numbers here are the
/// balance knobs for match pacing (target: level 30 around minute 40, matches of 45-70 minutes) - tune in the
/// balance pass.
/// </summary>
public static class MobaLevels
{
    /// <summary>The champion level cap. After this, only gold accumulates.</summary>
    public const int MaxLevel = 30;

    /// <summary>Champion levels at which the player is offered a skill pick (2 choices, keep 1).</summary>
    public static readonly int[] MilestoneLevels = { 5, 10, 15, 20, 25 };

    // --- EXP sources ---

    /// <summary>
    /// EXP to the champion that last-hits an enemy lane creep. Deliberately small: the
    /// passive drip is the steady source, farm is a top-up. Gold (later) is what really
    /// rewards the last hit.
    /// </summary>
    public const int CreepLastHitExp = 7;

    /// <summary>
    /// EXP to every OTHER champion of the killing team within <see cref="ShareRadius"/>
    /// of a dying creep (LoL-style proximity XP - you don't need the last hit). ~30% of
    /// the last-hit value ("70% menos").
    /// </summary>
    public const int CreepProximityExp = 4;

    /// <summary>Tiles around a creep death within which champions of the killing team get proximity EXP.</summary>
    public const int ShareRadius = 12;

    /// <summary>Base EXP for killing an enemy champion, plus <see cref="ChampionKillPerVictimLevel"/> per victim level.</summary>
    public const int ChampionKillExp = 80;

    /// <summary>Extra champion-kill EXP per level of the victim. Small, so killing a fed enemy does not itself snowball.</summary>
    public const int ChampionKillPerVictimLevel = 3;

    /// <summary>EXP for each allied champion near an enemy champion kill (assist).</summary>
    public const int AssistExp = 45;

    /// <summary>Killing an enemy this many levels below you is "free" - the kill EXP is cut hard (no perma-stomp fuel).</summary>
    public const int FutileKillLevelGap = 2;

    /// <summary>Kill-EXP multiplier when the victim is <see cref="FutileKillLevelGap"/>+ levels below the killer.</summary>
    public const double FutileKillExpMultiplier = 0.35;

    /// <summary>EXP granted to every champion of the team that destroyed a turret.</summary>
    public const int TurretKillExp = 220;

    /// <summary>Passive EXP drip per tick to every champion in a match (time-based, not tied to kills). The floor that keeps a losing team levelling.</summary>
    public const int PassiveExpPerTick = 34;

    /// <summary>A champion this many levels below the match leader gets the catch-up EXP bonus.</summary>
    public const int CatchUpLevelGap = 2;

    /// <summary>Catch-up EXP multiplier at the start of the match for a champion <see cref="CatchUpLevelGap"/>+ levels behind.</summary>
    public const double CatchUpExpMultiplierEarly = 4.0;

    /// <summary>
    /// The catch-up bonus decays linearly from <see cref="CatchUpExpMultiplierEarly"/> to
    /// 1.0x over this many minutes, so a comeback is only a leg-up early - by late game a
    /// team that plays well keeps its lead.
    /// </summary>
    public const double CatchUpDecayMinutes = 18;

    /// <summary>The catch-up EXP multiplier for a behind champion at the given match time.</summary>
    /// <param name="matchElapsed">Time since the match started.</param>
    /// <returns>A value between 1.0 and <see cref="CatchUpExpMultiplierEarly"/>.</returns>
    public static double CatchUpExpMultiplier(TimeSpan matchElapsed)
    {
        var t = Math.Clamp(matchElapsed.TotalMinutes / CatchUpDecayMinutes, 0.0, 1.0);
        return CatchUpExpMultiplierEarly + ((1.0 - CatchUpExpMultiplierEarly) * t);
    }

    /// <summary>Seconds between passive EXP ticks.</summary>
    public const double PassiveTickSeconds = 5;

    /// <summary>EXP to go from level 1 to level 2 (~1.1 minutes of an average player's income).</summary>
    public const int BaseExpToNext = 540;

    /// <summary>Extra EXP each level costs over the previous one.</summary>
    public const int ExpToNextPerLevel = 8;

    /// <summary>
    /// EXP required to go from <paramref name="currentLevel"/> to the next level. Linear
    /// curve (540 at level 1 to 764 at level 29, cumulative to level 30 is ~18.9k): with the
    /// average player's income (~470 EXP/min) each level takes ~1.3-1.6 min and level 30 is
    /// reached around minute 40 (decided 2026-11-29, before ~35; see <see cref="MobaGold.ClockStretchGold"/>); the T2 / T3 match phases (levels 9 / 22, see
    /// <see cref="MobaMatchPhase"/>) fall around minutes 10 / 28. Tune with the
    /// <c>/mobabotfight</c> bot harness against real combined (passive + farm + kills +
    /// turrets) EXP income.
    /// </summary>
    /// <param name="currentLevel">The current champion level.</param>
    /// <returns>The EXP needed for the next level, or <see cref="long.MaxValue"/> at the cap.</returns>
    public static long ExpToNext(int currentLevel)
    {
        if (currentLevel >= MaxLevel)
        {
            return long.MaxValue;
        }

        return BaseExpToNext + (ExpToNextPerLevel * (currentLevel - 1));
    }

    /// <summary>Whether the given champion level is a skill-pick milestone.</summary>
    /// <param name="level">The champion level.</param>
    /// <returns><see langword="true"/> if a pick is offered at this level.</returns>
    public static bool IsMilestone(int level) => Array.IndexOf(MilestoneLevels, level) >= 0;
}
