// <copyright file="MobaPractice.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// A practice fight of a PERSON against a duel bot (2026-11-30, <c>/mobapractica</c>): it records every blow the server accepts from the person (basic attack or
/// skill), to compare how a person really fights with the attack clock of the bots, which alternates a skill and a basic attack without ever missing
/// (<see cref="MobaAttackRhythm"/>). Everything goes to the log with the tag <c>[MOBA-PRACTICA]</c>.
/// </summary>
public static class MobaPractice
{
    private const int CountdownSeconds = 10;

    /// <summary>The level of the champion which <c>/mobapractica listo</c> readies without a level.</summary>
    public const int DefaultLevel = 28;

    private const double TimeoutSeconds = 180;

    /// <summary>How long after the champion is back in the world its skill bar is sent: the client clears the keys while it loads the scene.</summary>
    private static readonly TimeSpan SkillBarDelay = TimeSpan.FromSeconds(4);

    private static readonly ConcurrentDictionary<Player, Session> Sessions = new();

    private static MobaBotPlayer? _carrier;

    /// <summary>The kind of an entry of the record of a person.</summary>
    public enum ActionKind
    {
        /// <summary>A basic attack.</summary>
        Basic,

        /// <summary>An attack skill.</summary>
        Skill,
    }

    /// <summary>Where a piece of damage comes from.</summary>
    public enum DamageSource
    {
        /// <summary>A direct blow without a skill (for the Dark Lord it includes the raven).</summary>
        Basic,

        /// <summary>The direct blow of a skill.</summary>
        Skill,

        /// <summary>The damage which is not a blow: burn, share of the maximum life and passives.</summary>
        Other,
    }

    /// <summary>Tells where a piece of damage comes from: the damage which is not a blow arrives without a skill, marked as poison.</summary>
    /// <param name="hasSkill">Whether it arrived with a skill.</param>
    /// <param name="attributes">The attributes of the hit.</param>
    /// <returns>The source.</returns>
    public static DamageSource SourceOf(bool hasSkill, DamageAttributes attributes)
        => (attributes & DamageAttributes.Poison) != 0 ? DamageSource.Other : hasSkill ? DamageSource.Skill : DamageSource.Basic;

    /// <summary>
    /// The skills of the bar of a readied champion, in the order of the keys: its attacks, its buffs and the skill of its shield. The skill of a Summoner's
    /// book is one of its attacks, so it is not repeated.
    /// </summary>
    /// <param name="attacks">The attacks.</param>
    /// <param name="buffs">The buffs.</param>
    /// <param name="offhandSkill">The skill of the equipped shield or book, if any.</param>
    /// <returns>The skills.</returns>
    public static IReadOnlyList<short> BarSkills(IEnumerable<short> attacks, IEnumerable<short> buffs, short? offhandSkill)
    {
        var bar = attacks.Concat(buffs).ToList();
        if (offhandSkill is { } number && !bar.Contains(number))
        {
            bar.Add(number);
        }

        return bar;
    }

    /// <summary>
    /// How a practice ended. A death only counts as a win of the other side when that side caused it: a champion can also die to a monster or a tower in the
    /// middle of the fight.
    /// </summary>
    /// <param name="person">The death of the person, <see langword="null"/> while alive.</param>
    /// <param name="rival">The death of the rival, <see langword="null"/> while alive.</param>
    /// <param name="cancelled">Whether the practice was cut.</param>
    /// <returns>The words of the report.</returns>
    public static string EndingOf((bool ByOpponent, string Killer)? person, (bool ByOpponent, string Killer)? rival, bool cancelled)
        => (person, rival) switch
        {
            ({ }, { }) => "murieron los dos",
            (null, { ByOpponent: true }) => "ganó la persona",
            (null, { } death) => $"al rival lo mató {death.Killer}",
            ({ ByOpponent: true }, null) => "ganó el bot",
            ({ } death, null) => $"a la persona la mató {death.Killer}",
            _ => cancelled ? "cortada" : "sin muertes",
        };

    /// <summary>One blow of the person.</summary>
    /// <param name="AtSeconds">Seconds since the fight began.</param>
    /// <param name="Kind">Basic attack or skill.</param>
    /// <param name="SkillNumber">The skill number, 0 for a basic attack.</param>
    public readonly record struct Blow(double AtSeconds, ActionKind Kind, short SkillNumber);

