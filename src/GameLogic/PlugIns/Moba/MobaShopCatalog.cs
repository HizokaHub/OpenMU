// <copyright file="MobaShopCatalog.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// The (provisional) MOBA shop catalog. Each class family gets a T1 / T2 / T3 progression
/// per category; the price of every item comes from <see cref="MobaShop.PriceOf"/>, never
/// from a hand-assigned value. Entries whose item definition doesn't exist are skipped.
/// </summary>
public static class MobaShopCatalog
{
    private const byte HelmGroup = 7;
    private const byte BootsGroup = 11;

    private static readonly MobaShopVariant[] SetVariantOrder =
    {
        MobaShopVariant.Standard, MobaShopVariant.Bulwark, MobaShopVariant.Aggressive, MobaShopVariant.Utility, MobaShopVariant.Sustain,
    };

    /// <summary>
    /// The item level of the first cape of the Dark Lord and of the Rage Fighter. MU has one cape for both of their first two tiers, so the level is what tells
    /// them apart: tier 1 is sold at this level and tier 2 at the maximum (2026-11-29; until then both were the very same item and counted as tier 1).
    /// </summary>
    public const byte FirstCapeLevel = 7;

    /// <summary>
    /// The catalog entry of an item. Entries which share group and number and differ in tier are told apart by the item level: the entry of that level, or else
    /// the one without a level of its own.
    /// </summary>
    /// <param name="group">The item group.</param>
    /// <param name="number">The item number.</param>
    /// <param name="level">The item level.</param>
    /// <param name="filter">An optional filter of the entries.</param>
    /// <returns>The entry, or <see langword="null"/>.</returns>
    public static MobaShopEntry? EntryOf(int group, int number, int level, Func<MobaShopEntry, bool>? filter = null)
    {
        var matches = Entries.Where(e => e.Group == group && e.Number == number && (filter is null || filter(e))).ToList();
        return matches.FirstOrDefault(e => e.Level == level) ?? matches.FirstOrDefault(e => e.Level is null) ?? matches.FirstOrDefault();
    }

    /// <summary>Units of a recovery potion sold per pack.</summary>
    public const byte PotionPackSize = 100;

    /// <summary>How many health potions (and how many mana potions) a bot buys when it has none left (the player chooses any quantity).</summary>
    public const byte BotPotionPurchase = 20;

    /// <summary>Item level of the recovery potions per tier (+7 / +8 / +9): each level adds recovery and shortens the recovery time.</summary>
    /// <param name="tier">The tier.</param>
    /// <returns>The item level.</returns>
    public static byte PotionLevelOf(MobaShopTier tier) => tier switch
    {
        MobaShopTier.T1 => 7,
        MobaShopTier.T2 => 8,
        _ => 9,
    };

    /// <summary>
    /// Gets the pages of the vendor menu, in menu order. A page is one merchant grid (8x15 = 120
    /// cells) and can share several catalog categories, each starting on its own row, top to
    /// bottom in the listed order. Cells used by the widest class (max over classes, plus the
    /// rows lost to starting each category on a fresh row): consumables + accessories about 40,
    /// pets + shields + wings about 70, weapons about 60, sets about 110.
    /// </summary>
    public static IReadOnlyList<MobaShopPage> Pages { get; } = new[]
    {
        new MobaShopPage("Consumibles y Accesorios", new[] { MobaShopCategory.Consumables, MobaShopCategory.Accessories }),
        new MobaShopPage("Armas", new[] { MobaShopCategory.Weapons }),
        new MobaShopPage("Sets - Tier 1", new[] { MobaShopCategory.Sets }, MobaShopTier.T1),
        new MobaShopPage("Sets - Tier 2", new[] { MobaShopCategory.Sets }, MobaShopTier.T2),
        new MobaShopPage("Sets - Tier 3", new[] { MobaShopCategory.Sets }, MobaShopTier.T3),
        new MobaShopPage("Mascotas, Escudos y Alas", new[] { MobaShopCategory.Wings, MobaShopCategory.Offhand, MobaShopCategory.Pets }, PackTogether: true),
    };

    /// <summary>The page of the first tier of sets (the pages of tier 2 and 3 follow).</summary>
    public const int FirstSetsPage = 2;

