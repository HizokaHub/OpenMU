// <copyright file="MobaItemTraits.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The MOBA-only options of shop pieces (they have no native MU attribute), read straight off the
/// equipped items like <see cref="MobaItemPower"/>: the tier of the piece decides the size.
/// <list type="bullet">
/// <item><description>Weapon: <b>anti-heal</b> - hits cut the healing the target receives (10 / 20 / 30 %) for a few seconds.</description></item>
/// <item><description>Armor and pants: <b>crowd-control resistance</b> (5 / 10 / 15 % each, so up to 30 %).</description></item>
/// <item><description>Gloves and boots: <b>cooldown reduction</b> (6 / 12 / 20 % each, so up to 40 %; with a T3 shield 65 %).</description></item>
/// <item><description>Off-hand (shield / book): up to four options by tier - T1 CC resistance 10 %; T2 CC 15 % and
/// cooldown reduction 15 %; T3 all four (CC 20 %, cooldown 25 %, assist gold 10 %, passive gold 10 %). Shields
/// dropped by creeps carry 1 (70 %) or 2 (30 %) random ones of the four at the size of their tier.</description></item>
/// <item><description>Accessories (2026-11-12): rings are offensive or tank, pendants resources (passive gold in tiers 1 and 2: 5 / 10 %) or utility; see <see cref="MobaArchetype.AccessoryBonusesOf"/>. Tier 3 pieces have no gold (the loadout is nearly complete by then).</description></item>
/// </list>
/// </summary>
public static class MobaItemTraits
{
    /// <summary>Seconds a hit of an anti-heal weapon keeps the target's healing reduced.</summary>
    public const double AntiHealSeconds = 3;

    private static readonly double[] AntiHealByTier = { 0, 0.10, 0.20, 0.30 };
    private static readonly double[] CcResistByTier = { 0, 0.05, 0.10, 0.15 };
    private static readonly double[] CooldownByTier = { 0, 0.06, 0.12, 0.20 };
    // Gold bonuses only exist in tiers 1 and 2 (2026-10-25): at tier 3 the loadout is nearly complete and gold has nothing left to buy.
    private static readonly double[] GoldByTier = { 0, 0.05, 0.10, 0 };
    private static readonly double[] SdPierceByTier = { 0, 0.05, 0.10, 0.15 };
    private static readonly double[] SdBypassByTier = { 0, 0.03, 0.06, 0.10 };
    private static readonly double[] SdGuardByTier = { 0, 0.02, 0.04, 0.06 };

    /// <summary>Highest total CC resistance (armor + pants + shield).</summary>
    public const double MaxCcResist = 0.50;

    /// <summary>Highest total cooldown reduction (gloves + boots + shield).</summary>
    public const double MaxCooldownReduction = 0.65;

    /// <summary>The tooltip kind of the AG regeneration of the accessories (whole percent), which pays the Teleport of the Soul Master.</summary>
    public const byte GaugeRegenKind = 14;

    private const byte KindCc = 2;
    private const byte KindCooldown = 3;
    private const byte KindAssistGold = 4;
    private const byte KindPassiveGold = 5;

    private static readonly byte[] ShieldKinds = { KindCc, KindCooldown, KindAssistGold, KindPassiveGold };

    // Size of each shield option by tier (index 1..3). The cooldown of T1 and the gold of T1 / T2 only appear on drops.
    private static readonly double[] ShieldCcByTier = { 0, 0.10, 0.15, 0.20 };
    private static readonly double[] ShieldCooldownByTier = { 0, 0.05, 0.15, 0.25 };
    private static readonly double[] ShieldGoldByTier = { 0, 0.05, 0.08, 0 };

    private static readonly ConditionalWeakTable<Player, AntiHealState> AntiHeals = new();

    private static readonly ConditionalWeakTable<Item, ShieldOptionSet> RolledShields = new();

    private static readonly object ShieldLock = new();