    /// <summary>What the blows of a fight look like.</summary>
    /// <param name="Blows">All blows.</param>
    /// <param name="Basics">The basic attacks.</param>
    /// <param name="SkillThenBasic">Of the skills which had a next blow, how many were followed by a basic attack.</param>
    /// <param name="SkillThenAny">The skills which had a next blow.</param>
    /// <param name="MedianGapSeconds">The median time between two blows.</param>
    /// <param name="Sequence">The blows in order: <c>B</c> or the skill number.</param>
    public sealed record Pattern(int Blows, int Basics, int SkillThenBasic, int SkillThenAny, double MedianGapSeconds, string Sequence);

    /// <summary>Describes the order and the cadence of the blows.</summary>
    /// <param name="blows">The blows in the order they happened.</param>
    /// <returns>The pattern.</returns>
    public static Pattern Describe(IReadOnlyList<Blow> blows)
    {
        var basics = 0;
        var skillThenBasic = 0;
        var skillThenAny = 0;
        var gaps = new List<double>();
        var sequence = new StringBuilder();
        for (var i = 0; i < blows.Count; i++)
        {
            var blow = blows[i];
            basics += blow.Kind == ActionKind.Basic ? 1 : 0;
            sequence.Append(i == 0 ? string.Empty : " ")
                .Append(blow.Kind == ActionKind.Basic ? "B" : blow.SkillNumber.ToString(CultureInfo.InvariantCulture));
            if (i + 1 >= blows.Count)
            {
                continue;
            }

            gaps.Add(blows[i + 1].AtSeconds - blow.AtSeconds);
            if (blow.Kind == ActionKind.Skill)
            {
                skillThenAny++;
                skillThenBasic += blows[i + 1].Kind == ActionKind.Basic ? 1 : 0;
            }
        }

        gaps.Sort();
        var median = gaps.Count == 0 ? 0.0 : gaps.Count % 2 == 1 ? gaps[gaps.Count / 2] : (gaps[(gaps.Count / 2) - 1] + gaps[gaps.Count / 2]) / 2.0;
        return new Pattern(blows.Count, basics, skillThenBasic, skillThenAny, median, sequence.ToString());
    }

    /// <summary>Whether the person is in a practice fight.</summary>
    /// <param name="player">The person.</param>
    /// <returns><see langword="true"/> while a practice runs.</returns>
    public static bool IsPracticing(Player player) => Sessions.ContainsKey(player);

    /// <summary>Ends the practice fight of a person.</summary>
    /// <param name="player">The person.</param>
    /// <returns><see langword="true"/> if there was one.</returns>
    public static bool Stop(Player player)
    {
        if (!Sessions.TryGetValue(player, out var session))
        {
            return false;
        }

        session.Cancel = true;
        return true;
    }

