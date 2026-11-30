// <copyright file="MobaCastEffects.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Effects that fire when a MOBA champion casts a skill (from <c>TryConsumeForSkillAsync</c>):
/// a short recovery lock on heavy skills (wind-up telegraph), and a decaying temporary
/// shield on the defensive buff skills.
/// </summary>
public static class MobaCastEffects
{
    /// <summary>Heavy skills: number -> post-cast self-root in ms (you are exposed right after the big hit).</summary>
    private static readonly Dictionary<short, int> RecoveryLockMs = new()
    {
        [40] = 550,  // Nova
        [42] = 400,  // Rageful Blow
        [232] = 450, // Strike of Destruction
        [43] = 350,  // Death Stab
        [65] = 400,  // Electric Spike
        [237] = 500, // Gigantic Storm
    };

    /// <summary>Shield skills: number -> (shield as fraction of max HP, seconds it lasts).</summary>
    private static readonly Dictionary<short, (double MaxHpFraction, double Seconds)> ShieldSkills = new()
    {
        [27] = (0.18, 3.0), // Greater Defense
        [16] = (0.22, 3.0), // Soul Barrier
        [18] = (0.15, 3.0), // Defense (BK)
    };

    /// <summary>How long the Aegis barrier lasts.</summary>
    private static readonly TimeSpan AegisDuration = TimeSpan.FromSeconds(30);

    /// <summary>
    /// The Aegis barrier is shown with the client's "Spell of Protection" bubble (effect 0x22),
    /// so it doesn't look like the Soul Barrier or the Elf's green Greater Defense.
    /// </summary>
    private static readonly MagicEffectDefinition AegisDefinition = new() { Number = 0x22, InformObservers = true, StopByDeath = true };

    private static readonly ConditionalWeakTable<Player, ShieldState> Shields = new();

    private static readonly ConditionalWeakTable<Player, StrongBox<float>> AegisAmounts = new();

    private sealed class ShieldState
    {
        public SimpleElement? MaxElement;

        public DateTime ExpiresUtc;
    }

    /// <summary>
    /// The temporary max-SD currently granted on top of the level curve (skill shields + the Aegis barrier),
    /// so the permanent SD cap (<see cref="MobaItemCaps"/>) doesn't eat it.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns>The extra max SD, 0 if none.</returns>
    public static float TemporaryShieldOf(Player champion)
    {
        var total = 0f;
        if (Shields.TryGetValue(champion, out var state) && state.MaxElement is { } element)
        {
            total += element.Value;
        }

        if (AegisAmounts.TryGetValue(champion, out var aegis)
            && champion.MagicEffectList.ActiveEffects.ContainsKey(AegisDefinition.Number))
        {
            total += aegis.Value;
        }

        return total;
    }

    /// <summary>Applies the cast effects for one skill cast.</summary>
    /// <param name="champion">The casting champion.</param>
    /// <param name="skill">The skill that was cast.</param>
    public static async ValueTask OnCastAsync(Player champion, Skill skill)
    {
        var number = (short)skill.Number;

        if (champion is not MobaBotPlayer)
        {
            champion.Logger.LogInformation(
                "[MOBA-CAST] {Name} cast skill {Number} ({Skill}); shield skill: {IsShield}, equipped off-hand skill: {IsOffhand}.",
                champion.SelectedCharacter?.Name,
                number,
                skill.Name,
                MobaShieldSkills.IsShieldSkill(number),
                MobaShieldSkills.IsEquippedOffhandSkill(champion, skill));
        }

        if (RecoveryLockMs.TryGetValue(number, out var lockMs))
        {
            // A short self-stun AFTER the cast reads as wind-up / recovery frames.
            _ = DelayedSelfStunAsync(champion, TimeSpan.FromMilliseconds(lockMs));
        }

        if (ShieldSkills.TryGetValue(number, out var shield) && champion.Attributes is { } a)
        {
            var healPower = number is 26 or 27 ? MobaArchetype.HealPowerFactorOf(champion) : 1.0;
            var amount = (float)(a[Stats.MaximumHealth] * shield.MaxHpFraction * healPower);
            var state = Shields.GetOrCreateValue(champion);

            // Refresh: drop the previous grant first.
            RemoveShield(a, state);

            // MaximumShield is composable; CurrentShield is a raw value - set it directly.
            state.MaxElement = new SimpleElement(amount, AggregateType.AddRaw);
            a.AddElement(state.MaxElement, Stats.MaximumShield);
            a[Stats.CurrentShield] = Math.Min(a[Stats.MaximumShield], a[Stats.CurrentShield] + amount);
            state.ExpiresUtc = DateTime.UtcNow.AddSeconds(shield.Seconds);
        }

        // Casting the skill of the equipped shield (or the Summoner's book) raises the Aegis barrier.
        if (MobaShieldSkills.IsEquippedOffhandSkill(champion, skill) && TryArmBarrier(champion, number, champion.MobaClockUtc))
        {
            await ApplyAegisAsync(champion).ConfigureAwait(false);
            MobaPractice.NoteBarrier(champion);
        }
    }

