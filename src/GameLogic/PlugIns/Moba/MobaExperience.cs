// <copyright file="MobaExperience.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.GameLogic.Views.Moba;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Grants MOBA champion experience and handles level-ups (skill point + milestone pick
/// notification). Champion level is <see cref="Player.MobaLevel"/>; it is separate from
/// the MU character level.
/// </summary>
public static class MobaExperience
{
    private static async ValueTask ShowStatPointsAsync(Player champion)
    {
        if (champion.SelectedCharacter is { } character && MobaStatEconomy.PointsPerLevel(champion) > 0)
        {
            // The command help only on the first level-up: repeated on every level it filled the left of the screen.
            var help = champion.MobaLevel <= 2 ? " Reparte con /mobaadd <str|agi|ene|vit|cmd> <cantidad>; /mobastats lo muestra." : string.Empty;
            await champion.ShowBlueMessageAsync($"[MOBA] Sin gastar: {character.LevelUpPoints:N0} stats y {character.MasterLevelUpPoints} Master.{help}").ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Adds <paramref name="amount"/> experience to a champion and processes any level-ups.
    /// </summary>
    /// <param name="champion">The champion (a MOBA clone player).</param>
    /// <param name="amount">The experience to add.</param>
    /// <param name="reason">Short tag for logging (creep / champion / turret / passive).</param>
    public static async ValueTask GrantAsync(Player champion, long amount, string reason)
    {
        if (!champion.IsMobaClone || champion is MobaBotPlayer { IsDummy: true })
        {
            return;
        }

        if (amount <= 0 || champion.MobaLevel >= MobaLevels.MaxLevel || champion.MobaState.HoldsLevel)
        {
            await PushStateAsync(champion).ConfigureAwait(false);
            return;
        }

        // Catch-up: a champion well behind the match leader gains EXP faster, so one team
        // cannot run away with the game.
        if (champion.CurrentMap is { } map)
        {
            var leaderLevel = MobaMapSnapshot.Champions(map)
                .Where(p => p.IsMobaClone)
                .Select(p => p.MobaLevel)
                .DefaultIfEmpty(champion.MobaLevel)
                .Max();

            if (leaderLevel - champion.MobaLevel >= MobaLevels.CatchUpLevelGap)
            {
                amount = (long)(amount * MobaLevels.CatchUpExpMultiplier(MobaArena.Of(champion).Elapsed));
            }
        }

        // Pets with an EXP bonus (Panda, Skeleton).
        if (champion.Attributes is { } expAttributes && expAttributes[Stats.BonusExperienceRate] > 0)
        {
            amount = (long)(amount * (1 + expAttributes[Stats.BonusExperienceRate]));
        }

        champion.MobaExperience += amount;
        MobaIncome.Add(champion, gold: false, reason, amount);

        var leveledUp = false;
        while (champion.MobaLevel < MobaLevels.MaxLevel
               && champion.MobaExperience >= MobaLevels.ExpToNext(champion.MobaLevel))
        {
            champion.MobaExperience -= MobaLevels.ExpToNext(champion.MobaLevel);
            champion.MobaLevel++;
            var (skillPoints, buffPoints) = MobaSkills.PointsForReaching(champion, champion.MobaLevel);
            champion.MobaSkillPoints += skillPoints;
            champion.MobaBuffPoints += buffPoints;
            if (champion.SelectedCharacter is { } character)
            {
                character.LevelUpPoints += MobaStatEconomy.PointsPerLevel(champion);
                character.MasterLevelUpPoints += MobaMasterTree.PointsPerLevel;
            }

            if (champion.Attributes is { } levelAttributes)
            {
                levelAttributes[Stats.MasterLevel] = champion.MobaLevel; // shown in the master tree window
            }

            await MobaGold.GrantAsync(champion, MobaGold.LevelUpGold, "levelup").ConfigureAwait(false);

            leveledUp = true;

            champion.Logger.LogDebug("[MOBA] {Name} -> champion level {Level} (via {Reason})", champion.SelectedCharacter?.Name, champion.MobaLevel, reason);

            if (buffPoints > 0)
            {
                await champion.InvokeViewPlugInAsync<IShowMessagePlugIn>(p =>
                    p.ShowMessageAsync($"NIVEL {champion.MobaLevel} - +{buffPoints} puntos para tus buffs", MessageType.GoldenCenter)).ConfigureAwait(false);
                await champion.ShowBlueMessageAsync($"[MOBA] ¡Nivel {champion.MobaLevel}! +{buffPoints} puntos para los buffs de tu clase ({champion.MobaBuffPoints} sin gastar).").ConfigureAwait(false);
            }
            else if (skillPoints > 0)
            {
                await champion.ShowBlueMessageAsync($"[MOBA] Nivel de campeón {champion.MobaLevel} (+1 punto de habilidad, {champion.MobaSkillPoints} sin gastar).").ConfigureAwait(false);
            }
            else
            {
                await champion.ShowBlueMessageAsync($"[MOBA] Nivel de campeón {champion.MobaLevel}.").ConfigureAwait(false);
            }

            await ShowStatPointsAsync(champion).ConfigureAwait(false);

            if (champion.MobaLevel >= MobaLevels.MaxLevel)
            {
                await champion.ShowBlueMessageAsync("[MOBA] Nivel de campeón máximo alcanzado.").ConfigureAwait(false);
            }
        }

        if (leveledUp)
        {
            // Re-pin HP / mana / SD / defense to the new champion level and top them up.
            MobaProgression.ApplyLevelScaling(champion);
            MobaSummons.Refresh(champion);

            // TODO(step 3): open the milestone pick window here instead of just messaging.
        }

        await PushStateAsync(champion).ConfigureAwait(false);
        if (leveledUp)
        {
            await champion.InvokeViewPlugInAsync<IUpdateMasterStatsPlugIn>(p => p.SendMasterStatsAsync()).ConfigureAwait(false);
        }
    }

    /// <summary>Sends the champion its current level / experience / skill points for the HUD bar.</summary>
    /// <param name="champion">The champion.</param>
    public static ValueTask PushStateAsync(Player champion)
    {
        if (!champion.IsMobaClone)
        {
            return ValueTask.CompletedTask;
        }

        var toNext = champion.MobaLevel >= MobaLevels.MaxLevel ? 0 : MobaLevels.ExpToNext(champion.MobaLevel);
        var skillLevels = (champion.SelectedCharacter?.LearnedSkills ?? Enumerable.Empty<SkillEntry>())
            .Where(s => s.Skill is not null)
            .Select(s => ((short)s.Skill!.Number, (byte)(Math.Clamp(s.Level, 0, 127) | (MobaSkills.IsBuff((short)s.Skill!.Number) ? 0x80 : 0))))
            .ToList();

        return champion.InvokeViewPlugInAsync<IMobaChampionStatePlugIn>(p =>
            p.ShowChampionStateAsync(champion.MobaLevel, champion.MobaExperience, toNext, champion.MobaSkillPoints, champion.SelectedCharacter?.LevelUpPoints ?? 0, skillLevels, champion.MobaBuffPoints));
    }

    /// <summary>Grants EXP to every MOBA champion of <paramref name="team"/> on the map.</summary>
    /// <param name="map">The arena map.</param>
    /// <param name="team">The team to reward.</param>
    /// <param name="amount">The experience each champion gets.</param>
    /// <param name="reason">Log tag.</param>
    public static async ValueTask GrantToTeamAsync(GameMap map, MobaTeam team, long amount, string reason)
    {
        foreach (var champion in ChampionsOnMap(map).Where(c => MobaTeams.GetTeam(c) == team).ToList())
        {
            await GrantAsync(champion, amount, reason).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// <see cref="Player.Died"/> handler for a champion clone: rewards the enemy killer
    /// (scaled by the victim's level) and nearby enemy assisters.
    /// </summary>
    /// <param name="victim">The champion that died.</param>
    /// <param name="death">The death information (carries the killer id).</param>
    public static async Task HandleChampionDeathAsync(Player victim, DeathInformation death)
    {
        try
        {
            if (!victim.IsMobaClone || victim.CurrentMap is not { } map)
            {
                return;
            }

            // [MOBA-KILL] trace - fires for every champion death (turret / creep / champion kills alike).
            MobaTelemetry.NoteDeath(victim, string.IsNullOrEmpty(death.KillerName) ? null : death.KillerName);

            // Any death breaks the victim's own kill streak, not just one at an enemy champion's hands.
            var victimStreak = MobaGold.ResetStreak(victim);
            MobaAnnouncer.NoteDeath(victim);
            await MobaPk.ApplyAsync(victim).ConfigureAwait(false);

            if (MobaSummons.CreditedChampion(map.GetObject(death.KillerId)) is not { } killer
                || !killer.IsMobaClone
                || !MobaTeams.AreEnemies(killer, victim))
            {
                return;
            }

            killer.MobaKills++;
            victim.MobaDeaths++;
            await MobaSummons.NoteKillAsync(map, death, MobaSummons.PointsChampion).ConfigureAwait(false);

            var killExp = MobaLevels.ChampionKillExp + (victim.MobaLevel * MobaLevels.ChampionKillPerVictimLevel);

            // Stomping a much lower-level enemy is near-free EXP - stops a fed team from
            // perma-killing its way further ahead.
            if (victim.MobaLevel <= killer.MobaLevel - MobaLevels.FutileKillLevelGap)
            {
                killExp = (int)(killExp * MobaLevels.FutileKillExpMultiplier);
            }

            await GrantAsync(killer, killExp, "champion").ConfigureAwait(false);

            var killerTeam = MobaTeams.GetTeam(killer);
            var assisters = map.GetAttackablesInRange(victim.Position, MobaLevels.ShareRadius)
                .OfType<Player>()
                .Where(p => p.IsMobaClone && !ReferenceEquals(p, killer) && MobaTeams.GetTeam(p) == killerTeam)
                .ToList();

            foreach (var assister in assisters)
            {
                assister.MobaAssists++;
                await GrantAsync(assister, MobaLevels.AssistExp, "assist").ConfigureAwait(false);
            }

            await MobaGold.GrantChampionKillAsync(killer, victim, victimStreak, assisters).ConfigureAwait(false);
            await MobaPk.ApplyAsync(killer).ConfigureAwait(false);
            await MobaAnnouncer.NoteChampionKillAsync(map, killer, victim).ConfigureAwait(false);
        }
        catch
        {
            // best effort
        }
    }

    private static IEnumerable<Player> ChampionsOnMap(GameMap map)
        => map.GetAttackablesInRange(new Point(128, 128), 400).OfType<Player>().Where(p => p.IsMobaClone);
}
