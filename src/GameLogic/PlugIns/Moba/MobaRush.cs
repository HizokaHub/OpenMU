// <copyright file="MobaRush.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// "Rush" (2026-11-22), the closing skill brought from Season 21 (S21 skill 813, a Blade Master master skill: "Rush to an enemy within 7 tiles and inflict a
/// powerful blow"): the champion jumps next to an enemy champion up to <see cref="RangeTiles"/> tiles away and hits it. It is the melee answer to the
/// range counters of the 1v1 (the diagnosis of 2026-11-22: GM beats BK 92 %, RF beats BK 92 %...).
/// <para>
/// PHASE 1: the skill has its row (638) in the database (update <c>AddRushSkillPlugIn</c>); the bots use it as part of their engage logic, a champion that
/// learns it casts it through the generic skill packet, and the hit is dealt with the skill entry of Lunge (20), which every Blade Knight learns, with <see cref="BlowFactor"/> on top. It is on by default
/// (<see cref="Enabled"/>): on by default since the duels validated it (2026-11-22); <c>MOBA_RUSH=0</c> or <c>/mobaf10 rush off</c> turns it off.
/// </para>
/// </summary>
public static class MobaRush
{
    /// <summary>The skill number of the row in the configuration (S21 has it as 813, which does not fit the client table of 650).</summary>
    public const short SkillNumber = 638;

    /// <summary>The Cyclone, the first combo step which the rush takes over (2026-12-01).</summary>
    public const short ReplacedComboSkill = 22;

    /// <summary>The highest rank of the node, and the points it costs.</summary>
    public const int MaximumRank = 5;

    /// <summary>The champion level from which a champion can have the node: 40 points in its branch (rank 6 of the tree) plus its 5, at 5 points per level from level 2.</summary>
    public const int AcquireLevel = 10;

    /// <summary>Lunge (the carrier of the hit in phase 0).</summary>
    private const short CarrierSkill = 20;

    /// <summary>The reach in tiles (the S21 tooltip says 7).</summary>
    public const int RangeTiles = 7;

    /// <summary>The closest the rush is worth it: inside this the champion is already in melee range.</summary>
    public const int MinTiles = 3;

    /// <summary>
    /// The wait between two jumps at rank 1, in seconds; each further rank takes one off (the game of S21 has 1 second, which would make it a permanent closing;
    /// 20 validated in duels of 10 s). The blow has its own casts and cooldown, like the Cyclone it replaces (see <see cref="MobaCooldowns"/>).
    /// </summary>
    public static double CooldownSeconds { get; set; } = 20;

    /// <summary>The "powerful blow": a factor on the damage of the carrier skill.</summary>
    public static double BlowFactor { get; set; } = 1.0;

    private static readonly ConditionalWeakTable<Player, Cooldown> Cooldowns = new();

    /// <summary>Gets or sets a value indicating whether the rush exists (default: on; <c>MOBA_RUSH=0</c> turns it off).</summary>
    public static bool Enabled { get; set; } = Environment.GetEnvironmentVariable("MOBA_RUSH") != "0";

    /// <summary>
    /// Whether the champion has the rush: the Knight family (Blade Knight / Blade Master; the Rage Fighter is to be confirmed) with the node
    /// (<see cref="LevelOf"/> at least 1). The bots get it from <see cref="AcquireLevel"/> on (see <see cref="GrantAsync"/>), like a player who buys it.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns><see langword="true"/> if it can rush.</returns>
    public static bool Has(Player champion)
        => Enabled && champion.IsMobaClone && MobaPassives.FamilyOf(champion) == MobaFamily.Knight && LevelOf(champion) > 0;

    /// <summary>The wait between two jumps at a rank of the node.</summary>
    /// <param name="rank">The rank 1..5.</param>
    /// <returns>The seconds.</returns>
    public static double JumpSecondsOf(int rank) => Math.Max(1.0, CooldownSeconds - (Math.Clamp(rank, 1, MaximumRank) - 1));

    /// <summary>
    /// What a skill counts as in the combo of a champion with the rush: the rush stands in for the Cyclone, and the Cyclone no longer opens a combo.
    /// </summary>
    /// <param name="hasRush">Whether the champion has the rush.</param>
    /// <param name="cast">The base skill which was cast.</param>
    /// <param name="find">Finds a skill by its number.</param>
    /// <returns>The skill which the combo sees.</returns>
    public static Skill ComboStandIn(bool hasRush, Skill cast, Func<short, Skill?> find)
    {
        if (!hasRush)
        {
            return cast;
        }

        return cast.Number switch
        {
            SkillNumber => find(ReplacedComboSkill) ?? cast,
            ReplacedComboSkill => find(SkillNumber) ?? cast,
            _ => cast,
        };
    }

    /// <summary>The number which takes the place of another one for a champion with the rush: the rush for the Cyclone.</summary>
    /// <param name="hasRush">Whether the champion has the rush.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns>The number to use.</returns>
    public static short InPlaceOf(bool hasRush, short skillNumber) => hasRush && skillNumber == ReplacedComboSkill ? SkillNumber : skillNumber;

