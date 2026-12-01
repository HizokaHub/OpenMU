// <copyright file="MobaItemCaps.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Hard caps on the item-boostable attributes that don't already have a knob of their own
/// (max HP/mana%) so stacking gear can't run away with them - crit and
/// "excellent hit" chance are capped inline in <see cref="MobaCombatStats"/> /
/// <see cref="AttackableExtensions"/> instead, since those already roll through a single
/// read point. Attack speed is not capped here: it comes from <see cref="MobaAttackSpeed"/> (the cap of 70 on the native stat did not work, because the
/// stat has a maximum of 200 of its own and the compensation was computed on the already limited value). These don't (max HP/mana are aggregated live by the
/// attribute system from every equipped piece + buff), so the cap is re-applied every MOBA
/// tick (see <see cref="MobaPassives.TickAsync"/>): read the champion's current aggregated
/// value and, if over the cap, top up a single compensating AddRaw element (replaced every
/// time, never stacked) to pull it back down - the same idiom as <see cref="MobaFrenzyPassive"/>.
/// First-pass numbers; tune with <c>/mobabotfight</c>.
/// </summary>
public static class MobaItemCaps
{
    /// <summary>Hard cap on the attack speed BONUS (pieces, pets, auras, masteries) counted by <see cref="MobaF10Ledger.HitRateRatio"/>.</summary>
    public const float MaxAttackSpeedBonus = 70f;

    /// <summary>
    /// Hard cap on how far items may push max HP / mana above the champion-level curve
    /// (<see cref="MobaProgression"/>), e.g. 1.20 = the curve's value +20%.
    /// </summary>
    public const float MaxResourceMultiplier = 1.20f;

    /// <summary>Hard cap on the mana usage reduction of the master tree.</summary>
    public const float MaxManaUsageReduction = 0.40f;

    private static readonly ConditionalWeakTable<Player, State> States = new();