    /// <summary>
    /// Whether this cast of the off-hand skill raises the barrier, once per cooldown of the barrier. The skill of a shield is limited by its own cooldown. The
    /// skill of a Summoner's book is one of its attacks, which can be cast far more often, so its barrier has a clock of its own with the cooldown of a shield of
    /// the same tier. That clock is kept under the number of the shield skill, which a Summoner never has, so whatever clears the cooldowns clears it too.
    /// </summary>
    /// <param name="champion">The casting champion.</param>
    /// <param name="castSkill">The number of the off-hand skill which was cast.</param>
    /// <param name="now">The time of the champion's clock.</param>
    /// <returns><see langword="true"/> if the barrier goes up.</returns>
    public static bool TryArmBarrier(Player champion, short castSkill, DateTime now)
    {
        if (castSkill == MobaShieldSkills.ShieldSkillNumber)
        {
            return true;
        }

        if (champion.MobaSkillCooldowns.TryGetValue(MobaShieldSkills.ShieldSkillNumber, out var readyAt) && readyAt > now)
        {
            return false;
        }

        var cooldown = MobaShieldSkills.CooldownOf(champion) * (1 - MobaCooldowns.ReductionOf(champion, MobaShieldSkills.ShieldSkillNumber));
        champion.MobaSkillCooldowns[MobaShieldSkills.ShieldSkillNumber] = now.Add(cooldown);
        return true;
    }

    /// <summary>
    /// The Aegis barrier fraction of max HP for an off-hand tier: T1 10 %, T2 15 %, T3 20 %,
    /// none without a shield / book (the barrier only exists through the shield's own skill).
    /// </summary>
    /// <param name="offhandTier">The tier of the equipped off-hand item, 0 for none.</param>
    /// <returns>The barrier as a fraction of the champion's maximum health.</returns>
    public static double AegisFractionOf(int offhandTier) => offhandTier switch
    {
        1 => 0.10,
        2 => 0.15,
        3 => 0.20,
        _ => 0,
    };

    private static async ValueTask ApplyAegisAsync(Player champion)
    {
        if (champion.Attributes is not { } a)
        {
            return;
        }

        var treeBonus = 1.0 + (MobaMasterTree.AegisTreeBonus * (MobaMasterTree.Fraction(champion, MobaTreeKind.Shield) ?? 0.0));
        var amount = (float)(a[Stats.MaximumHealth] * AegisFractionOf(MobaItemPower.OffhandTierOf(champion)) * treeBonus);
        if (champion.MagicEffectList.ActiveEffects.TryGetValue(AegisDefinition.Number, out var previous))
        {
            await previous.DisposeAsync().ConfigureAwait(false);
        }

        AegisAmounts.GetOrCreateValue(champion).Value = amount;
        var effect = new MagicEffect(AegisDuration, AegisDefinition, new MagicEffect.ElementWithTarget(new SimpleElement(amount, AggregateType.AddRaw), Stats.MaximumShield));
        await champion.MagicEffectList.AddEffectAsync(effect).ConfigureAwait(false);
        champion.Logger.LogInformation("[MOBA-AEGIS] {Name} raised the Aegis barrier: {Amount} SD, effect number {Number}.", champion.SelectedCharacter?.Name, amount, AegisDefinition.Number);
        a[Stats.CurrentShield] = Math.Min(a[Stats.MaximumShield], a[Stats.CurrentShield] + amount);

        // Registered after the list's own handler, so the barrier is already gone from MaximumShield here.
        effect.EffectTimeOut += _ =>
        {
            a[Stats.CurrentShield] = Math.Min(a[Stats.CurrentShield], a[Stats.MaximumShield]);
            return ValueTask.CompletedTask;
        };
    }

    /// <summary>Called from the match tick: expires temp shields whose timer has run out.</summary>
    /// <param name="gameContext">The game context.</param>
    public static async ValueTask TickAsync(IGameContext gameContext)
    {
        try
        {
            var now = DateTime.UtcNow;
            var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
            foreach (var champion in players.Where(p => p.IsMobaClone))
            {
                if (Shields.TryGetValue(champion, out var state)
                    && state.MaxElement is not null
                    && now >= state.ExpiresUtc
                    && champion.Attributes is { } a)
                {
                    RemoveShield(a, state);
                }
            }
        }
        catch
        {
            // best effort
        }
    }

    private static void RemoveShield(IAttributeSystem a, ShieldState state)
    {
        if (state.MaxElement is not null)
        {
            a.RemoveElement(state.MaxElement, Stats.MaximumShield);
            a[Stats.CurrentShield] = Math.Min(a[Stats.CurrentShield], a[Stats.MaximumShield]);
        }

        state.MaxElement = null;
    }

    private static async Task DelayedSelfStunAsync(Player champion, TimeSpan duration)
    {
        try
        {
            await Task.Delay(60).ConfigureAwait(false); // let the cast's own hit resolve first
            if (champion.IsAlive)
            {
                await MobaCc.StunAsync(champion, champion, duration).ConfigureAwait(false);
            }
        }
        catch
        {
            // best effort
        }
    }
}
