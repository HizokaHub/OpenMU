// <copyright file="MobaChampionState.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The per-match progress of one champion: what has to survive a disconnect and a reconnect
/// (level, EXP, points, K/D/A, team, cooldowns). The <see cref="Player"/> properties of the same
/// names read and write the state object the player currently holds, so the human session, the
/// ghost that stands in for it while it is offline, and the session after a reconnect all share
/// one object. Runtime only, never persisted.
/// </summary>
public sealed class MobaChampionState
{
    /// <summary>Gets or sets a value indicating whether the champion earns no experience: a champion readied for a practice fight keeps its level.</summary>
    public bool HoldsLevel { get; set; }

    /// <summary>Gets or sets a value indicating whether the champion waits for its skill bar, which is sent when it enters the world again.</summary>
    public bool PendingSkillBar { get; set; }

    /// <summary>Gets or sets the champion level (1..30).</summary>
    public int Level { get; set; } = 1;

    /// <summary>Gets or sets the EXP toward the next champion level.</summary>
    public long Experience { get; set; }

    /// <summary>
    /// Gets or sets the unspent champion skill points of the attack skills (one per level up to
    /// <see cref="MobaSkills.AttackPointsMaxLevel"/>; the champion starts with the one of level 1).
    /// </summary>
    public int SkillPoints { get; set; } = 1;

    /// <summary>Gets or sets the unspent points of the class buffs (earned at the levels of <see cref="MobaSkills.BuffPointLevels"/>).</summary>
    public int BuffPoints { get; set; }

