// <copyright file="MobaSkillDamage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// MOBA skill damage model (LoL-style, hybrid A + B).
/// <para>
/// <b>A - flat table:</b> every skill has a base (rank 1) + a per-rank increment. This is
/// the bulk of the damage and is completely independent of the champion's stats, so two
/// classes casting the same skill at the same rank with 0 invested points hit identically.
/// </para>
/// <para>
/// <b>B - per-race stat scaling:</b> on top of the flat value, a skill hits up to
/// <c>MaxStatBonus</c> harder (a fraction of its flat damage) as the caster's PRIMARY stat
/// goes from the flat clone baseline to fully maxed (<see cref="MobaStatEconomy.MaxPerStat"/>
/// invested). The primary stat is the class's own - STR for Knight/RF, ENE for the casters,
/// AGI for the Elf, CMD for the Dark Lord - so an off-stat never spikes a class, and the
/// scaling is expressed as "how much this skill rewards a maxed build" rather than a raw
/// coefficient that would explode at a 30k stat scale.
/// </para>
/// <para>
/// <c>finalMid = flat * (1 + MaxStatBonus * investedFraction)</c>, then a +/-10% spread.
/// </para>
/// <para>First-pass numbers - tuned with the bot / dummy harness.</para>
/// </summary>
public static class MobaSkillDamage
{
    private const int DefaultBase = 70;

    private const int DefaultPerRank = 18;

    /// <summary>Default "extra fraction of flat damage at a fully-maxed primary stat".</summary>
    private const double DefaultMaxStatBonus = 0.50;

    /// <summary>
    /// Global tuning knobs. The table below holds RELATIVE weights; these scale the whole
    /// model at once. <see cref="FlatMultiplier"/> scales the stat-independent base (raise
    /// to make skills hit harder vs the 2500 HP pool); <see cref="StatBonusMultiplier"/>
    /// scales how much a maxed primary stat rewards a build (raise to make stat investment
    /// feel decisive).
    /// </summary>
    private const double FlatMultiplier = 1.5;

    private const double StatBonusMultiplier = 2.5;

    /// <summary>Flat base + spread for a champion's basic attack.</summary>
    private const int BasicAttackDamage = 45;

    private const double BasicAttackMaxStatBonus = 0.60;

    /// <summary>Spread applied around the mid value to get a min/max.</summary>
    private const double Spread = 0.10;