    /// <summary>Starts a practice fight: a duel bot of the class at the level, with the skills, buffs and gear of the balance duels.</summary>
    /// <param name="player">The person.</param>
    /// <param name="classNumber">The class of the rival.</param>
    /// <param name="level">The level of the rival.</param>
    /// <param name="still">Whether the rival fights without moving, like in the balance duels.</param>
    /// <returns>A message for the person.</returns>
    public static async ValueTask<string> StartAsync(Player player, byte classNumber, int level, bool still)
    {
        if (Sessions.Count > 0)
        {
            return "Ya hay una práctica corriendo: /mobapractica fin";
        }

        var session = new Session { F10Before = MobaF10.Enabled };
        if (!Sessions.TryAdd(player, session))
        {
            return "Ya hay una práctica corriendo: /mobapractica fin";
        }

        MobaBotPlayer? rival = null;
        try
        {
            MobaF10.Enabled = true;

            // A rival of the family of the person takes the very class of the person: a Blade Master and a Blade Knight do not have the same life.
            if (player.SelectedCharacter?.CharacterClass is { } ownClass && MobaPassives.FamilyOf(ownClass.Number) == MobaPassives.FamilyOf(classNumber))
            {
                classNumber = ownClass.Number;
            }

            // What was cast in an earlier fight must not block the buffs of the countdown.
            player.MobaSkillCooldowns.Clear();
            player.MobaSkillGraceEnds.Clear();

            if (MobaTeams.GetTeam(player) == MobaTeam.None)
            {
                MobaTeams.Set(player, MobaTeam.Blue);
            }

            var rivalTeam = MobaTeams.GetTeam(player) == MobaTeam.Red ? MobaTeam.Blue : MobaTeam.Red;
            var at = MobaLayout.Of(player.CurrentMap).NearestWalkable(Math.Min(250, player.Position.X + (still ? 2 : 6)), player.Position.Y);
            _carrier ??= new MobaBotPlayer(player.GameContext, MobaTeam.Blue, isDummy: true);
            rival = await MobaSkillProbe.SpawnAsync(_carrier, classNumber, $"pr{DateTime.UtcNow.Ticks / 10000 % 100000}", rivalTeam, at, 1, dummy: false, duel: true).ConfigureAwait(false);
            if (rival is null)
            {
                Sessions.TryRemove(player, out _);
                MobaF10.Enabled = session.F10Before;
                return "No se pudo crear el rival.";
            }

            rival.DuelStatic = still;
            MobaItemCaps.Apply(player);   // the life F10 pins
            await SwitchOnBagPetsAsync(player).ConfigureAwait(false);
            await rival.PrepareDuelAsync(level, 0).ConfigureAwait(false);
            await rival.BuyTypicalBuildAsync(level).ConfigureAwait(false);
            session.Rival = rival;
        }
        catch (Exception ex)
        {
            player.Logger.LogWarning(ex, "[MOBA-PRACTICA] no se pudo empezar.");
            Sessions.TryRemove(player, out _);
            MobaF10.Enabled = session.F10Before;
            if (rival is not null)
            {
                await rival.StopAsync().ConfigureAwait(false);
            }

            return "No se pudo empezar la práctica (ver el registro del servidor).";
        }

        _ = Task.Run(() => RunAsync(player, session, rival, level, still));
        return $"Rival listo (nivel {level}, {(still ? "quieto" : "con movimiento")}). La pelea empieza en {CountdownSeconds} s: sube tus buffs.";
    }

    /// <summary>
    /// Readies the champion of a person like a duelist of the balance duels: the level, the four attacks and the buffs of its class, the skill, stat and master
    /// points spent like a bot, and the gear, pets and potions the gold of the level buys. It needs a champion which just entered the arena (level 1). It switches
    /// F10 on and leaves it on. The client only shows the new gear after a reconnect, which the caller does.
    /// </summary>
    /// <param name="player">The person.</param>
    /// <param name="level">The level.</param>
    /// <returns>Whether the champion is ready, and a message for the person.</returns>
    public static async ValueTask<(bool Ready, string Message)> ReadyAsync(Player player, int level)
    {
        if (player.SelectedCharacter is not { CharacterClass: { } characterClass } character || player.Attributes is not { } attributes)
        {
            return (false, "No tienes campeón.");
        }

        if (player.MobaLevel > 1)
        {
            return (false, "Necesito un campeón recién creado: /mobaleave, luego /moba y de nuevo /mobapractica listo");
        }

        level = Math.Clamp(level, 2, MobaLevels.MaxLevel);
        MobaF10.Enabled = true;

        // The same attacks as a duelist of the family, learned in the same order, so the points give the same ranks.
        var configuration = player.GameContext.Configuration;
        var picks = MobaDuel.FullKit ? null : MobaDuel.PicksFor(configuration, DuelClassOf(MobaPassives.FamilyOf(player)));
        character.LearnedSkills.Clear();
        MobaLoadouts.LearnSkills(player.PersistenceContext, configuration, character, characterClass, picks);
        player.MobaSkillPoints = 1;
        player.MobaBuffPoints = 0;
        character.LevelUpPoints = 0;
        character.MasterLevelUpPoints = 0;

        while (player.MobaLevel < level)
        {
            player.MobaLevel++;
            var (skillPoints, buffPoints) = MobaSkills.PointsForReaching(player, player.MobaLevel);
            player.MobaSkillPoints += skillPoints;
            player.MobaBuffPoints += buffPoints;
            character.LevelUpPoints += MobaStatEconomy.PointsPerLevel(player);
            character.MasterLevelUpPoints += MobaMasterTree.PointsPerLevel;
        }

        player.MobaExperience = 0;
        player.MobaState.HoldsLevel = true;
        player.MobaState.PendingSkillBar = true;
        attributes[Stats.MasterLevel] = player.MobaLevel;
        MobaProgression.ApplyLevelScaling(player);
        await MobaRush.GrantAsync(player).ConfigureAwait(false);   // before the tree takes the points
        await MobaBotPlayer.SpendPointsAsync(player, 0).ConfigureAwait(false);

        var (worn, left) = await MobaBotEconomy.BuyWithBudgetAsync(player, MobaTypicalBuild.GoldAt(level), MobaTypicalBuild.PhaseAt(level), keepPotions: true).ConfigureAwait(false);
        MobaItemCaps.Apply(player);
        Refill(player);
        await MobaExperience.PushStateAsync(player).ConfigureAwait(false);
        player.Logger.LogInformation(
            "[MOBA-PRACTICA] listo: {Class} nivel {Level}, {Count} piezas, sin gastar {Left}, vida {Health:0}: {Pieces}",
            characterClass.Name,
            player.MobaLevel,
            worn.Count,
            left,
            attributes[Stats.MaximumHealth],
            string.Join(" | ", worn.OrderBy(i => i.ItemSlot).Select(i => $"{i.ItemSlot}:{i.Definition?.Name}+{i.Level}")));
        return (true, FormattableString.Invariant($"Campeón listo: nivel {player.MobaLevel}, {worn.Count} piezas. Reconectando..."));
    }

