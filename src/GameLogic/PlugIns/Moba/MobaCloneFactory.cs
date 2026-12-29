// <copyright file="MobaCloneFactory.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;

/// <summary>
/// Builds the ephemeral MOBA match clone of a player's real character.
/// </summary>
/// <remarks>
/// The clone is created through the player's persistence context (so its nav
/// collections are initialized) but the session runs with
/// <see cref="Player.SuppressPersistence"/> set, so it is never written to the
/// database. The real character is only read, never mutated. See GAMEDESIGN.md.
///
/// Still to do in later blocks: per-class baseline stat table (right now the real
/// character's stat point distribution is copied), the basic starter weapon per
/// class, and the 4-6 skill active loadout.
/// </remarks>
public static class MobaCloneFactory
{
    /// <summary>
    /// The map number of the MOBA Arena.
    /// </summary>
    public const ushort ArenaMapNumber = 200;

    private const int MatchStartLevel = 400;

    /// <summary>
    /// Flat baseline for STR / CMD of every clone, regardless of class or the player's
    /// real build. Combat power is meant to come from skills + a later tuning pass, not
    /// from stats; see GAMEDESIGN.md.
    /// </summary>
    /// <summary>
    /// The single flat value EVERY base stat (STR/AGI/VIT/ENE/CMD) is set to for every
    /// class. Deliberately uniform: MOBA damage comes from the skill table
    /// (<see cref="MobaSkillDamage"/>), not from stats, so a raised stat must not spike
    /// any class. Per-class stat formulas are layered on afterwards, on purpose.
    /// </summary>
    internal const int BaselineStatValue = 500;

    /// <summary>Flat max health forced on every clone (see <see cref="OnCloneAttached"/>).</summary>
    private const int MobaBaseHealth = 2500;

    /// <summary>Flat max mana forced on every clone, so every class can afford its spells.</summary>
    private const int MobaBaseMana = 3000;

    /// <summary>
    /// Flat max shield (SD) for every clone. SD stays in the MOBA mode (SD potions, the AG
    /// gauge, etc. still matter) but as a modest, uniform buffer, not the multi-thousand
    /// stat-scaled pool that otherwise absorbs ~90% of every hit. Tuned in the balance pass.
    /// </summary>
    private const int MobaBaseShield = 800;

    /// <summary>
    /// Flat defense forced on every clone. S6 defense is a flat subtraction that, at the
    /// clone's baseline stats, wiped most of a skill's MOBA damage and made numbers
    /// unreadable. In MOBA, damage comes from <see cref="MobaSkillDamage"/> and defense is
    /// just a small constant here; VIT / item defense as real % mitigation is a later pass.
    /// </summary>
    private const int MobaBaseDefense = 25;

    /// <summary>
    /// Stat points a fresh clone starts with. 0 so the level 1 -&gt; 30 progression is real
    /// (points are earned per level); use <c>/mobalevel</c> to jump levels for testing.
    /// </summary>
    private const int TestLevelUpPoints = 0;

    private static readonly (byte X, byte Y) ArenaSpawn = (124, 140);

    /// <summary>
    /// Builds a fresh clone character from the given real character.
    /// </summary>
    /// <param name="player">The player who will play the clone (its persistence context is used to create the entities).</param>
    /// <param name="realCharacter">The real character to clone. Only read, never mutated.</param>
    /// <param name="loadout">The skills the player picked for the match; <see langword="null"/> gives the whole class kit.</param>
    /// <param name="mapNumber">The arena the clone will play on.</param>
    /// <returns>The clone character, ready to be used as the selected character for a match.</returns>
    public static ValueTask<Character> BuildCloneAsync(Player player, Character realCharacter, IReadOnlyList<short>? loadout = null, ushort mapNumber = ArenaMapNumber)
    {
        var real = realCharacter ?? throw new ArgumentNullException(nameof(realCharacter));
        var characterClass = real.CharacterClass ?? throw new InvalidOperationException("The character has no class assigned.");
        return WithHelperSetupAsync(BuildCloneCoreAsync(player, characterClass, real.Name, real.CharacterSlot, real.CharacterStatus, loadout, mapNumber), real);
    }