    private static readonly Dictionary<(ushort Type, byte Level, byte OptionLevel, bool Luck, byte Excellent), (byte Kind, byte Percent)[]> ShieldRegistry = new();

    private static GameConfiguration? _shieldsFor;

    private static IReadOnlyList<Views.Moba.MobaItemTrait>? _tooltipTraits;

    /// <summary>
    /// Gets the trait of every catalog item (client type, kind, percent), sent to the client for the tooltips.
    /// Kinds: 1 anti-heal, 2 CC resistance, 3 cooldown reduction, 4 assist gold, 5 passive gold.
    /// </summary>
    public static IReadOnlyList<Views.Moba.MobaItemTrait> TooltipTraits => _tooltipTraits ??= BuildTooltipTraits();

    /// <summary>The fraction of healing a weapon hit removes.</summary>
    /// <param name="champion">The attacking champion.</param>
    /// <returns>0..0.30.</returns>
    public static double AntiHealOf(Player champion)
        => MobaF10Probe.Of(champion, "arma:anticura") * AntiHealByTier[Math.Max(
            MobaItemPower.TierIn(champion, InventoryConstants.RightHandSlot, MobaShopCategory.Weapons),
            MobaItemPower.TierIn(champion, InventoryConstants.LeftHandSlot, MobaShopCategory.Weapons))];

    /// <summary>
    /// SD piercing of the weapon: how much less of a hit goes to the victim's shield (the native 90 % ratio drops by this).
    /// </summary>
    /// <param name="champion">The attacking champion.</param>
    /// <returns>0..0.15.</returns>
    public static double SdPierceOf(Player champion)
        => MobaF10Probe.Of(champion, "arma:perforaSD") * SdPierceByTier[Math.Max(
            MobaItemPower.TierIn(champion, InventoryConstants.RightHandSlot, MobaShopCategory.Weapons),
            MobaItemPower.TierIn(champion, InventoryConstants.LeftHandSlot, MobaShopCategory.Weapons))];

    /// <summary>Chance of a hit to ignore the victim's shield altogether (wings).</summary>
    /// <param name="champion">The attacking champion.</param>
    /// <returns>0..0.10.</returns>
    public static double SdBypassOf(Player champion)
        => MobaF10Probe.Of(champion, "alas:saltaSD") * SdBypassByTier[MobaItemPower.TierIn(champion, InventoryConstants.WingsSlot, MobaShopCategory.Wings)];

    /// <summary>How much more of a hit the shield of the champion takes (armor and pants), up to 12 %.</summary>
    /// <param name="champion">The defending champion.</param>
    /// <returns>0..0.12.</returns>
    public static double SdGuardOf(Player champion)
        => MobaF10Probe.Of(champion, "pieza:guardaSD")
           * (SdGuardByTier[MobaItemPower.TierIn(champion, InventoryConstants.ArmorSlot, MobaShopCategory.Sets)]
              + SdGuardByTier[MobaItemPower.TierIn(champion, InventoryConstants.PantsSlot, MobaShopCategory.Sets)]);

    /// <summary>The crowd-control duration reduction of the armor and pants.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>0..0.30.</returns>
    public static double CcResistOf(Player champion)
        => MobaF10Probe.Of(champion, "pieza:resisteCC") * Math.Min(
            MaxCcResist,
            CcResistByTier[MobaItemPower.TierIn(champion, InventoryConstants.ArmorSlot, MobaShopCategory.Sets)]
            + CcResistByTier[MobaItemPower.TierIn(champion, InventoryConstants.PantsSlot, MobaShopCategory.Sets)]
            + ShieldOptionOf(champion, KindCc)
            + MobaBuffPower.CcResistBonusOf(champion));