    /// <summary>The page which opens when the player talks to the vendor (the client starts on its "Para ti" tab, which needs any page open behind it).</summary>
    public const int DefaultPage = 0;

    /// <summary>The page of the weapons.</summary>
    public const int WeaponsPage = 1;

    /// <summary>The page of the wings (2026-11-12: it shares the last page with the pets and the shields).</summary>
    public const int WingsPage = 5;

    /// <summary>The page of the shields, the pets and the wings.</summary>
    public const int OffhandPage = 5;

    /// <summary>Gets all entries of the catalog.</summary>
    public static IReadOnlyList<MobaShopEntry> Entries { get; } = Build();

    private static IReadOnlyList<MobaShopEntry> Build()
    {
        var entries = new List<MobaShopEntry>();

        // Weapons (2026-11-12, approved by the user): nine different weapons per class, three per tier; in every tier the first is the balanced one
        // (Standard), the second the offensive one (Aggressive: crit + speed) and the third the resources one (Sustain: life / mana on kill). The Rage
        // Fighter has fewer weapons (gloves and maces) and gets 3 / 2 / 2.
        void Weapon(MobaFamily family, byte group, short number, MobaShopTier tier, MobaShopVariant variant)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Weapons, new[] { family }, group, number, tier, Variant: variant));

        // Wings are sold "full option" (max level, luck, +4 option and their one wing option),
        // one entry per wing and tier - no variants.
        void Wing(MobaFamily family, byte group, short number, MobaShopTier tier, byte? level = null)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Wings, new[] { family }, group, number, tier, level));

        // Off-hand (2026-11-12, approved by the user): two shields per tier, one of "resistance" (Bulwark: crowd-control resistance) and one of "cooldown"
        // (Utility: cooldown reduction); the Summoner has three books: T1 offensive (Aggressive), T2 defensive (Bulwark), T3 offensive + defensive + cooldown
        // (Standard). The Elf (bow in the off-hand slot) and the Rage Fighter (gloves) can't carry one.
        void Offhand(MobaFamily family, byte group, short number, MobaShopTier tier, MobaShopVariant role)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Offhand, new[] { family }, group, number, tier, Variant: role));

        // A set = the pieces helm (7) .. boots (11) with the same number; missing pieces
        // (e.g. Magic Gladiator sets have no helm) are skipped when resolving.
        // Every set of a class is sold ONCE (2026-10-27, the user did not want the same set repeated with other options): the sets of a class and
        // tier are listed in order and take the option mixes in this order - Standard, Bulwark, Aggressive, Utility, Sustain. Standard / Bulwark /
        // Aggressive / Utility / Sustain all go on the "Sets - Tier N" page (2026-10-28: there is no page of resource sets any more; a set is 24 cells and the merchant grid holds
        // 120). Tier 3 lists two sets (Standard, Bulwark). The same set number is always in the same tier for every class that wears it.
        void Sets(MobaFamily family, MobaShopTier tier, params short[] setNumbers)
        {
            for (var index = 0; index < setNumbers.Length; index++)
            {
                var variant = SetVariantOrder[index];
                var category = MobaShopCategory.Sets;
                for (var group = HelmGroup; group <= BootsGroup; group++)
                {
                    entries.Add(new MobaShopEntry(category, new[] { family }, group, setNumbers[index], tier, Variant: variant));
                }
            }
        }

        // --- Weapons ---
        Weapon(MobaFamily.Wizard, 5, 5, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.Wizard, 5, 3, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Wizard, 5, 4, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Wizard, 5, 9, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.Wizard, 5, 7, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Wizard, 5, 8, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Wizard, 5, 12, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.Wizard, 5, 33, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Wizard, 5, 13, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Knight, 0, 11, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.Knight, 0, 14, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Knight, 2, 5, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Knight, 0, 16, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.Knight, 0, 19, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Knight, 0, 17, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Knight, 0, 22, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.Knight, 0, 20, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Knight, 0, 26, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Elf, 4, 6, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.Elf, 4, 5, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Elf, 4, 16, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Elf, 4, 17, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.Elf, 4, 18, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Elf, 4, 22, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Elf, 4, 24, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.Elf, 4, 21, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Elf, 4, 23, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.MagicGladiator, 0, 31, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.MagicGladiator, 0, 14, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.MagicGladiator, 2, 5, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.MagicGladiator, 0, 25, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.MagicGladiator, 0, 18, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.MagicGladiator, 0, 28, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.MagicGladiator, 0, 23, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.MagicGladiator, 0, 21, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.MagicGladiator, 5, 33, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.DarkLord, 2, 11, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.DarkLord, 2, 9, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.DarkLord, 2, 10, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.DarkLord, 2, 15, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.DarkLord, 2, 17, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.DarkLord, 2, 12, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.DarkLord, 2, 18, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.DarkLord, 2, 14, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.DarkLord, 2, 13, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Summoner, 5, 16, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.Summoner, 5, 15, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Summoner, 5, 14, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Summoner, 5, 18, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.Summoner, 5, 17, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Summoner, 5, 36, MobaShopTier.T2, MobaShopVariant.Sustain);
        Weapon(MobaFamily.Summoner, 5, 19, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.Summoner, 5, 20, MobaShopTier.T3, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.Summoner, 5, 34, MobaShopTier.T3, MobaShopVariant.Sustain);
        Weapon(MobaFamily.RageFighter, 2, 3, MobaShopTier.T1, MobaShopVariant.Standard);
        Weapon(MobaFamily.RageFighter, 0, 32, MobaShopTier.T1, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.RageFighter, 2, 2, MobaShopTier.T1, MobaShopVariant.Sustain);
        Weapon(MobaFamily.RageFighter, 2, 4, MobaShopTier.T2, MobaShopVariant.Standard);
        Weapon(MobaFamily.RageFighter, 0, 33, MobaShopTier.T2, MobaShopVariant.Aggressive);
        Weapon(MobaFamily.RageFighter, 0, 35, MobaShopTier.T3, MobaShopVariant.Standard);
        Weapon(MobaFamily.RageFighter, 0, 34, MobaShopTier.T3, MobaShopVariant.Aggressive);
        entries.Add(new MobaShopEntry(MobaShopCategory.Weapons, new[] { MobaFamily.Elf }, 4, 15, MobaShopTier.T1, Level: 0, Quantity: 255)); // Arrows

        // --- Off-hand (shields / books) ---
        Offhand(MobaFamily.Wizard, 6, 0, MobaShopTier.T1, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Wizard, 6, 4, MobaShopTier.T1, MobaShopVariant.Utility);
        Offhand(MobaFamily.Wizard, 6, 6, MobaShopTier.T2, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Wizard, 6, 14, MobaShopTier.T2, MobaShopVariant.Utility);
        Offhand(MobaFamily.Wizard, 6, 15, MobaShopTier.T3, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Wizard, 6, 20, MobaShopTier.T3, MobaShopVariant.Utility);
        Offhand(MobaFamily.Knight, 6, 1, MobaShopTier.T1, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Knight, 6, 9, MobaShopTier.T1, MobaShopVariant.Utility);
        Offhand(MobaFamily.Knight, 6, 5, MobaShopTier.T2, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Knight, 6, 11, MobaShopTier.T2, MobaShopVariant.Utility);
        Offhand(MobaFamily.Knight, 6, 13, MobaShopTier.T3, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.Knight, 6, 17, MobaShopTier.T3, MobaShopVariant.Utility);
        Offhand(MobaFamily.MagicGladiator, 6, 9, MobaShopTier.T1, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.MagicGladiator, 6, 6, MobaShopTier.T1, MobaShopVariant.Utility);
        Offhand(MobaFamily.MagicGladiator, 6, 11, MobaShopTier.T2, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.MagicGladiator, 6, 14, MobaShopTier.T2, MobaShopVariant.Utility);
        Offhand(MobaFamily.MagicGladiator, 6, 13, MobaShopTier.T3, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.MagicGladiator, 6, 18, MobaShopTier.T3, MobaShopVariant.Utility);
        Offhand(MobaFamily.DarkLord, 6, 1, MobaShopTier.T1, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.DarkLord, 6, 10, MobaShopTier.T1, MobaShopVariant.Utility);
        Offhand(MobaFamily.DarkLord, 6, 7, MobaShopTier.T2, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.DarkLord, 6, 5, MobaShopTier.T2, MobaShopVariant.Utility);
        Offhand(MobaFamily.DarkLord, 6, 21, MobaShopTier.T3, MobaShopVariant.Bulwark);
        Offhand(MobaFamily.DarkLord, 6, 11, MobaShopTier.T3, MobaShopVariant.Utility);
        Offhand(MobaFamily.Summoner, 5, 21, MobaShopTier.T1, MobaShopVariant.Aggressive);   // Book of Sahamutt: offensive
        Offhand(MobaFamily.Summoner, 5, 22, MobaShopTier.T2, MobaShopVariant.Bulwark);      // Book of Neil: defensive
        Offhand(MobaFamily.Summoner, 5, 23, MobaShopTier.T3, MobaShopVariant.Standard);     // Book of Lagle: offensive + defensive + cooldown

        // 2026-11-12: every class has 4 / 3 / 3 sets (T1 / T2 / T3); a set number is in the same tier for every class that wears it.
        // --- Sets (by class and tier: primary, second set, then the extra ones; the borrowed ones are listed in MobaBorrowedSets) ---
        // Wizard (2026-11-12, picked by the user): Legendary, Bone, Sphinx, Pad / Grand Soul, Dark Soul / Venom Mist, Hades, Eclipse. (The red copy of Legendary for tier 2 is pending: it needs a recoloured model.)
        Sets(MobaFamily.Wizard, MobaShopTier.T1, 4, 7, 2);
        Sets(MobaFamily.Wizard, MobaShopTier.T2, 18, 22, 3);
        Sets(MobaFamily.Wizard, MobaShopTier.T3, 30, 52, 35);
        // Knight: Dragon, Ashcrow, Plate, Brass, Scale / Dark Phoenix, Black Dragon, Great Dragon, Brave / Dragon Knight, Titan
        Sets(MobaFamily.Knight, MobaShopTier.T1, 1, 9, 8, 6);
        Sets(MobaFamily.Knight, MobaShopTier.T2, 34, 17, 16);
        Sets(MobaFamily.Knight, MobaShopTier.T3, 29, 45, 21);
        // Elf: Guardian, Iris, Spirit, Wind, Silk / Divine, Red Spirit, Faith / Sylphid Ray, Seraphim
        Sets(MobaFamily.Elf, MobaShopTier.T1, 14, 13, 12, 11);
        Sets(MobaFamily.Elf, MobaShopTier.T2, 19, 36, 24);
        Sets(MobaFamily.Elf, MobaShopTier.T3, 31, 49, 50);
        // Magic Gladiator: Storm Crow, Legendary (Soul Master), Plate, Brass, Dragon (Blade Knight) / Thunder Hawk, Dark Phoenix (Blade Knight), Valiant, Destory, Phantom / Volcano, Venom Mist (Soul Master)
        Sets(MobaFamily.MagicGladiator, MobaShopTier.T1, 15, 9, 8);
        Sets(MobaFamily.MagicGladiator, MobaShopTier.T2, 20, 17, 37, 3);
        Sets(MobaFamily.MagicGladiator, MobaShopTier.T3, 32, 30, 47);
        // Dark Lord: Adamantine, Light Plate, Scale, Leather, Bronze / Dark Steel, Glorious, Dark Master / Sunlight, Paewang
        Sets(MobaFamily.DarkLord, MobaShopTier.T1, 25, 6, 5, 0);
        Sets(MobaFamily.DarkLord, MobaShopTier.T2, 26, 27, 38);
        Sets(MobaFamily.DarkLord, MobaShopTier.T3, 33, 51, 28);
        // Summoner: Ancient, Red Wing, Mistery, Legendary (Soul Master) / Black Rose, Lilium, Grand Soul + Dark Soul (Soul Master) / Aura, Venom Mist + Eclipse (Soul Master)
        Sets(MobaFamily.Summoner, MobaShopTier.T1, 41, 40, 39);
        Sets(MobaFamily.Summoner, MobaShopTier.T2, 42, 18, 22, 3);
        Sets(MobaFamily.Summoner, MobaShopTier.T3, 43, 30, 44);
        // Rage Fighter: Storm Hard, Sacred, Plate, Brass, Leather / Piercing, Dark Phoenix + Black Dragon + Great Dragon (Blade Knight) / Phoenix Soul, Dragon Knight (Blade Knight)
        Sets(MobaFamily.RageFighter, MobaShopTier.T1, 60, 59, 9, 8);
        Sets(MobaFamily.RageFighter, MobaShopTier.T2, 61, 17, 16);
        Sets(MobaFamily.RageFighter, MobaShopTier.T3, 73, 29, 21);

        // --- Wings ---
        Wing(MobaFamily.Wizard, 12, 1, MobaShopTier.T1);           // Wings of Heaven
        Wing(MobaFamily.Wizard, 12, 4, MobaShopTier.T2);           // Wings of Soul
        Wing(MobaFamily.Wizard, 12, 37, MobaShopTier.T3);          // Wing of Eternal
        Wing(MobaFamily.Knight, 12, 2, MobaShopTier.T1);           // Wings of Satan
        Wing(MobaFamily.Knight, 12, 5, MobaShopTier.T2);           // Wings of Dragon
        Wing(MobaFamily.Knight, 12, 36, MobaShopTier.T3);          // Wing of Storm
        Wing(MobaFamily.Elf, 12, 0, MobaShopTier.T1);              // Wings of Elf
        Wing(MobaFamily.Elf, 12, 3, MobaShopTier.T2);              // Wings of Spirits
        Wing(MobaFamily.Elf, 12, 38, MobaShopTier.T3);             // Wing of Illusion
        Wing(MobaFamily.MagicGladiator, 12, 2, MobaShopTier.T1);   // Wings of Satan
        Wing(MobaFamily.MagicGladiator, 12, 6, MobaShopTier.T2);   // Wings of Darkness
        Wing(MobaFamily.MagicGladiator, 12, 39, MobaShopTier.T3);  // Wing of Ruin
        Wing(MobaFamily.DarkLord, 13, 30, MobaShopTier.T1, FirstCapeLevel); // Cape of Lord +7
        Wing(MobaFamily.DarkLord, 13, 30, MobaShopTier.T2);                 // Cape of Lord (maximum level)
        Wing(MobaFamily.DarkLord, 12, 40, MobaShopTier.T3);        // Cape of Emperor
        Wing(MobaFamily.Summoner, 12, 41, MobaShopTier.T1);        // Wings of Curse
        Wing(MobaFamily.Summoner, 12, 42, MobaShopTier.T2);        // Wings of Despair
        Wing(MobaFamily.Summoner, 12, 43, MobaShopTier.T3);        // Wing of Dimension
        Wing(MobaFamily.RageFighter, 12, 49, MobaShopTier.T1, FirstCapeLevel); // Cape of Fighter +7
        Wing(MobaFamily.RageFighter, 12, 49, MobaShopTier.T2);                 // Cape of Fighter (maximum level)
        Wing(MobaFamily.RageFighter, 12, 50, MobaShopTier.T3);     // Cape of Overrule

        // --- Accessories (every class). 2026-11-12, approved by the user: two rings and two pendants per tier, the same four roles in every tier (the
        // role is the variant: rings Aggressive = offensive and Bulwark = tank; pendants Sustain = resources and Utility). See MobaArchetype.AccessoryBonusesOf.
        // The Moonstone Pendant (13/38) is left out on purpose: it will be a quest reward (see GAMEDESIGN.md). ---
        void Accessory(short number, MobaShopTier tier, MobaShopVariant role)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Accessories, null, 13, number, tier, Variant: role));

        Accessory(8, MobaShopTier.T1, MobaShopVariant.Bulwark);      // Ring of Ice: tank
        Accessory(9, MobaShopTier.T1, MobaShopVariant.Aggressive);   // Ring of Poison: offensive
        Accessory(13, MobaShopTier.T1, MobaShopVariant.Sustain);     // Pendant of Fire: resources
        Accessory(12, MobaShopTier.T1, MobaShopVariant.Utility);     // Pendant of Lightning: utility
        Accessory(22, MobaShopTier.T2, MobaShopVariant.Bulwark);     // Ring of Earth: tank
        Accessory(21, MobaShopTier.T2, MobaShopVariant.Aggressive);  // Ring of Fire: offensive
        Accessory(25, MobaShopTier.T2, MobaShopVariant.Sustain);     // Pendant of Ice: resources
        Accessory(26, MobaShopTier.T2, MobaShopVariant.Utility);     // Pendant of Wind: utility
        Accessory(23, MobaShopTier.T3, MobaShopVariant.Bulwark);     // Ring of Wind: tank
        Accessory(24, MobaShopTier.T3, MobaShopVariant.Aggressive);  // Ring of Magic: offensive
        Accessory(28, MobaShopTier.T3, MobaShopVariant.Sustain);     // Pendant of Ability: resources
        Accessory(27, MobaShopTier.T3, MobaShopVariant.Utility);     // Pendant of Water: utility

        // --- Pets and mounts (one pet slot: a champion picks one). Numbers of every pet are rewritten
        // to MOBA values by MobaPets. Dark Horse (Earthshake) and Dark Raven only qualify for the Dark
        // Lord and are sold at their maximum pet level. ---
        void Pet(short number, MobaShopTier tier, byte level = 0, MobaShopVariant variant = MobaShopVariant.Standard)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Pets, null, 13, number, tier, Level: level, Variant: variant));

        Pet(0, MobaShopTier.T1);    // Guardian Angel: 5 % defense, 3 % life
        Pet(1, MobaShopTier.T1);    // Imp: 5 % damage
        Pet(2, MobaShopTier.T1);    // Horn of Uniria: speed
        Pet(123, MobaShopTier.T2);  // Pet Skeleton: 4 % damage, 5 % EXP
        Pet(80, MobaShopTier.T2);   // Pet Panda: 8 % EXP, 3 % defense
        Pet(106, MobaShopTier.T2);  // Pet Unicorn: 8 % gold, 3 % defense
        Pet(3, MobaShopTier.T2);    // Horn of Dinorant: speed, 6 % damage, 5 % defense
        Pet(4, MobaShopTier.T2, MobaPets.MaxPetLevel);   // Dark Horse (DL): Earthshake, ~15 % of the DL's damage
        Pet(64, MobaShopTier.T3);   // Demon: 8 % damage, attack speed
        Pet(65, MobaShopTier.T3);   // Spirit of Guardian: 8 % defense, 3 % life
        Pet(37, MobaShopTier.T3, variant: MobaShopVariant.Aggressive);  // Black Fenrir: 10 % damage
        Pet(37, MobaShopTier.T3, variant: MobaShopVariant.Standard);    // Blue Fenrir: 10 % defense
        Pet(37, MobaShopTier.T3, variant: MobaShopVariant.Sustain);     // Gold Fenrir: life / mana / damage
        Pet(5, MobaShopTier.T3, MobaPets.MaxPetLevel);   // Dark Raven (DL): attacks with its owner, ~10 % of the DL's damage

        // --- Buffs / consumables (every class) ---
        void Consumable(short number, MobaShopTier tier, byte level = 0, byte quantity = 1)
            => entries.Add(new MobaShopEntry(MobaShopCategory.Consumables, null, 14, number, tier, level, quantity));

        void Potion(short number, MobaShopTier tier)
            => Consumable(number, tier, PotionLevelOf(tier));

        // Recovery potions are sold one by one, in any quantity (the price list is per PotionPackSize units), at a fixed level per tier (+7 / +8 / +9: more recovery, faster).
        Potion(1, MobaShopTier.T1);   // Small Healing Potion
        Potion(4, MobaShopTier.T1);   // Small Mana Potion
        Potion(35, MobaShopTier.T1);  // Small Shield Potion
        Consumable(8, MobaShopTier.T1, quantity: 3);    // Antidote
        Potion(2, MobaShopTier.T2);   // Medium Healing Potion
        Potion(5, MobaShopTier.T2);   // Medium Mana Potion
        Potion(39, MobaShopTier.T2);  // Medium Complex Potion
        Consumable(9, MobaShopTier.T2, quantity: 3);    // Ale (attack speed buff)
        Consumable(10, MobaShopTier.T2, quantity: 1);   // Town Portal Scroll: teleport to an allied minion (MobaTeleport)
        Potion(3, MobaShopTier.T3);   // Large Healing Potion
        Potion(6, MobaShopTier.T3);   // Large Mana Potion
        Potion(40, MobaShopTier.T3);  // Large Complex Potion
        Consumable(7, MobaShopTier.T3, level: 0, quantity: 3); // Potion of Bless (damage buff)
        Consumable(7, MobaShopTier.T3, level: 1, quantity: 3); // Potion of Soul (attack speed buff)

        return entries;
    }
}
