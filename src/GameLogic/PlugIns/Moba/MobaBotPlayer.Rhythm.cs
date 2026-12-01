// <copyright file="MobaBotPlayer.Rhythm.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// The attack clock of the bots (see <see cref="MobaAttackRhythm"/>). The brain still thinks every <see cref="TickInterval"/> (target, movement, shop...);
/// between two thoughts a short pulse only lands the blows which come due on the target the brain is already fighting.
/// </summary>
public sealed partial class MobaBotPlayer
{
    /// <summary>How often the bot wakes up to look at its attack clock. It must stay well under <see cref="MobaAttackRhythm.MaxCarry"/>.</summary>
    private static readonly TimeSpan PulseInterval = TimeSpan.FromMilliseconds(20);

    private readonly MobaAttackRhythm _rhythm = new();

    private DateTime _nextThinkUtc;

    /// <summary>The target the last thought of the brain was fighting from attack range, and that range; <see langword="null"/> if it was doing anything else.</summary>
    private IAttackable? _engagedTarget;

    private double _engagedRange;

    /// <summary>A ranged champion takes one step back per cycle, after its basic attack.</summary>
    private bool _kiteReady;

    private DateTime? _beatClockUtc;

    /// <summary>Gets the time the cooldowns and the rotation run on: the scheduled time of the blow being landed, or the real time.</summary>
    public override DateTime MobaClockUtc => this._beatClockUtc ?? DateTime.UtcNow;

    private double AttackSpeedFactor() => MobaAttackSpeed.FactorOf(this);

    private async ValueTask<bool> TryBeatAsync(IAttackable target, DateTime now, double speedFactor)
    {
        if (this._rhythm.TryTake(now, speedFactor) is not { } beat)
        {
            return false;
        }

        if (this.DuelMode)
        {
            if (this.DuelCadence[2] == 0)
            {
                this.DuelCadence[5] = (now - this.DuelFightStartUtc).TotalMilliseconds;
            }

            this.DuelCadence[2]++;
            this.DuelCadence[3] += beat.Late.TotalMilliseconds;
            this.DuelCadence[4] += beat.Late > MobaAttackRhythm.MaxCarry ? 1 : 0;
        }

        if (beat.IsAction)
        {
            this.EngageNote("attacking", target);
            await this.CastOnClockAsync(target, beat).ConfigureAwait(false);
        }
        else if (!this.DuelMode || !this.HasAttackReady(this.MobaClockUtc))
        {
            // The balance does not count on weaving basic attacks between skills (2026-11-30: a person with the mouse of this client does not do it). A duelist
            // only hits with the basic when it has no attack to cast, which is what happens at the low levels, with one or two skills on cooldown.
            this._kiteReady = true;
            this.EngageNote("weaving basic between skills", target);
            await target.AttackByAsync(this, null, false).ConfigureAwait(false);
        }

        return true;
    }

    private bool HasAttackReady(DateTime now)
        => this.SelectedCharacter?.LearnedSkills.Any(s => s.Skill is { } sk
               && (int)sk.SkillType <= (int)MUnique.OpenMU.DataModel.Configuration.SkillType.AreaSkillExplicitTarget
               && !MobaSkills.IsBuff((short)sk.Number)
               && !MobaSkills.IsInactive(this, s)
               && !MobaCooldowns.IsOnCooldown(this, sk.Number, now)) == true;

    private async ValueTask CastOnClockAsync(IAttackable target, MobaAttackBeat beat)
    {
        this._beatClockUtc = beat.AtUtc;
        try
        {
            await this.CastNextOrAttackAsync(target).ConfigureAwait(false);
        }
        finally
        {
            this._beatClockUtc = null;
        }
    }

    /// <summary>A pulse between two thoughts: lands the due blow on the target of the last thought, if the champion can still hit it.</summary>
    private async ValueTask PulseAttackAsync(DateTime now)
    {
        if (this._engagedTarget is not { IsAlive: true } target
            || !this._rhythm.IsDue(now)
            || !this.IsAlive
            || this.Attributes is not { } a || a[Stats.IsStunned] > 0 || a[Stats.IsFrozen] > 0 || a[Stats.IsAsleep] > 0
            || (this.DuelMode && (this.DuelBuffing || !ReferenceEquals(this.DuelOpponent, target)))
            || MobaRecall.IsChanneling(this)
            || target.GetDistanceTo(this.Position) > this._engagedRange)
        {
            return;
        }

        await this.TryBeatAsync(target, now, this.AttackSpeedFactor()).ConfigureAwait(false);
    }
}