    /// <summary>The skill cooldown reduction of the gloves and boots.</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>0..0.65.</returns>
    public static double CooldownReductionOf(Player champion)
        => Math.Min(
            MaxCooldownReduction,
            CooldownByTier[MobaItemPower.TierIn(champion, InventoryConstants.GlovesSlot, MobaShopCategory.Sets)]
            + CooldownByTier[MobaItemPower.TierIn(champion, InventoryConstants.BootsSlot, MobaShopCategory.Sets)]
            + ShieldOptionOf(champion, KindCooldown)
            + MobaArchetype.TotalOf(champion, MobaArchetypeTrait.Cooldown));

    /// <summary>The extra gold from assists (only the shields give it since 2026-11-12: the rings are combat pieces now).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>0..0.10.</returns>
    public static double AssistGoldBonusOf(Player champion)
        => ShieldOptionOf(champion, KindAssistGold);

    /// <summary>The extra passive gold (the "resources" pendant of tiers 1 and 2, and the shields).</summary>
    /// <param name="champion">The champion.</param>
    /// <returns>0..0.20.</returns>
    public static double PassiveGoldBonusOf(Player champion)
        => PendantGoldOf(champion) + ShieldOptionOf(champion, KindPassiveGold);

    private static double PendantGoldOf(Player champion)
    {
        if (champion.Inventory?.Items.FirstOrDefault(i => i.ItemSlot == InventoryConstants.PendantSlot) is not { Definition: { } pendant })
        {
            return 0;
        }

        var entry = MobaShopCatalog.Entries.FirstOrDefault(e => e.Category == MobaShopCategory.Accessories && e.Group == pendant.Group && e.Number == pendant.Number);
        return entry is { Variant: MobaShopVariant.Sustain } ? GoldByTier[(int)entry.Tier] : 0;
    }

    /// <summary>Gets the shield options of every known shield / book (shop ones and rolled drops), for the client tooltips.</summary>
    public static IReadOnlyCollection<Views.Moba.MobaShieldOption> ShieldOptionTable
    {
        get
        {
            lock (ShieldLock)
            {
                return ShieldRegistry
                    .Select(e => new Views.Moba.MobaShieldOption(e.Key.Type, e.Key.Level, e.Key.OptionLevel, e.Key.Luck, e.Key.Excellent, e.Value))
                    .ToList();
            }
        }
    }

    /// <summary>Registers the options the shop shields / books are sold with (by tier), once per configuration.</summary>
    /// <param name="configuration">The game configuration.</param>
    public static void EnsureShopShieldOptions(GameConfiguration configuration)
    {
        lock (ShieldLock)
        {
            if (ReferenceEquals(_shieldsFor, configuration))
            {
                return;
            }

            foreach (var entry in MobaShopCatalog.Entries.Where(e => e.Category == MobaShopCategory.Offhand))
            {
                if (configuration.Items.FirstOrDefault(d => d.Group == entry.Group && d.Number == entry.Number) is { } definition)
                {
                    var item = MobaShop.CreateItem(definition, entry);
                    ShieldRegistry.TryAdd(KeyOf(item), DefaultShieldOptions((int)entry.Tier, entry.Variant));
                }
            }

            _shieldsFor = configuration;
        }
    }

    /// <summary>
    /// Rolls the options of a shield / book dropped by a creep: 1 option (70 %) or 2 (30 %) of the four, at the
    /// size of the item tier. Items are identified by the client by their properties, so if another shield
    /// with the same properties already has options, this one takes the same ones (the tooltips stay right).
    /// </summary>
    /// <param name="item">The dropped item.</param>
    /// <param name="tier">The tier of the item.</param>
    /// <returns><c>true</c> if a new entry was added to the <see cref="ShieldOptionTable"/> (clients must be told).</returns>
    public static bool AssignDropOptions(Item item, MobaShopTier tier)
    {
        var key = KeyOf(item);
        lock (ShieldLock)
        {
            if (ShieldRegistry.TryGetValue(key, out var existing))
            {
                RolledShields.AddOrUpdate(item, new ShieldOptionSet(existing));
                return false;
            }

            var count = Rand.NextRandomBool(0.7) ? 1 : 2;
            var kinds = ShieldKinds.Where(k => SizeOf(k, (int)tier) > 0).OrderBy(_ => Rand.NextDouble()).Take(count).OrderBy(k => k).ToArray();
            var options = kinds.Select(k => (k, SizeOf(k, (int)tier))).ToArray();
            ShieldRegistry[key] = options;
            RolledShields.AddOrUpdate(item, new ShieldOptionSet(options));
            return true;
        }
    }