    /// <summary>
    /// The key configuration of the client (the 30 bytes after the sub code of its packet): the skills on the keys 1 to 9, a health potion on Q and a mana
    /// potion on W, with the automatic attack on, which is what the client starts with.
    /// </summary>
    /// <param name="skills">The skill numbers for the keys 1, 2, 3...</param>
    /// <param name="healthPotion">The item number (group 14) and level of the potion of Q.</param>
    /// <param name="manaPotion">The item number (group 14) and level of the potion of W.</param>
    /// <returns>The configuration.</returns>
    public static byte[] BuildKeyConfiguration(IReadOnlyList<short> skills, (byte Number, byte Level)? healthPotion, (byte Number, byte Level)? manaPotion)
    {
        const byte NoItem = 0xFF;
        const byte AutomaticAttack = 0x01;
        var configuration = new byte[30];

        // Ten keys (0, 1, ... 9) of two bytes, high byte first; 0xFFFF is an empty key. The key 0 stays empty.
        for (var i = 0; i < 20; i++)
        {
            configuration[i] = 0xFF;
        }

        for (var i = 0; i < Math.Min(skills.Count, 9); i++)
        {
            var key = (i + 1) * 2;
            configuration[key] = (byte)(skills[i] >> 8);
            configuration[key + 1] = (byte)(skills[i] & 0xFF);
        }

        configuration[20] = AutomaticAttack;
        configuration[21] = healthPotion?.Number ?? NoItem;
        configuration[22] = manaPotion?.Number ?? NoItem;
        configuration[23] = NoItem;                 // E
        configuration[25] = NoItem;                 // R
        configuration[28] = manaPotion?.Level ?? 0;   // the levels of Q W E R are one number, Q in its highest byte
        configuration[29] = healthPotion?.Level ?? 0;
        return configuration;
    }