    /// <summary>(base at rank 1, increment per rank, extra fraction of flat at a maxed primary stat) by Persistence skill number.</summary>
    private static readonly Dictionary<short, (int Base, int PerRank, double MaxStatBonus)> Table = new()
    {
        // --- pokes / low: light scaling ---
        [17] = (45, 10, 0.35),   // Energy Ball
        [11] = (55, 12, 0.40),   // Power Wave
        [60] = (50, 12, 0.40),   // Force
        [66] = (60, 14, 0.40),   // Force Wave
        [24] = (38, 9, 0.35),    // Triple Shot (per volley)
        [19] = (60, 14, 0.40),   // Falling Slash
        [23] = (65, 15, 0.40),   // Slash
        [20] = (70, 16, 0.40),   // Lunge
        [638] = (90, 22, 0.50),  // Rush: the numbers of the Cyclone it replaces (user, 2026-12-01; before, those of Lunge)
        [45] = (55, 13, 0.35),   // Lance
        [8] = (60, 14, 0.40),    // Twister
        [38] = (65, 15, 0.40),   // Decay (also DoT)

        // --- mid ---
        [4] = (80, 20, 0.55),    // Fire Ball
        [3] = (85, 21, 0.55),    // Lightning
        [1] = (70, 16, 0.45),    // Poison (also a DoT)
        [7] = (85, 20, 0.50),    // Ice
        [5] = (85, 21, 0.55),    // Flame
        [9] = (95, 24, 0.55),    // Evil Spirit
        [10] = (95, 24, 0.55),   // Hellfire
        [12] = (90, 22, 0.50),   // Aqua Beam
        [14] = (95, 24, 0.55),   // Inferno
        [22] = (90, 22, 0.50),   // Cyclone
        [41] = (85, 20, 0.45),   // Twisting Slash
        [21] = (100, 25, 0.55),  // Uppercut
        [44] = (95, 23, 0.50),   // Crescent Moon Slash
        [47] = (95, 23, 0.50),   // Impale
        [49] = (95, 23, 0.50),   // Fire Breath
        [55] = (90, 22, 0.50),   // Fire Slash
        [56] = (85, 20, 0.45),   // Power Slash
        [57] = (95, 23, 0.50),   // Spiral Slash
        [61] = (100, 26, 0.55),  // Fire Burst
        [62] = (195, 48, 0.55),  // Earthshake (the Dark Horse skill: ~15 % of a Dark Lord's damage, see MobaPets.DarkLordPetShare)
        [74] = (95, 23, 0.50),   // Fire Blast
        [78] = (100, 25, 0.55),  // Fire Scream
        [214] = (80, 20, 0.45),  // Drain Life
        [215] = (85, 20, 0.45),  // Chain Lightning
        [223] = (95, 24, 0.55),  // Explosion
        [224] = (95, 24, 0.55),  // Requiem
        [225] = (85, 20, 0.45),  // Pollution (also DoT)
        [230] = (95, 24, 0.55),  // Lightning Shock
        [235] = (92, 22, 0.50),  // Multi-Shot
        [262] = (100, 25, 0.55), // Chain Drive
        [264] = (100, 24, 0.55), // Dragon Roar
        [265] = (100, 24, 0.55), // Dragon Slasher
        [269] = (90, 22, 0.50),  // Charge

        // --- mid-heavy ---
        [2] = (95, 24, 0.60),    // Meteorite
        [13] = (100, 25, 0.60),  // Cometfall
        [39] = (100, 24, 0.60),  // Ice Storm
        [52] = (85, 21, 0.50),   // Penetration
        [65] = (110, 28, 0.65),  // Electric Spike
        [236] = (105, 26, 0.60), // Flame Strike
        [237] = (110, 28, 0.65), // Gigantic Storm
        [238] = (110, 28, 0.65), // Chaotic Diseier
        [261] = (110, 28, 0.60), // Beast Uppercut
        [270] = (110, 28, 0.60), // Phoenix Shot

        // --- heavy hitters: reward investment most ---
        [40] = (120, 30, 0.80),  // Nova (channelled burst)
        [42] = (115, 28, 0.75),  // Rageful Blow
        [43] = (125, 30, 0.80),  // Death Stab
        [46] = (140, 34, 0.85),  // Starfall
        [51] = (108, 26, 0.70),  // Ice Arrow
        [232] = (135, 32, 0.85), // Strike of Destruction
        [260] = (120, 30, 0.75), // Killing Blow
        [263] = (135, 33, 0.85), // Dark Side
    };

    /// <summary>Whether the skill has its own damage entry (it is a damaging skill of the MOBA tables).</summary>
    /// <param name="skillNumber">Persistence skill number.</param>
    /// <returns><c>true</c> if the skill deals tabled damage.</returns>
    public static bool HasDamageEntry(short skillNumber) => Table.ContainsKey(skillNumber);

    /// <summary>Gets the flat (stat-independent) damage of a skill at a rank, as used by balance models.</summary>
    /// <param name="skillNumber">Persistence skill number.</param>
    /// <param name="rank">The skill rank 1..5.</param>
    /// <returns>The flat damage before stat / level scaling.</returns>
    public static double FlatDamageOf(short skillNumber, int rank)
    {
        var (baseDamage, perRank, _) = Table.TryGetValue(skillNumber, out var entry) ? entry : (DefaultBase, DefaultPerRank, DefaultMaxStatBonus);
        return (baseDamage + (perRank * (Math.Clamp(rank, 1, 5) - 1))) * FlatMultiplier;
    }

    /// <summary>Gets the flat (stat-independent) basic attack damage at a champion level, as used by balance models.</summary>
    /// <param name="level">The champion level.</param>
    /// <returns>The flat basic attack damage.</returns>
    public static double BasicAttackFlatOf(int level) => (BasicAttackDamage + (BasicAttackPerLevel * (Math.Clamp(level, 1, 30) - 1))) * FlatMultiplier;