    private static (ushort Type, byte Level, byte OptionLevel, bool Luck, byte Excellent) KeyOf(Item item)
        => ((ushort)(((item.Definition?.Group ?? 0) * 512) + (item.Definition?.Number ?? 0)),
            item.Level,
            (byte)MobaShop.OptionLevelOf(item),
            MobaShop.HasLuck(item),
            (byte)MobaShop.ExcellentCountOf(item));

    private static byte SizeOf(byte kind, int tier)
        => (byte)Math.Round(100 * kind switch
        {
            KindCc => ShieldCcByTier[tier],
            KindCooldown => ShieldCooldownByTier[tier],
            _ => ShieldGoldByTier[tier],
        });

    // 2026-11-12: a shop shield carries one option by role: resistance to control (Bulwark) or cooldown reduction (Utility); the Summoner books are
    // offensive (no shield option, the bonus is a piece bonus), defensive (control resistance) or all of it (control resistance + cooldown).
    private static (byte Kind, byte Percent)[] DefaultShieldOptions(int tier, MobaShopVariant role)
    {
        var kinds = role switch
        {
            MobaShopVariant.Bulwark => new[] { KindCc },
            MobaShopVariant.Utility => new[] { KindCooldown },
            MobaShopVariant.Standard => new[] { KindCc, KindCooldown },
            _ => Array.Empty<byte>(),
        };
        return kinds.Select(k => (k, SizeOf(k, tier))).Where(o => o.Item2 > 0).ToArray();
    }

    /// <summary>The size (fraction) of one shield option of the champion's equipped off-hand item.</summary>
    private static double ShieldOptionOf(Player champion, byte kind)
    {
        // The shield / book is looked up in both hands (it sits in slot 1; see MobaItemPower.OffhandOf).
        if (MobaItemPower.OffhandOf(champion) is not var (item, entry))
        {
            return 0;
        }

        var options = RolledShields.TryGetValue(item, out var rolled) ? rolled.Options : DefaultShieldOptions((int)entry.Tier, entry.Variant);
        return options.Where(o => o.Kind == kind).Sum(o => o.Percent / 100.0);
    }

    /// <summary>Marks the victim of an anti-heal hit.</summary>
    /// <param name="attacker">The attacking champion.</param>
    /// <param name="victim">The victim.</param>
    public static void ApplyAntiHeal(Player attacker, Player victim)
    {
        var fraction = AntiHealOf(attacker);
        if (fraction <= 0)
        {
            return;
        }

        var state = AntiHeals.GetOrCreateValue(victim);
        state.Fraction = Math.Max(state.Fraction, fraction);
        state.UntilUtc = DateTime.UtcNow.AddSeconds(AntiHealSeconds);
    }

    /// <summary>Scales an amount of healing the champion is about to receive by its active anti-heal.</summary>
    /// <param name="target">The healed champion (anything but a MOBA champion is returned unchanged).</param>
    /// <param name="amount">The healing amount.</param>
    /// <returns>The reduced healing.</returns>
    public static double ScaleHealing(IAttackable? target, double amount)
    {
        if (target is Player { IsMobaClone: true } champion
            && AntiHeals.TryGetValue(champion, out var state)
            && DateTime.UtcNow < state.UntilUtc)
        {
            return amount * (1 - state.Fraction);
        }

        return amount;
    }