    // The champion keeps the MU Helper setup of the character; changes made within the match end with it.
    private static async ValueTask<Character> WithHelperSetupAsync(ValueTask<Character> building, Character real)
    {
        var clone = await building.ConfigureAwait(false);
        clone.MuHelperConfiguration = real.MuHelperConfiguration?.ToArray();
        return clone;
    }

    /// <summary>
    /// Builds a clone character for a bare class (no real character) - used by the MOBA test bots.
    /// </summary>
    /// <param name="player">The player whose persistence context / game context is used.</param>
    /// <param name="characterClass">The class of the clone.</param>
    /// <param name="name">The clone's name.</param>
    /// <param name="loadout">The attacks the clone gets (it gets the class buffs besides); <see langword="null"/> gives the whole class kit.</param>
    /// <param name="mapNumber">The arena the clone will play on.</param>
    /// <returns>The clone character.</returns>
    public static ValueTask<Character> BuildForClassAsync(Player player, CharacterClass characterClass, string name, IReadOnlyList<short>? loadout = null, ushort mapNumber = ArenaMapNumber)
        => BuildCloneCoreAsync(player, characterClass, name, 0, CharacterStatus.Normal, loadout, mapNumber);

    private static async ValueTask<Character> BuildCloneCoreAsync(Player player, CharacterClass characterClass, string name, byte slot, CharacterStatus status, IReadOnlyList<short>? loadout, ushort mapNumber)
    {
        MobaPets.EnsureConfigured(player.GameContext.Configuration);
        MobaBuffs.EnsureConfigured(player.GameContext.Configuration);
        MobaBorrowedSets.EnsureConfigured(player.GameContext.Configuration);
        var context = player.PersistenceContext;

        var clone = context.CreateNew<Character>();
        clone.Name = name;
        clone.CharacterClass = characterClass;
        clone.CharacterSlot = slot;
        clone.CharacterStatus = status; // keep GM logo etc.
        clone.Pose = CharacterPose.Standing;
        clone.State = HeroState.Normal;
        // Fresh hotkey bar: the real character's config maps its own skills, which the
        // clone doesn't have. A default MOBA bar (base 4 on keys 1-4) is a client-side
        // task; for now the player drags the 4 base skills from the skill window.
        clone.KeyConfiguration = null;

        // Stats: every clone of every class starts from the same flat baseline (not the
        // player's real build), then the fixed match level. The class stat-attribute set
        // defines which stats exist (STR/AGI/VIT/ENE, plus CMD for Dark Lord).
        foreach (var classStat in characterClass.StatAttributes.Where(a => a is { IncreasableByPlayer: true, Attribute: not null }))
        {
            clone.Attributes.Add(context.CreateNew<StatAttribute>(classStat.Attribute!, BaselineStatValue));
        }

        EnsureAttribute(context, clone, Stats.Level, MatchStartLevel);
        EnsureAttribute(context, clone, Stats.MasterLevel, 1f);

        // Skill combo (normally unlocked by a quest): give it to every clone of a class
        // that has a combo definition (Blade Knight, Magic Gladiator, their generations)
        // so the champion can land combos in a match.
        var config = player.GameContext.Configuration;
        var comboClass = characterClass;
        while (comboClass is not null)
        {
            if (comboClass.ComboDefinition is not null)
            {
                EnsureAttribute(context, clone, Stats.IsSkillComboAvailable, 1f);
                break;
            }

            comboClass = config.CharacterClasses.FirstOrDefault(c => c.NextGenerationClass == comboClass);
        }

        // Master progression starts from scratch every match.
        clone.MasterExperience = 0;
        clone.MasterLevelUpPoints = 0;

        // TEST: free stat points for the tester to distribute (never auto-assigned).
        clone.LevelUpPoints = TestLevelUpPoints;

        clone.Inventory = context.CreateNew<ItemStorage>();
        clone.Inventory.Money = 0;

        // Fixed class starter loadout: a basic class weapon (+ ammo for bows) and the
        // class skill list. Deterministic, independent of the real character. The "pick
        // 4-6 skills" flow replaces the skill list later.
        MobaLoadouts.Apply(context, player.GameContext.Configuration, clone, characterClass, loadout);
        GiveStarterPotions(context, player.GameContext.Configuration, clone);

        player.Logger.LogInformation(
            "[MOBA] Clone '{Name}' (class {Class}) loadout: hands=[{Hands}], skills=[{Skills}], points={Points}",
            clone.Name,
            characterClass.Number,
            string.Join(", ", clone.Inventory!.Items
                .Where(i => i.ItemSlot is 0 or 1)
                .Select(i => $"slot{i.ItemSlot}:{i.Definition?.Name}({i.Durability:0})")),
            string.Join(", ", clone.LearnedSkills.Where(s => s.Skill is not null).Select(s => $"{s.Skill!.Name}#{s.Skill.Number}")),
            clone.LevelUpPoints);

        var arenaMap = await player.GameContext.GetMapAsync(mapNumber).ConfigureAwait(false);
        clone.CurrentMap = arenaMap?.Definition
            ?? player.GameContext.Configuration.Maps.FirstOrDefault(m => m.Number == mapNumber)
            ?? throw new InvalidOperationException($"MOBA Arena map {mapNumber} is not configured.");
        clone.PositionX = ArenaSpawn.X;
        clone.PositionY = ArenaSpawn.Y;

        return clone;
    }