    /// <summary>Gets the min/max MOBA damage for a champion's skill at a rank (1..5).</summary>
    /// <param name="champion">The casting champion (for the per-race stat term).</param>
    /// <param name="skillNumber">Persistence skill number.</param>
    /// <param name="rank">The champion skill rank (0 is treated as 1).</param>
    /// <param name="min">Output minimum.</param>
    /// <param name="max">Output maximum.</param>
    public static void GetSkillBaseDamage(Player champion, short skillNumber, int rank, out int min, out int max)
    {
        var (baseDamage, perRank, maxStatBonus) = Table.TryGetValue(skillNumber, out var entry)
            ? entry
            : (DefaultBase, DefaultPerRank, DefaultMaxStatBonus);

        var r = Math.Clamp(rank, 1, 5);
        if (MobaF10.Enabled)
        {
            // F10: the damage of the build (stats, tree, pieces, buffs, class lean) is ONE factor, not the 45/20/35 blend on top of the strengthener, buff and trait multipliers.
            // The strengthener nodes of the master tree are not in any pool (their points only count here), so they stay as a factor of their own skill.
            Spread2((baseDamage + (perRank * (r - 1))) * FlatMultiplier * (1.0 + MobaMasterTree.StrengthenerBonusOf(champion, skillNumber)) * MobaProgression.DamageScale(champion.MobaLevel) * MobaF10.DamageFactor(champion), out min, out max);
            return;
        }

        var flat = (baseDamage + (perRank * (r - 1))) * FlatMultiplier * (1.0 + MobaMasterTree.StrengthenerBonusOf(champion, skillNumber)) * MobaBuffPower.SpellDamageFactorOf(champion) * MobaBuffPower.DamageDealtFactorOf(champion, skillNumber) * MobaArchetype.SpellPowerFactorOf(champion);

        // Per-rank stat ratio (LoL AP/AD ratio): the skill scales harder with the primary
        // stat as it is maxed - the table value is the rank-1 ratio, growing to
        // RankRatioAtMax x that at rank 5.
        var rankRatio = maxStatBonus * (1.0 + ((RankRatioAtMax - 1.0) * ((r - 1) / 4.0)));
        var bonus = rankRatio * StatBonusMultiplier * BlendedFraction(champion);
        var levelScale = MobaProgression.DamageScaleFor(champion);
        Spread2(flat * (1.0 + bonus) * levelScale, out min, out max);
    }

    /// <summary>A rank-5 skill scales with the primary stat this many times as hard as rank 1.</summary>
    private const double RankRatioAtMax = 1.6;

    /// <summary>
    /// The bonus added to a hit that completes a skill combo (Blade Knight / Magic
    /// Gladiator). It is authored above every single skill's flat base and carries the
    /// same level + stat scaling, so the combo hit (triggering skill + this) is always the
    /// champion's hardest-hitting move.
    /// </summary>
    /// <param name="champion">The comboing champion.</param>
    /// <returns>The flat combo bonus damage.</returns>
    public static int GetComboBonus(Player champion) => (int)(ComboBonusBase(champion) * ComboBonusScale);

    /// <summary>Gets or sets the factor on the combo bonus (tuned with <c>/mobaf10 combo</c>): the reward for chaining the combo instead of holding one skill.</summary>
    public static double ComboBonusScale { get; set; } = 1.0;

    private static int ComboBonusBase(Player champion)
    {
        const double comboFlatBase = 175;      // above every Table entry's Base
        const double comboMaxStatBonus = 0.95; // rewards a maxed build like a heavy hitter

        var flat = comboFlatBase * FlatMultiplier * 1.25;
        if (MobaF10.Enabled)
        {
            return (int)(flat * MobaProgression.DamageScale(champion.MobaLevel) * MobaF10.DamageFactor(champion));
        }

        var bonus = comboMaxStatBonus * StatBonusMultiplier * BlendedFraction(champion);
        var levelScale = MobaProgression.DamageScaleFor(champion);
        return (int)(flat * (1.0 + bonus) * levelScale);
    }

