// <copyright file="MobaCooldowns.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Per-match skill cooldowns for the MOBA mode. Season 6 skills carry no cooldown of
/// their own, so a champion's abilities would otherwise be spammable.
/// <para>
/// Like League of Legends, every skill rank (1..5) has its own authored cooldown rather
/// than a uniform percentage: pokes stay almost flat, burst / AoE / hard-CC and the
/// sustain buffs drop more as they are ranked up. These are first-pass numbers meant to
/// be edited during the balance pass.
/// </para>
/// </summary>
public static class MobaCooldowns
{
    /// <summary>
    /// After the first cast a skill stays castable for this long before its cooldown
    /// actually starts, so a champion can keep firing it - e.g. a Blade Knight chaining its
    /// combo - for a short window instead of the cooldown biting on the very first press.
    /// Recasting inside the window does not extend it.
    /// </summary>
    public static readonly TimeSpan GraceWindow = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The grace window of a skill. None (one cast per cooldown) for the Earthshake,
    /// the barrier of the shields and the buffs (decided on 2026-11-13 and 2026-11-30: every recast inside the window gave the temporary shield back). The Teleport
    /// keeps it: it is listed with the buffs but it is movement, limited by its own gauge.
    /// </summary>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns>The grace window.</returns>
    public static TimeSpan GraceOf(short skillNumber) => IsOncePerCooldown(skillNumber) ? TimeSpan.Zero : GraceWindow;

    /// <summary>
    /// How long each attack of a Blade Knight family champion stays castable after the first cast, before its cooldown starts (2026-12-01, user decision: ten
    /// seconds, so the champion can fight with its combos all that time). Until 2026-11-30 the window was three seconds, and from then until 2026-12-01 it was five
    /// casts of each attack.
    /// </summary>
    public static readonly TimeSpan KnightWindow = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The most casts of each attack of a Blade Knight family champion in one window (2026-12-01, user decision: «de ser necesario, un tope»); the cooldown
    /// starts with the last one. Without it a person holding Death Stab casts it three times a second (3,000 damage each, the strongest of its attacks) and the
    /// combos are not worth it. Measured with the bots (level 28, Knight against Knight): the combo gives +10 % of damage per second at x1, +17 % at x2.
    /// Adjustable in the game with <c>/mobaf10 usos &lt;n&gt;</c>.
    /// </summary>
    public static int CastsPerWindow { get; set; } = 8;

    /// <summary>
    /// Whether the skill of the champion has the long window <see cref="KnightWindow"/>: the attacks of the Blade Knight family (not its buffs, the Earthshake or
    /// the barrier of the shields).
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns><see langword="true"/> if it has the long window.</returns>
    public static bool HasLongWindow(Player champion, short skillNumber)
        => skillNumber != MobaBlink.SkillNumber && !IsOncePerCooldown(skillNumber) && MobaPassives.FamilyOf(champion) == MobaFamily.Knight;

    /// <summary>
    /// Arms the window and the cooldown for an accepted cast: the first one of a cycle opens the window (<see cref="KnightWindow"/> or <see cref="GraceOf"/>) and
    /// the cooldown starts when it closes; recasts inside the window ride the same timers.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <param name="cooldown">The cooldown of this champion for the skill.</param>
    /// <param name="now">The time of the champion's clock.</param>
    /// <returns>The window to announce to the client with the cooldown, or <see langword="null"/> when its timers do not change.</returns>
    public static TimeSpan? RegisterCast(Player champion, short skillNumber, TimeSpan cooldown, DateTime now)
    {
        var counts = HasLongWindow(champion, skillNumber);
        var fresh = IsFreshCast(champion, skillNumber, now);
        TimeSpan? announce = null;
        if (fresh)
        {
            var window = counts ? KnightWindow : GraceOf(skillNumber);
            champion.MobaSkillGraceEnds[skillNumber] = now.Add(window);
            champion.MobaSkillCooldowns[skillNumber] = now.Add(window).Add(cooldown);
            announce = window;
        }

        return counts ? CountCast(champion, skillNumber, cooldown, now, fresh) ?? announce : announce;
    }

    private static TimeSpan? CountCast(Player champion, short skillNumber, TimeSpan cooldown, DateTime now, bool fresh)
    {
        var uses = champion.MobaState.SkillUses;
        var left = (fresh || !uses.TryGetValue(skillNumber, out var before) ? CastsPerWindow : before) - 1;
        uses[skillNumber] = left;
        if (left > 0)
        {
            return null;
        }

        // the last cast of the window: the cooldown starts now
        champion.MobaSkillGraceEnds[skillNumber] = now;
        champion.MobaSkillCooldowns[skillNumber] = now.Add(cooldown);
        return TimeSpan.Zero;
    }