    /// <summary>Gets or sets a value indicating whether the champion commands its summon (control mode of the Elf's creature).</summary>
    public bool SummonControl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the summon was released where it stands: it keeps its post (fights what comes near,
    /// does not follow the champion) until the champion calls it back.
    /// </summary>
    public bool SummonStay { get; set; }

    /// <summary>Gets or sets the level (1-10) of the Elf's creature; it grows with what it kills and is kept while the match lasts.</summary>
    public int SummonLevel { get; set; } = 1;

    /// <summary>Gets or sets the kill points the creature collected (they decide its level).</summary>
    public int SummonPoints { get; set; }

    /// <summary>Gets or sets the golden monsters of the invasion this champion killed with the last hit.</summary>
    public int GoldenKills { get; set; }

    /// <summary>Gets or sets the kills of this match.</summary>
    public int Kills { get; set; }

    /// <summary>Gets or sets the champion kills without dying (see <see cref="MobaPk"/>).</summary>
    public int KillStreak { get; set; }

    /// <summary>Gets or sets the deaths of this match.</summary>
    public int Deaths { get; set; }

    /// <summary>Gets or sets the assists of this match.</summary>
    public int Assists { get; set; }

    /// <summary>Gets or sets the champion's team.</summary>
    public MobaTeam Team { get; set; } = MobaTeam.None;

    /// <summary>
    /// Gets or sets the map instance this champion's match is played on, or <see langword="null"/> for the arena
    /// the game server hosts for everybody (the <c>/moba</c> test shortcut).
    /// </summary>
    public GameMap? Arena { get; set; }

    /// <summary>Gets or sets a value indicating whether the champion was already placed at its base when the match was entered.</summary>
    public bool Placed { get; set; }

    /// <summary>Gets or sets the respawn wait of the champion's latest death (for the notice to the player).</summary>
    public TimeSpan LastRespawnDelay { get; set; }

    /// <summary>Gets or sets a value indicating whether the loadout window was already opened for the champion in this match.</summary>
    public bool LoadoutOffered { get; set; }

    /// <summary>Gets or sets the gold the champion earned in this match (what the results screen shows).</summary>
    public long GoldEarned { get; set; }

    /// <summary>Gets or sets the minions and jungle monsters the champion last-hit.</summary>
    public int CreepScore { get; set; }

    /// <summary>Gets or sets the damage the champion dealt to other champions.</summary>
    public long DamageDealt { get; set; }

    /// <summary>Gets or sets the damage the champion took from other champions.</summary>
    public long DamageTaken { get; set; }

    /// <summary>Gets or sets the UTC instant of the champion's last sign of life (see <see cref="MobaAfk"/>).</summary>
    public DateTime LastInputUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Gets or sets how far the anti-AFK escalation of this champion has gone.</summary>
    public MobaAfkStage AfkStage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the champion is parked: its human commands a team in the commanders mode, so the body
    /// stands invisible in its base, cannot be attacked or targeted and is exempt from the anti-AFK (see <see cref="MobaCommanderBody"/>).
    /// </summary>
    public bool Parked { get; set; }

    /// <summary>Gets or sets the session (player object) which was parked, so a reconnected session is parked again.</summary>
    public Player? ParkedSession { get; set; }

    /// <summary>Gets the skill cooldowns: skill number mapped to the UTC instant it is usable again.</summary>
    public Dictionary<short, DateTime> SkillCooldowns { get; } = new();

    /// <summary>Gets the casts left in the window of the attacks of the Blade Knight family (see <see cref="MobaCooldowns.CastsPerWindow"/>).</summary>
    public Dictionary<short, int> SkillUses { get; } = new();

    /// <summary>Gets the cast-grace window ends: skill number mapped to the UTC instant the window closes.</summary>
    public Dictionary<short, DateTime> SkillGraceEnds { get; } = new();

    /// <summary>
    /// Gets or sets the ghost which stands in the arena for this champion while its human is
    /// disconnected, or <see langword="null"/> while the human is connected.
    /// </summary>
    public Player? Ghost { get; set; }

    /// <summary>
    /// Gets or sets the preparation of the <see cref="Ghost"/>, which takes a while for a champion who was dead when
    /// its player left.
    /// </summary>
    public Task? PendingGhost { get; set; }

    /// <summary>
    /// Gets or sets the teammate who controls this champion while its player is away (see <see cref="MobaPuppet"/>); only a
    /// <see cref="MobaGhostPlayer"/> can be controlled, so it is <see langword="null"/> for a champion with a player.
    /// </summary>
    public Player? Controller { get; set; }
}

/// <summary>
/// A snapshot of a champion's body: current health, mana, shield and AG, and whether it is alive.
/// Used to hand the body from a disconnecting session to its ghost and back, so a reconnect
/// neither heals nor kills.
/// </summary>
/// <param name="Health">The current health.</param>
/// <param name="Mana">The current mana.</param>
/// <param name="Shield">The current shield.</param>
/// <param name="Ability">The current ability gauge.</param>
public readonly record struct MobaVitals(float Health, float Mana, float Shield, float Ability)
{
    /// <summary>
    /// Captures the vitals of a player, or <see langword="null"/> if it has no attributes.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The vitals.</returns>
    public static MobaVitals? Capture(Player player)
    {
        if (player.Attributes is not { } a)
        {
            return null;
        }

        return new MobaVitals(a[Stats.CurrentHealth], a[Stats.CurrentMana], a[Stats.CurrentShield], a[Stats.CurrentAbility]);
    }

    /// <summary>
    /// Writes the vitals onto a player, never above its maximum.
    /// </summary>
    /// <param name="player">The player.</param>
    public void ApplyTo(Player player)
    {
        if (player.Attributes is not { } a)
        {
            return;
        }

        a[Stats.CurrentHealth] = Math.Clamp(this.Health, 1f, Math.Max(1f, a[Stats.MaximumHealth]));
        a[Stats.CurrentMana] = Math.Clamp(this.Mana, 0f, a[Stats.MaximumMana]);
        a[Stats.CurrentShield] = Math.Clamp(this.Shield, 0f, a[Stats.MaximumShield]);
        a[Stats.CurrentAbility] = Math.Clamp(this.Ability, 0f, a[Stats.MaximumAbility]);
    }
}