    /// <summary>Gets the min/max MOBA damage for a champion's basic attack.</summary>
    /// <param name="champion">The attacking champion.</param>
    /// <param name="min">Output minimum.</param>
    /// <param name="max">Output maximum.</param>
    public static void GetBasicAttackDamage(Player champion, out int min, out int max)
    {
        // Basic attacks grow with champion level (a real damage phase between skills), on
        // top of the global level scale and the primary-stat bonus.
        var flat = (BasicAttackDamage + (BasicAttackPerLevel * (Math.Clamp(champion.MobaLevel, 1, 30) - 1))) * FlatMultiplier;
        if (MobaF10.Enabled)
        {
            Spread2(flat * MobaProgression.DamageScale(champion.MobaLevel) * MobaF10.DamageFactor(champion), out min, out max);
            return;
        }

        var bonus = BasicAttackMaxStatBonus * StatBonusMultiplier * BlendedFraction(champion);
        var levelScale = MobaProgression.DamageScaleFor(champion);
        Spread2(flat * (1.0 + bonus) * levelScale, out min, out max);
    }

    /// <summary>Extra flat basic-attack base per champion level.</summary>
    private const double BasicAttackPerLevel = 4.0;

    /// <summary>
    /// How far the champion's PRIMARY stat is from baseline to fully maxed, as 0..1.
    /// Only points invested past the flat clone baseline count, so a fresh clone scales 0.
    /// </summary>
    private static double InvestedFraction(Player champion)
    {
        if (champion.Attributes is not { } attributes)
        {
            return 0;
        }

        var stat = MobaPassives.FamilyOf(champion) switch
        {
            MobaFamily.Knight or MobaFamily.RageFighter => Stats.TotalStrength,
            MobaFamily.Elf => Stats.TotalAgility,
            MobaFamily.DarkLord => Stats.TotalLeadership,
            _ => Stats.TotalEnergy, // Wizard, MagicGladiator, Summoner
        };

        double invested = attributes[stat] - MobaCloneFactory.BaselineStatValue;
        return Math.Clamp(invested / MobaStatEconomy.MaxPerStat, 0.0, 1.0);
    }

    /// <summary>
    /// The final 0..1 fraction fed into every damage-scaling formula in this class: the
    /// stat-build term ("A", <see cref="InvestedFraction"/>) blended with the item term
    /// ("B", <see cref="MobaItemPower.OffenseFractionOf"/>), weighted 45 % stats /
    /// 20 % master tree offense nodes / 35 % items (<see cref="MobaMasterTree.Blend(double?, double, double)"/>).
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The blended fraction, 0..1.</returns>
    private static double BlendedFraction(Player champion)
    {
        var fromStats = InvestedFraction(champion);
        var fromItems = MobaItemPower.OffenseFractionOf(champion);
        return MobaMasterTree.Blend(champion, MobaTreeKind.Offense, fromStats, fromItems);
    }

    /// <summary>
    /// Per-hit attribution for the burst analysis ([MOBA-DMG+]): the multiplicative pieces that
    /// make a champion hit as hard as it does - the level scale, and the stat / tree / item terms
    /// of the blend with the resulting bonus on a rank-1 hit of a 0.5-ratio skill.
    /// </summary>
    /// <param name="champion">The attacking champion.</param>
    /// <returns>A compact tag, e.g. <c>lvl=5.3x stats=0.21 tree=0.10 items=0.55 blend=0.35 crit=14%</c>.</returns>
    public static string AttributionTag(Player champion)
    {
        var stats = InvestedFraction(champion);
        var items = MobaItemPower.OffenseFractionOf(champion);
        var tree = MobaMasterTree.Fraction(champion, MobaTreeKind.Offense);
        var blend = MobaMasterTree.Blend(tree, stats, items);
        return FormattableString.Invariant($"lvl={MobaProgression.DamageScaleFor(champion):F2}x stats={stats:F2} tree={(tree is { } t ? t.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) : "n/a")} items={items:F2} blend={blend:F2} crit={MobaCombatStats.FinalCritChanceOf(champion):P0}");
    }

    private static void Spread2(double mid, out int min, out int max)
    {
        min = (int)(mid * (1.0 - Spread));
        max = (int)(mid * (1.0 + Spread));
    }
}