    private static bool IsOncePerCooldown(short skillNumber)
        => skillNumber is MobaPets.EarthshakeSkill or MobaShieldSkills.ShieldSkillNumber
           || (skillNumber != MobaBlink.SkillNumber && MobaSkills.IsBuff(skillNumber));

    /// <summary>The cooldown reduction of the champion's pieces for a skill: none for the Earthshake (2026-11-26), which always takes the seconds of its rank.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <returns>The fraction cut from the cooldown.</returns>
    public static double ReductionOf(Player champion, short skillNumber)
        => skillNumber == MobaPets.EarthshakeSkill ? 0.0 : MobaItemTraits.CooldownReductionOf(champion);

    /// <summary>Cooldown per rank (seconds, index 0 = rank 1) for a skill with no explicit entry.</summary>
    private static readonly double[] DefaultPerRank = { 6.5, 6.0, 5.5, 5.0, 4.5 };

    /// <summary>
    /// Per-skill cooldown by rank, keyed by Persistence skill number. Only the abilities a
    /// champion can actually be given (see <see cref="MobaLoadouts"/>) are listed; anything
    /// else falls back to <see cref="DefaultPerRank"/>.
    /// </summary>
    private static readonly Dictionary<short, double[]> PerRankSeconds = new()
    {
        // --- Pokes / primary spam abilities: near-flat, tiny drop ---
        [17] = new[] { 2.0, 1.9, 1.8, 1.7, 1.5 },   // Energy Ball
        [11] = new[] { 4.0, 3.75, 3.5, 3.25, 3.0 }, // Power Wave
        [19] = new[] { 2.5, 2.3, 2.1, 1.9, 1.7 },   // Falling Slash
        [23] = new[] { 3.0, 2.75, 2.5, 2.25, 2.0 }, // Slash
        [24] = new[] { 2.0, 1.9, 1.8, 1.7, 1.6 },   // Triple Shot
        [60] = new[] { 2.5, 2.4, 2.3, 2.2, 2.0 },   // Force

        // --- Gap-closer ---
        [20] = new[] { 5.0, 4.5, 4.0, 3.5, 3.0 },   // Lunge
        [638] = new[] { 7.0, 6.5, 6.0, 5.5, 5.0 },  // Rush: waits like the Cyclone it replaces; every cast of the cycle can jump

        // --- Mid-cost nukes ---
        [4] = new[] { 6.0, 5.5, 5.0, 4.5, 4.0 },    // Fire Ball
        [3] = new[] { 7.0, 6.5, 6.0, 5.5, 5.0 },    // Lightning
        [21] = new[] { 8.0, 7.5, 7.0, 6.5, 6.0 },   // Uppercut (knock-up)
        [52] = new[] { 6.0, 5.5, 5.0, 4.5, 4.0 },   // Penetration
        [74] = new[] { 8.0, 7.25, 6.5, 5.75, 5.0 }, // Fire Blast

        // --- AoE / hard CC / heavy hitters: bigger payoff for ranking ---
        [22] = new[] { 7.0, 6.5, 6.0, 5.5, 5.0 },   // Cyclone
        [41] = new[] { 6.0, 5.5, 5.0, 4.5, 4.0 },   // Twisting Slash (spin AoE)
        [7] = new[] { 9.0, 8.25, 7.5, 6.75, 6.0 },  // Ice (slow AoE)
        [9] = new[] { 8.0, 7.5, 7.0, 6.5, 6.0 },    // Evil Spirit
        [46] = new[] { 9.0, 8.0, 7.0, 6.0, 5.0 },   // Starfall (big burst)
        [62] = new[] { 12.0, 11.0, 10.0, 9.0, 8.0 }, // Earthshake (rank by champion level, see MobaPets.EarthshakeRankAt)
        [214] = new[] { 8.0, 7.5, 7.0, 6.5, 6.0 },  // Drain Life

        // --- The Elf's creature (the seven appearances share the cooldown) ---
        [30] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [31] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [32] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [33] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [34] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [35] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },
        [36] = new[] { 45.0, 40.0, 35.0, 30.0, 25.0 },