    /// <summary>
    /// Sends the skill bar of a champion readied with <see cref="ReadyAsync"/> once it is in the world again. The client fills its bar by itself only the first
    /// time of a match, so after the reconnect it stayed empty. It waits for the client to finish loading the scene, which clears the keys.
    /// </summary>
    /// <param name="player">The player who just entered the map.</param>
    internal static void SendPendingSkillBar(Player player)
    {
        if (!player.MobaState.PendingSkillBar || player is Offline.OfflinePlayer)
        {
            return;   // the ghost which stands in for the player during the reconnect has no bar
        }

        player.MobaState.PendingSkillBar = false;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(SkillBarDelay).ConfigureAwait(false);
                if (player.SelectedCharacter is not { CharacterClass: { } characterClass } character)
                {
                    return;
                }

                var family = MobaPassives.FamilyOf(player);
                var attacks = MobaDuel.FullKit
                    ? Array.Empty<short>()
                    : MobaDuel.PicksFor(player.GameContext.Configuration, DuelClassOf(family)).Order().Select(n => MobaRush.InPlaceOf(MobaRush.Has(player), n)).ToArray();

                // Ascending like the skill list of a match, from which the client fills its bar: the keys keep the same skills in both.
                var buffs = character.LearnedSkills
                    .Where(s => s.Skill is { } skill && MobaSkills.IsBuff((short)skill.Number))
                    .Select(s => (short)s.Skill!.Number)
                    .Order();
                var offhandSkill = MobaItemPower.OffhandOf(player) is { Item: { HasSkill: true, Definition.Skill: { } ofOffhand } } ? (short?)ofOffhand.Number : null;
                var bar = BarSkills(attacks, buffs, offhandSkill);
                character.KeyConfiguration = BuildKeyConfiguration(
                    bar,
                    PotionOf(player, 3, 2, 1),
                    PotionOf(player, 6, 5, 4));
                await player.InvokeViewPlugInAsync<IApplyKeyConfigurationPlugIn>(p => p.ApplyKeyConfigurationAsync()).ConfigureAwait(false);
                player.Logger.LogInformation("[MOBA-PRACTICA] barra enviada a {Class}: {Skills}", characterClass.Name, string.Join(", ", bar));
            }
            catch (Exception ex)
            {
                player.Logger.LogWarning(ex, "[MOBA-PRACTICA] no se pudo enviar la barra.");
            }
        });
    }

    // The best potion the champion carries of the numbers given, from the best to the worst.
    private static (byte Number, byte Level)? PotionOf(Player player, params short[] numbers)
    {
        foreach (var number in numbers)
        {
            if (player.Inventory?.Items.FirstOrDefault(i => i.Definition is { Group: 14 } d && d.Number == number) is { } potion)
            {
                return ((byte)number, potion.Level);
            }
        }

        return null;
    }

    /// <summary>Records an accepted basic attack of a person.</summary>
    /// <param name="player">The player.</param>
    /// <param name="target">The target.</param>
    internal static void NoteBasic(Player player, IAttackable target)
    {
        if (Sessions.IsEmpty || !Sessions.TryGetValue(player, out var session) || !ReferenceEquals(target, session.Rival))
        {
            return;
        }

        session.Add(ActionKind.Basic, 0);
    }

    /// <summary>Records an accepted skill of a person (the buffs are counted apart).</summary>
    /// <param name="player">The player.</param>
    /// <param name="skill">The skill.</param>
    internal static void NoteSkill(Player player, Skill skill)
    {
        if (Sessions.IsEmpty || !Sessions.TryGetValue(player, out var session))
        {
            return;
        }

        if (MobaSkills.IsBuff((short)skill.Number))
        {
            session.NoteBuff();
            return;
        }

        if (MobaShieldSkills.IsShieldSkill((short)skill.Number))
        {
            return;   // not an attack: the barrier it raises is counted by NoteBarrier
        }

        session.Names[(short)skill.Number] = skill.Name.ToString() ?? string.Empty;
        session.Add(ActionKind.Skill, (short)skill.Number);
    }

    /// <summary>Records a skill of a person which the server refused.</summary>
    /// <param name="player">The player.</param>
    /// <param name="forResources">Whether it was refused for mana or another resource; otherwise it was on cooldown.</param>
    internal static void NoteRefused(Player player, bool forResources)
    {
        if (Sessions.IsEmpty || !Sessions.TryGetValue(player, out var session))
        {
            return;
        }

        session.NoteRefused(forResources);
    }

    /// <summary>Adds the damage the person does to the rival.</summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="victim">The victim.</param>
    /// <param name="skill">The skill, <see langword="null"/> for a basic attack and for the damage which is not a blow.</param>
    /// <param name="attributes">The attributes of the hit.</param>
    /// <param name="amount">The damage on life and shield.</param>
    internal static void NoteDamage(IAttacker attacker, Player victim, Skill? skill, DamageAttributes attributes, long amount)
    {
        if (Sessions.IsEmpty || attacker is not Player player || !Sessions.TryGetValue(player, out var session) || !ReferenceEquals(victim, session.Rival))
        {
            return;
        }

        session.NoteDamage(SourceOf(skill is not null, attributes), amount);
    }

    /// <summary>Counts a barrier raised by the person or by its rival.</summary>
    /// <param name="champion">The champion.</param>
    internal static void NoteBarrier(Player champion)
    {
        foreach (var (person, session) in Sessions)
        {
            session.NoteBarrier(ReferenceEquals(person, champion), ReferenceEquals(session.Rival, champion));
        }
    }

    /// <summary>Counts a potion drunk by the person or by its rival.</summary>
    /// <param name="champion">The champion.</param>
    /// <param name="health">Whether it is a health potion.</param>
    internal static void NotePotion(Player champion, bool health)
    {
        if (!health)
        {
            return;
        }

        foreach (var (person, session) in Sessions)
        {
            session.NotePotion(ReferenceEquals(person, champion), ReferenceEquals(session.Rival, champion));
        }
    }

    private static async Task RunAsync(Player player, Session session, MobaBotPlayer rival, int level, bool still)
    {
        try
        {
            rival.DuelBuffing = true;
            rival.DuelOpponent = player;
            for (var i = 0; i < CountdownSeconds * 10 && !session.Cancel; i++)
            {
                await Task.Delay(100).ConfigureAwait(false);
            }

            if (session.Cancel)
            {
                return;
            }

            Refill(player);
            Refill(rival);
            ClearAttackCooldowns(player);   // the buffs and the barrier cast during the countdown keep their cooldown
            rival.MobaSkillCooldowns.Clear();
            rival.MobaSkillGraceEnds.Clear();
            session.Begin();
            rival.DuelFightStartUtc = DateTime.UtcNow;
            rival.DuelBuffing = false;
            var speedFactor = MobaAttackSpeed.FactorOf(player);
            player.Logger.LogInformation(
                "[MOBA-PRACTICA] inicio: persona {Class} nivel {Level} vs {RivalClass} nivel {RivalLevel} ({Mode}); factor de velocidad {Factor:F3}",
                player.SelectedCharacter?.CharacterClass?.Name,
                player.MobaLevel,
                rival.SelectedCharacter?.CharacterClass?.Name,
                level,
                still ? "quieto" : "con movimiento",
                speedFactor);
            await player.ShowBlueMessageAsync("[practica] ¡PELEA!").ConfigureAwait(false);

            while (!session.Cancel && player.IsAlive && rival.IsAlive && player.CurrentMap is not null && session.Elapsed < TimeoutSeconds)
            {
                await Task.Delay(100).ConfigureAwait(false);
            }

            var seconds = session.Elapsed;
            var ending = EndingOf(DeathOf(player, rival), DeathOf(rival, player), session.Cancel);
            rival.DuelOpponent = null;
            await ReportAsync(player, session, ending, seconds, speedFactor).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            player.Logger.LogWarning(ex, "[MOBA-PRACTICA] la práctica falló.");
        }
        finally
        {
            rival.DuelOpponent = null;
            Sessions.TryRemove(player, out _);
            MobaF10.Enabled = session.F10Before;
            try
            {
                await rival.StopAsync().ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                await rival.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                player.Logger.LogDebug(ex, "[MOBA-PRACTICA] no se pudo liberar el rival.");
            }
        }
    }

    // Whether the champion is dead, and whether its opponent (or the opponent's summon) is who killed it.
    private static (bool ByOpponent, string Killer)? DeathOf(Player champion, Player opponent)
    {
        if (champion.IsAlive)
        {
            return null;
        }

        var death = champion.LastDeath;
        var byOpponent = death is not null && (death.KillerId == opponent.Id || death.KillerId == opponent.Summon?.Item1.Id);
        return (byOpponent, string.IsNullOrEmpty(death?.KillerName) ? "otra causa" : death.KillerName);
    }

    private static async ValueTask ReportAsync(Player player, Session session, string ending, double seconds, double speedFactor)
    {
        var (blows, names, buffs, onCooldown, noResources, basicDamage, skillDamage, otherDamage, barriers, rivalBarriers, potions, rivalPotions) = session.Snapshot();
        var pattern = Describe(blows);
        var share = pattern.Blows == 0 ? 0.0 : (double)pattern.Basics / pattern.Blows;
        var woven = pattern.SkillThenAny == 0 ? 0.0 : (double)pattern.SkillThenBasic / pattern.SkillThenAny;
        var damage = basicDamage + skillDamage + otherDamage;
        var basicDamageShare = damage == 0 ? 0.0 : (double)basicDamage / damage;
        var skillDamageShare = damage == 0 ? 0.0 : (double)skillDamage / damage;
        var otherDamageShare = damage == 0 ? 0.0 : (double)otherDamage / damage;

        // The pace is measured between the first and the last blow, so the time before reaching the rival does not count.
        var span = blows.Count < 2 ? 0.0 : blows[^1].AtSeconds - blows[0].AtSeconds;
        var perSecond = span <= 0 ? 0.0 : (blows.Count - 1) / span;
        var bySkill = string.Join(
            ", ",
            blows.Where(b => b.Kind == ActionKind.Skill).GroupBy(b => b.SkillNumber).OrderByDescending(g => g.Count())
                .Select(g => FormattableString.Invariant($"{(names.TryGetValue(g.Key, out var n) ? n : "?")}#{g.Key} x{g.Count()}")));

        player.Logger.LogInformation(
            "[MOBA-PRACTICA] fin ({Ending}) a los {Seconds:F1}s | golpes {Blows}: básicos {Basics} ({Share:P0}) | tras una skill vino un básico {Woven}/{Skills} ({WovenShare:P0}) | {PerSecond:F2} golpes/s (el bot daría {BotPerSecond:F2}) | intervalo mediano {Gap:F2}s",
            ending,
            seconds,
            pattern.Blows,
            pattern.Basics,
            share,
            pattern.SkillThenBasic,
            pattern.SkillThenAny,
            woven,
            perSecond,
            MobaAttackSpeed.BlowsPerSecond(speedFactor),
            pattern.MedianGapSeconds);
        player.Logger.LogInformation(
            "[MOBA-PRACTICA] daño: golpes básicos {Basic} ({BasicShare:P0}), golpes de skill {SkillDamage} ({SkillShare:P0}), aparte (quemadura, % de vida y pasivas) {Other} ({OtherShare:P0}) | skills: {BySkill} | buffs {Buffs} | rechazadas: {OnCooldown} por enfriamiento, {NoResources} por recursos",
            basicDamage,
            basicDamageShare,
            skillDamage,
            skillDamageShare,
            otherDamage,
            otherDamageShare,
            bySkill,
            buffs,
            onCooldown,
            noResources);
        player.Logger.LogInformation(
            "[MOBA-PRACTICA] barreras: persona {Barriers}, bot {RivalBarriers} | pociones de vida: persona {Potions}, bot {RivalPotions}",
            barriers,
            rivalBarriers,
            potions,
            rivalPotions);
        player.Logger.LogInformation("[MOBA-PRACTICA] secuencia: {Sequence}", pattern.Sequence);
        await player.ShowBlueMessageAsync(FormattableString.Invariant($"[practica] Fin ({ending}) {seconds:F0}s. {pattern.Blows} golpes, básicos {share * 100:F0}%.")).ConfigureAwait(false);
        await player.ShowBlueMessageAsync(FormattableString.Invariant($"[practica] {perSecond:F1} golpes/s; daño de básicos {basicDamageShare * 100:F0}%.")).ConfigureAwait(false);
    }

    /// <summary>The class of a family which the duels are calibrated with.</summary>
    /// <param name="family">The family.</param>
    /// <returns>The class number.</returns>
    internal static byte DuelClassOf(MobaFamily family) => family switch
    {
        MobaFamily.Wizard => 3,
        MobaFamily.Knight => 6,
        MobaFamily.Elf => 11,
        MobaFamily.MagicGladiator => 12,
        MobaFamily.DarkLord => 16,
        MobaFamily.Summoner => 20,
        _ => 24,
    };

    // The pets of the bag are switched on per connection: after the reconnect of "listo" they are off again.
    private static async ValueTask SwitchOnBagPetsAsync(Player player)
    {
        var pets = player.Inventory?.Items
            .Where(i => i.ItemSlot > InventoryConstants.LastEquippableItemSlotIndex && i.Definition is { } d && MobaPets.WorksFromBag(d))
            .ToList();
        foreach (var pet in pets ?? new())
        {
            var number = pet.Definition!.Number;
            var isOn = MobaPets.ActiveUtilityNumbers(player).Contains(number)
                       || (MobaPets.IsHorse(pet.Definition) && MobaPets.IsHorseActive(player))
                       || (MobaPets.IsInventoryPet(pet.Definition) && !MobaPets.IsHorse(pet.Definition) && MobaPets.IsRavenActive(player));
            if (!isOn)
            {
                await MobaPets.ToggleFromInventoryAsync(player, pet.ItemSlot).ConfigureAwait(false);
            }
        }
    }

    private static void ClearAttackCooldowns(Player player)
    {
        foreach (var number in player.MobaSkillCooldowns.Keys.Where(n => MobaCooldowns.GraceOf(n) == MobaCooldowns.GraceWindow).ToList())
        {
            player.MobaSkillCooldowns.Remove(number);
            player.MobaSkillGraceEnds.Remove(number);
        }
    }

    private static void Refill(Player p)
    {
        if (p.Attributes is { } a)
        {
            a[Stats.CurrentHealth] = a[Stats.MaximumHealth];
            a[Stats.CurrentMana] = a[Stats.MaximumMana];
            a[Stats.CurrentShield] = a[Stats.MaximumShield];
        }
    }

    private sealed class Session
    {
        private readonly object _sync = new();

        private readonly List<Blow> _blows = new();

        private DateTime? _beginUtc;

        private int _buffs;

        private int _onCooldown;

        private int _noResources;

        private long _basicDamage;

        private long _skillDamage;

        private long _otherDamage;

        private int _barriers;

        private int _rivalBarriers;

        private int _potions;

        private int _rivalPotions;

        public MobaBotPlayer? Rival { get; set; }

        public bool F10Before { get; init; }

        public volatile bool Cancel;

        public ConcurrentDictionary<short, string> Names { get; } = new();

        public double Elapsed => this._beginUtc is { } begin ? (DateTime.UtcNow - begin).TotalSeconds : 0.0;

        public void Begin()
        {
            lock (this._sync)
            {
                this._beginUtc = DateTime.UtcNow;
            }
        }

        public void Add(ActionKind kind, short skillNumber)
        {
            lock (this._sync)
            {
                if (this._beginUtc is not null)
                {
                    this._blows.Add(new Blow(this.Elapsed, kind, skillNumber));
                }
            }
        }

        public void NoteBuff()
        {
            lock (this._sync)
            {
                this._buffs++;
            }
        }

        public void NoteRefused(bool forResources)
        {
            lock (this._sync)
            {
                if (this._beginUtc is null)
                {
                    return;
                }

                if (forResources)
                {
                    this._noResources++;
                }
                else
                {
                    this._onCooldown++;
                }
            }
        }

        public void NoteDamage(DamageSource source, long amount)
        {
            lock (this._sync)
            {
                if (this._beginUtc is null)
                {
                    return;
                }

                switch (source)
                {
                    case DamageSource.Basic:
                        this._basicDamage += amount;
                        break;
                    case DamageSource.Skill:
                        this._skillDamage += amount;
                        break;
                    default:
                        this._otherDamage += amount;
                        break;
                }
            }
        }

        public void NoteBarrier(bool ofPerson, bool ofRival)
        {
            // counted from the countdown on: a barrier raised before the first blow is still up during the fight
            lock (this._sync)
            {
                this._barriers += ofPerson ? 1 : 0;
                this._rivalBarriers += ofRival ? 1 : 0;
            }
        }

        public void NotePotion(bool ofPerson, bool ofRival)
        {
            lock (this._sync)
            {
                if (this._beginUtc is not null)
                {
                    this._potions += ofPerson ? 1 : 0;
                    this._rivalPotions += ofRival ? 1 : 0;
                }
            }
        }

        public (IReadOnlyList<Blow> Blows, IReadOnlyDictionary<short, string> Names, int Buffs, int OnCooldown, int NoResources, long BasicDamage, long SkillDamage, long OtherDamage, int Barriers, int RivalBarriers, int Potions, int RivalPotions) Snapshot()
        {
            lock (this._sync)
            {
                return (this._blows.ToList(), this.Names, this._buffs, this._onCooldown, this._noResources, this._basicDamage, this._skillDamage, this._otherDamage, this._barriers, this._rivalBarriers, this._potions, this._rivalPotions);
            }
        }
    }
}