    /// <summary>
    /// Gives a champion of the Knight family the rush at the given rank and takes its master points, for the bots and the readied champion of a practice,
    /// which do not walk the tree to it.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns><see langword="true"/> if it was given now.</returns>
    public static async ValueTask<bool> GrantAsync(Player champion)
    {
        if (!Enabled || !champion.IsMobaClone || MobaPassives.FamilyOf(champion) != MobaFamily.Knight || champion.MobaLevel < AcquireLevel
            || champion.SelectedCharacter is not { } character || champion.SkillList is not { } skillList || LevelOf(champion) > 0
            || character.MasterLevelUpPoints < MaximumRank
            || champion.GameContext.Configuration.Skills.FirstOrDefault(s => s.Number == SkillNumber) is not { } rush)
        {
            return false;
        }

        await skillList.AddLearnedSkillAsync(rush).ConfigureAwait(false);
        if (character.LearnedSkills.FirstOrDefault(e => e.Skill?.Number == SkillNumber) is not { } entry)
        {
            return false;
        }

        entry.Level = MaximumRank;
        character.MasterLevelUpPoints -= MaximumRank;
        return true;
    }

    /// <summary>The level (rank 1..5) of the champion's Rush master node, 0 if it has not learned it.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The node level.</returns>
    public static int LevelOf(Player champion)
        => champion.SelectedCharacter?.LearnedSkills.FirstOrDefault(e => e.Skill?.Number == SkillNumber)?.Level ?? 0;

    /// <summary>
    /// Casts the rush at the target. Next to it, it only hits. From <see cref="MinTiles"/> to <see cref="RangeTiles"/> tiles it also jumps next to it, once
    /// per <see cref="JumpSecondsOf"/>; while the jump waits, nothing happens at that distance. Either way it is a combo cast.
    /// </summary>
    /// <param name="champion">The rushing champion.</param>
    /// <param name="target">The enemy.</param>
    /// <param name="consume">Pays the cast (its casts and cooldown) once every check has passed; returns <see langword="false"/> if it can't be paid.</param>
    /// <param name="jumpOnly">Whether it only counts if it jumps (a bot closing in).</param>
    /// <returns><see langword="true"/> if the rush was cast.</returns>
    public static async ValueTask<bool> TryRushAsync(Player champion, IAttackable target, Func<ValueTask<bool>> consume, bool jumpOnly = false)
    {
        if (!Has(champion) || !champion.IsAlive || !target.IsAlive || champion.CurrentMap is not { } map || champion.Attributes is not { } a)
        {
            return false;
        }

        if (a[Stats.IsStunned] > 0 || a[Stats.IsFrozen] > 0 || a[Stats.IsAsleep] > 0)
        {
            return false;
        }

        var distance = target.GetDistanceTo(champion.Position);
        if (distance > RangeTiles || MobaArena.Of(map).IsPreMatch)
        {
            return false;
        }

        var jumps = distance >= MinTiles;
        if (jumpOnly && !jumps)
        {
            return false;
        }

        var cooldown = Cooldowns.GetOrCreateValue(champion);
        var now = champion.MobaClockUtc;
        Point landing = default;
        if (jumps)
        {
            // The landing tile: on the line to the target, about a tile and a half short of it, on a walkable tile.
            var reach = Math.Max(1, (int)Math.Floor(distance - 1.5));
            if (now < cooldown.ReadyUtc || !MobaBlink.TryClampTarget(champion, target.Position, reach, out landing))
            {
                return false;
            }

            var team = MobaTeams.GetTeam(champion);
            var enemy = team == MobaTeam.Blue ? MobaTeam.Red : team == MobaTeam.Red ? MobaTeam.Blue : MobaTeam.None;
            if (MobaBaseAura.Contains(enemy, landing.X, landing.Y))
            {
                return false;
            }
        }

        if (!await consume().ConfigureAwait(false))
        {
            return false;
        }

        if (jumps)
        {
            cooldown.ReadyUtc = now.AddSeconds(JumpSecondsOf(LevelOf(champion)));
        }

        // The echo first (the client plays the pose and the flash where the champion stands), then the jump itself.
        var rushSkill = champion.GameContext.Configuration.Skills.FirstOrDefault(s => s.Number == SkillNumber);
        if (rushSkill is not null)
        {
            await champion.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowSkillAnimationAsync(champion, target, rushSkill, true), true).ConfigureAwait(false);
        }

        if (jumps)
        {
            if (champion is not MobaBotPlayer)
            {
                champion.Logger.LogInformation("[MOBA-RUSH] \"{Name}\" rushes at {Distance:F1} tiles: {From} -> {To}", champion.SelectedCharacter?.Name, distance, champion.Position, landing);
            }

            await champion.MoveAsync(landing).ConfigureAwait(false);
        }

        champion.Rotation = champion.Position.GetDirectionTo(target.Position);
        if (champion is MobaBotPlayer bot)
        {
            bot.DuelCasts.AddOrUpdate(SkillNumber, 1, (_, n) => n + 1);
        }

        var learned = champion.SelectedCharacter?.LearnedSkills;
        var ownEntry = learned?.FirstOrDefault(e => e.Skill?.Number == SkillNumber);
        var carrier = ownEntry ?? learned?.FirstOrDefault(e => e.Skill?.Number == CarrierSkill);
        var isCombo = ownEntry?.Skill is { } own && champion.ComboState is { } combo && await combo.RegisterSkillAsync(own).ConfigureAwait(false);
        await target.AttackByAsync(champion, carrier, isCombo, BlowFactor).ConfigureAwait(false);
        if (isCombo)
        {
            await champion.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowComboAnimationAsync(champion, target), true).ConfigureAwait(false);
        }

        return true;
    }

    private sealed class Cooldown
    {
        public DateTime ReadyUtc;
    }
}