        // --- Buffs (2026-10-25): they last 45-130 s (see MobaBuffs), so the wait is longer than the effect; ranking shortens it ---
        [6] = new[] { 1.0, 1.0, 1.0, 1.0, 1.0 },        // Teleport (a jump of up to 6 tiles): the AG gauge limits it, see MobaBlink
        [26] = new[] { 14.0, 12.5, 11.0, 10.0, 9.0 },   // Heal (instant; the same as Recovery since 2026-11-25)
        [234] = new[] { 14.0, 12.5, 11.0, 10.0, 9.0 },  // Recovery (instant)
        [16] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 },  // Soul Barrier (rank 5: 60 s of effect / 0.9 of uptime)
        [233] = new[] { 130.0, 122.0, 115.0, 108.0, 100.0 }, // Expansion of Wizardry
        [18] = new[] { 65.0, 61.0, 58.0, 54.0, 50.0 },  // Defense
        [48] = new[] { 130.0, 122.0, 115.0, 108.0, 100.0 }, // Swell Life (team)
        [27] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 },  // Greater Defense
        [28] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 },  // Greater Damage
        [77] = new[] { 190.0, 179.0, 168.0, 156.0, 145.0 }, // Infinity Arrow (130 s of effect)
        [64] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 },  // Increase Critical Damage (team)
        [217] = new[] { 65.0, 61.0, 58.0, 54.0, 50.0 }, // Damage Reflection
        [218] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 }, // Berserker
        [266] = new[] { 65.0, 61.0, 58.0, 54.0, 50.0 }, // Ignore Defense
        [267] = new[] { 130.0, 122.0, 115.0, 108.0, 100.0 }, // Increase Health (team)
        [268] = new[] { 87.0, 82.0, 77.0, 72.0, 67.0 }, // Increase Block (team)
    };

    /// <summary>Gets the cooldown in seconds of a skill at a rank (1..5), as used by balance models.</summary>
    /// <param name="skillNumber">Persistence skill number.</param>
    /// <param name="rank">The skill rank 1..5.</param>
    /// <returns>The cooldown in seconds.</returns>
    public static double SecondsOf(short skillNumber, int rank)
        => (PerRankSeconds.TryGetValue(skillNumber, out var table) ? table : DefaultPerRank)[Math.Clamp(rank, 1, MobaSkills.SkillLevelCap) - 1];

    /// <summary>
    /// Gets the cooldown to apply after a champion successfully casts the given skill.
    /// Returns <see cref="TimeSpan.Zero"/> when no per-match cooldown should be tracked
    /// (not a MOBA clone, or the skill is not one of the champion's learned abilities -
    /// e.g. a plain weapon attack).
    /// </summary>
    /// <param name="champion">The casting player.</param>
    /// <param name="skillEntry">The skill entry that was cast.</param>
    /// <returns>The cooldown duration, or <see cref="TimeSpan.Zero"/> for none.</returns>
    public static TimeSpan GetCooldown(Player champion, SkillEntry? skillEntry)
    {
        if (!champion.IsMobaClone
            || skillEntry?.Skill is not { } skill
            || champion.SelectedCharacter is not { } character)
        {
            return TimeSpan.Zero;
        }

        if (MobaShieldSkills.IsShieldSkill((short)skill.Number))
        {
            // Item skills aren't in the learned list; the shield skill has its own per-tier cooldown.
            return MobaShieldSkills.CooldownOf(champion);
        }

        var learned = character.LearnedSkills.FirstOrDefault(s => s.Skill?.Number == skill.Number);
        if (learned is null)
        {
            // The Earthshake of the Dark Horse is given by the pet, so it is never learned: until 2026-11-26 it had NO cooldown at all.
            return skill.Number == MobaPets.EarthshakeSkill
                ? TimeSpan.FromSeconds(SecondsOf(MobaPets.EarthshakeSkill, MobaPets.EarthshakeRankAt(champion.MobaLevel)))
                : TimeSpan.Zero;
        }

        var perRank = PerRankSeconds.TryGetValue((short)skill.Number, out var table) ? table : DefaultPerRank;

        // Skill level runs 1..5 once at least one point is spent; treat 0 as rank 1.
        var rankIndex = Math.Clamp(learned.Level, 1, MobaSkills.SkillLevelCap) - 1;
        return TimeSpan.FromSeconds(perRank[rankIndex]);
    }

    /// <summary>
    /// Checks whether the given skill is currently on cooldown for the champion.
    /// </summary>
    /// <param name="champion">The player.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <param name="now">The current UTC time.</param>
    /// <returns><c>true</c> if the skill cannot be cast yet.</returns>
    public static bool IsOnCooldown(Player champion, short skillNumber, DateTime now)
    {
        if (!champion.MobaSkillCooldowns.TryGetValue(skillNumber, out var readyAt) || readyAt <= now)
        {
            return false;
        }

        // Still inside the post-cast grace window: castable, cooldown has not started yet.
        if (champion.MobaSkillGraceEnds.TryGetValue(skillNumber, out var graceEnd) && graceEnd > now)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Whether this cast starts a fresh grace + cooldown cycle (as opposed to a recast
    /// while the grace window opened by an earlier cast is still running).
    /// </summary>
    /// <param name="champion">The player.</param>
    /// <param name="skillNumber">The skill number.</param>
    /// <param name="now">The current UTC time.</param>
    /// <returns><c>true</c> if the grace window should be (re)opened and the cooldown (re)armed.</returns>
    public static bool IsFreshCast(Player champion, short skillNumber, DateTime now)
    {
        return !champion.MobaSkillGraceEnds.TryGetValue(skillNumber, out var graceEnd) || graceEnd <= now;
    }
}