    /// <summary>
    /// Runtime tweaks applied once the clone's <see cref="Player.Attributes"/> exist (after
    /// <c>SetSelectedCharacterAsync</c> / entering the world): remove the MU shield (SD) so
    /// champions fight on raw HP, and spawn at full HP / mana (a fresh clone character has
    /// no stored current-health, so it would otherwise enter the world at 0 HP).
    /// </summary>
    /// <param name="player">The player carrying the clone.</param>
    public static void OnCloneAttached(Player player)
    {
        if (player.Attributes is not { } attributes)
        {
            return;
        }

        // HP / mana / shield / flat defense come from the champion-level power curve
        // (MobaProgression), not from VIT / ENE and not from the S6 flat-defense formula.
        // Re-applied on every level-up (see MobaExperience.GrantAsync).
        player.SetReclaimableAttributesToMaximum();
        MobaProgression.ApplyLevelScaling(player);
    }

    /// <summary>
    /// Detaches the clone (and the entities created for it) from the persistence context.
    /// Safety net on top of <see cref="Player.SuppressPersistence"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="clone">The clone to discard.</param>
    public static void DetachClone(Player player, Character clone)
    {
        MobaPets.EnsureConfigured(player.GameContext.Configuration);
        var context = player.PersistenceContext;
        if (clone.Inventory is { } inventory)
        {
            context.Detach(inventory);
        }

        foreach (var attribute in clone.Attributes.ToList())
        {
            context.Detach(attribute);
        }

        context.Detach(clone);
    }

    private static void EnsureAttribute(Persistence.IContext context, Character character, AttributeDefinition definition, float value)
    {
        var existing = character.Attributes.FirstOrDefault(a => a.Definition.Id == definition.Id);
        if (existing is not null)
        {
            existing.Value = value;
            return;
        }

        character.Attributes.Add(context.CreateNew<StatAttribute>(definition, value));
    }

    /// <summary>Potions every champion starts the match with (the first backpack slot).</summary>
    public const byte StarterPotionCount = 5;

    /// <summary>The potion of the starter pack: the Large Complex Potion (the only potion the shop sells).</summary>
    public const short StarterPotionNumber = 40;

    /// <summary>Puts the starter potions in the first backpack slot, at the level the shop sells them.</summary>
    /// <param name="context">The persistence context the clone was created with.</param>
    /// <param name="config">The game configuration.</param>
    /// <param name="clone">The clone character.</param>
    private static void GiveStarterPotions(Persistence.IContext context, GameConfiguration config, Character clone)
    {
        if (clone.Inventory is not { } inventory
            || config.Items.FirstOrDefault(d => d.Group == 14 && d.Number == StarterPotionNumber) is not { } definition)
        {
            return;
        }

        var item = context.CreateNew<Item>();
        item.Definition = definition;
        item.Level = MobaShopCatalog.PotionLevelOf(MobaShopTier.T3);
        item.Durability = StarterPotionCount;
        item.ItemSlot = (byte)InventoryConstants.EquippableSlotsCount;
        inventory.Items.Add(item);
    }
}