    /// <summary>Re-applies the caps for one champion. Cheap; called from the MOBA tick.</summary>
    /// <param name="champion">The champion.</param>
    public static void Apply(Player champion)
    {
        if (!champion.IsMobaClone || champion.Attributes is not { } attributes)
        {
            return;
        }

        var state = States.GetOrCreateValue(champion);
        CapAttribute(attributes, Stats.ManaUsageReduction, MaxManaUsageReduction, ref state.ManaUsageElement);

        if (MobaF10.Enabled)
        {
            // F10: life and SD are PINNED to the model's value (up or down): every life source counts, there is no +20 % cap.
            // Swell Life is on top of the model's life: without it in the target, the pin would take it away again.
            var target = MobaF10.HealthOf(champion);
            var life = target + MobaBuffPower.TemporaryLifeOf(champion);
            PinAttribute(attributes, Stats.MaximumHealth, life, ref state.HealthElement, Stats.CurrentHealth);
            PinAttribute(attributes, Stats.MaximumShield, (target * MobaProgression.ShieldPerHealth) + MobaCastEffects.TemporaryShieldOf(champion), ref state.ShieldElement, Stats.CurrentShield);
            attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.CurrentShield], attributes[Stats.MaximumShield]);
            var manaCap = MobaProgression.ManaAt(champion.MobaLevel) * MaxResourceMultiplier;
            CapAttribute(attributes, Stats.MaximumMana, manaCap, ref state.ManaElement, Stats.CurrentMana);
            return;
        }

        var (hpMul, _) = MobaProgression.RoleTilt(MobaPassives.FamilyOf(champion));
        var maxHealthCap = (MobaProgression.HealthAt(champion.MobaLevel) * hpMul * MaxResourceMultiplier) + MobaBuffPower.TemporaryLifeOf(champion);
        CapAttribute(attributes, Stats.MaximumHealth, maxHealthCap, ref state.HealthElement, Stats.CurrentHealth);

        // SD is pinned to the level curve on level-up, but the native formula adds the invested stat
        // points afterwards (a Lv3 clone had 7,300 SD on 7,200 HP): re-cap it every tick, leaving room
        // for the temporary Aegis / skill barrier.
        var maxShieldCap = (MobaProgression.ShieldAt(champion.MobaLevel) * hpMul * MaxResourceMultiplier) + MobaCastEffects.TemporaryShieldOf(champion);
        CapAttribute(attributes, Stats.MaximumShield, maxShieldCap, ref state.ShieldElement, Stats.CurrentShield);
        attributes[Stats.CurrentShield] = Math.Min(attributes[Stats.CurrentShield], attributes[Stats.MaximumShield]);

        var maxManaCap = MobaProgression.ManaAt(champion.MobaLevel) * MaxResourceMultiplier;
        CapAttribute(attributes, Stats.MaximumMana, maxManaCap, ref state.ManaElement, Stats.CurrentMana);
    }

    /// <summary>Like <see cref="CapAttribute"/> but the value is set to the target in both directions (F10).</summary>
    private static void PinAttribute(IAttributeSystem attributes, AttributeDefinition stat, float target, ref IElement? tracked, AttributeDefinition currentStat)
    {
        var savedCurrent = attributes[currentStat];
        var savedMax = Math.Max(attributes[stat], 1f);
        if (tracked is { } previous)
        {
            attributes.RemoveElement(previous, stat);
            tracked = null;
        }

        var current = attributes[stat];
        var delta = target - current;
        if (Math.Abs(delta) > 0.5f)
        {
            var element = new SimpleElement(delta, AggregateType.AddRaw);
            attributes.AddElement(element, stat);
            var effect = attributes[stat] - current;
            if (Math.Abs(attributes[stat] - target) > 0.5f && Math.Abs(effect) > 0.001f && Math.Sign(effect) == Math.Sign(delta))
            {
                // a multiplier on the stat amplifies the flat element: rescale it so the final value lands on the target
                attributes.RemoveElement(element, stat);
                element = new SimpleElement(delta * (delta / effect), AggregateType.AddRaw);
                attributes.AddElement(element, stat);
            }

            tracked = element;
        }

        // keep the same life PERCENTAGE when the maximum moves (the current value is clamped by the transient maximum otherwise)
        attributes[currentStat] = Math.Min(attributes[stat], Math.Max(savedCurrent, savedCurrent * attributes[stat] / savedMax));
    }

    private static void CapAttribute(IAttributeSystem attributes, AttributeDefinition stat, float cap, ref IElement? tracked, AttributeDefinition? currentStat = null)
    {
        // Removing and re-adding the compensating element drops the maximum for an instant (the first try even overshoots far below the cap),
        // and Player.OnAttributeValueChanged clamps the current value to that transient maximum for good: with T3 gear every champion
        // lost most of its life in the first second. The current value is saved and put back (never above the final maximum).
        var savedCurrent = currentStat is null ? 0f : attributes[currentStat];
        try
        {
            CapAttributeCore(attributes, stat, cap, ref tracked);
        }
        finally
        {
            if (currentStat is not null && attributes[currentStat] < savedCurrent)
            {
                attributes[currentStat] = Math.Min(savedCurrent, attributes[stat]);
            }
        }
    }

    private static void CapAttributeCore(IAttributeSystem attributes, AttributeDefinition stat, float cap, ref IElement? tracked)
    {
        if (tracked is { } previous)
        {
            attributes.RemoveElement(previous, stat);
            tracked = null;
        }

        var current = attributes[stat];
        if (current > cap)
        {
            var delta = cap - current;
            var element = new SimpleElement(delta, AggregateType.AddRaw);
            attributes.AddElement(element, stat);

            // A flat AddRaw element is amplified when the stat also has a multiplier (e.g. an
            // Elf's max HP), so the clamp would overshoot far below the cap (even negative).
            // Measure what it really did and rescale it so the final value lands on the cap.
            var effect = attributes[stat] - current;
            if (Math.Abs(attributes[stat] - cap) > 0.5f && effect < -0.001f)
            {
                attributes.RemoveElement(element, stat);
                element = new SimpleElement(delta * (delta / effect), AggregateType.AddRaw);
                attributes.AddElement(element, stat);
            }

            tracked = element;
        }
    }

    private sealed class State
    {
        public IElement? HealthElement;

        public IElement? ManaElement;

        public IElement? ShieldElement;

        public IElement? ManaUsageElement;
    }
}