    private static List<Views.Moba.MobaItemTrait> BuildTooltipTraits()
    {
        var traits = new Dictionary<(ushort Type, byte Kind), Views.Moba.MobaItemTrait>();
        foreach (var entry in MobaShopCatalog.Entries)
        {
            var tier = (int)entry.Tier;
            var type = (ushort)((entry.Group * 512) + entry.Number);
            (byte Kind, double[] Table)? trait = entry.Category switch
            {
                MobaShopCategory.Weapons when entry.Quantity == 1 => (1, AntiHealByTier),
                MobaShopCategory.Sets or MobaShopCategory.SetsSustain when entry.Group is 8 or 9 => (2, CcResistByTier),
                MobaShopCategory.Sets or MobaShopCategory.SetsSustain when entry.Group is 10 or 11 => (3, CooldownByTier),
                MobaShopCategory.Accessories when entry.Variant == MobaShopVariant.Sustain => (KindPassiveGold, GoldByTier),
                _ => null,
            };

            if (trait is { } t && t.Table[tier] > 0)
            {
                traits.TryAdd((type, t.Kind), new Views.Moba.MobaItemTrait(type, t.Kind, (byte)Math.Round(t.Table[tier] * 100)));
            }

            if (entry.Category == MobaShopCategory.Accessories && MobaBlink.AccessoryBonusOf(tier) > 0)
            {
                traits.TryAdd((type, GaugeRegenKind), new Views.Moba.MobaItemTrait(type, GaugeRegenKind, (byte)Math.Round(MobaBlink.AccessoryBonusOf(tier) * 100)));
            }

            foreach (var archetype in ArchetypeTraitsOf(entry))
            {
                traits.TryAdd((type, archetype.Kind), archetype);
            }
        }

        return traits.Values.ToList();
    }

    // The bonuses of the archetype of the piece (kinds 6-13, in tenths of a percent): what the piece gives to the class it is sold to.
    private static IEnumerable<Views.Moba.MobaItemTrait> ArchetypeTraitsOf(MobaShopEntry entry)
    {
        const double TenthsPerFraction = 1000.0;
        if (entry.Category is MobaShopCategory.Accessories or MobaShopCategory.Offhand)
        {
            var accessoryType = (ushort)((entry.Group * 512) + entry.Number);
            foreach (var (kind, value) in entry.Category == MobaShopCategory.Offhand ? MobaArchetype.OffhandBonusesOf(entry.Variant, (int)entry.Tier) : MobaArchetype.AccessoryBonusesOf(entry.Variant, (int)entry.Tier))
            {
                yield return new Views.Moba.MobaItemTrait(accessoryType, (byte)kind, (byte)Math.Min(byte.MaxValue, Math.Round(value * TenthsPerFraction)));
            }

            yield break;
        }

        if (entry.Families is not { Length: > 0 } families
            || entry.Category is not (MobaShopCategory.Sets or MobaShopCategory.SetsSustain or MobaShopCategory.Weapons)
            || (entry.Category == MobaShopCategory.Weapons && entry.Quantity != 1))
        {
            yield break;
        }

        var family = families[0];
        var isWeapon = entry.Category == MobaShopCategory.Weapons;
        var key = isWeapon ? MobaArchetype.WeaponKey : entry.Group;
        var profile = isWeapon ? MobaArchetype.WeaponProfileOf(family, entry.Group, entry.Number) : MobaArchetype.SetProfileOf(family, entry.Number);
        var type = (ushort)((entry.Group * 512) + entry.Number);
        foreach (var (kind, value) in MobaArchetype.PieceBonusesOf(family, key, (int)entry.Tier, profile))
        {
            yield return new Views.Moba.MobaItemTrait(type, (byte)kind, (byte)Math.Min(byte.MaxValue, Math.Round(value * TenthsPerFraction)));
        }
    }

    private sealed class ShieldOptionSet
    {
        public ShieldOptionSet((byte Kind, byte Percent)[] options) => this.Options = options;

        public (byte Kind, byte Percent)[] Options { get; }
    }

    private sealed class AntiHealState
    {
        public double Fraction;

        public DateTime UntilUtc;
    }
}
