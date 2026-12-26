// <copyright file="MuNormalPvp.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;

/// <summary>
/// The rules between players of the "MU normal" game: who can attack whom and how much zen changes hands.
/// </summary>
public static class MuNormalPvp
{
    private const short ValleyOfLorenMapNumber = 30;

    private static readonly ConditionalWeakTable<IGameContext, ConcurrentDictionary<(string Killer, string Victim), DateTime>> RecentKills = new();

    /// <summary>
    /// Gets the progress of a character over all resets.
    /// </summary>
    /// <param name="resets">The number of resets.</param>
    /// <param name="level">The level.</param>
    /// <returns>The progress.</returns>
    public static int GetProgress(int resets, int level) => (resets * 400) + level;

    /// <summary>
    /// Determines whether the attacks of a player pass over the target without hurting it: members of the own party,
    /// and in a guild war everyone of the own side. In a duel against each other nothing is spared.
    /// </summary>
    /// <param name="attacker">The attacker.</param>
    /// <param name="target">The target.</param>
    /// <returns><c>true</c>, if the target is an ally which is not hit.</returns>
    public static bool IsSparedAlly(Player attacker, IAttackable target)
    {
        if (target is not Player other
            || ReferenceEquals(other, attacker)
            || MuNormalBuffs.GetRules(attacker) is null
            || (attacker.DuelRoom is { } duel && ReferenceEquals(duel, other.DuelRoom)))
        {
            return false;
        }

        if (attacker.Party is { } party && ReferenceEquals(party, other.Party))
        {
            return true;
        }

        return attacker.GuildWarContext is { } war
            && other.GuildWarContext is { } otherWar
            && ReferenceEquals(war.Score, otherWar.Score)
            && war.Team == otherWar.Team;
    }

    /// <summary>
    /// Determines whether an attack on a player is allowed.
    /// </summary>
    /// <param name="defender">The attacked player.</param>
    /// <param name="attacker">The attacker, which can also be a summoned monster of a player.</param>
    /// <returns><c>false</c>, if the defender is too weak to be attacked first.</returns>
    public static bool IsMuNormalAttackAllowed(this Player defender, IAttacker attacker)
    {
        var attackerPlayer = attacker as Player ?? (attacker as Monster)?.SummonedBy ?? (attacker as Pet.AttackerSurrogate)?.Owner;

        // No attack hurts an ally: single target skills, normal hits, pets and summons included.
        if (attackerPlayer is not null && IsSparedAlly(attackerPlayer, defender))
        {
            return false;
        }

        if (attackerPlayer is null
            || attackerPlayer == defender
            || attackerPlayer.IsMobaClone
            || defender.IsMobaClone
            || defender.GameContext.GetMuNormalRules() is not { MinimumProgressPercentToAttack: > 0 } rules)
        {
            return true;
        }

        if (attackerPlayer.DuelRoom is not null
            || MuNormalBossRoom.IsPvpMap(defender.CurrentMap)
            || defender.CurrentMiniGame?.AllowPlayerKilling is true
            || defender.CurrentMap?.Definition.Number == ValleyOfLorenMapNumber
            || defender.SelectedCharacter?.State >= HeroState.PlayerKiller1stStage
            || attackerPlayer.IsSelfDefenseActive(defender)
            || (attackerPlayer.GuildWarContext is not null && defender.GuildWarContext is not null)
            || (attackerPlayer.GuildStatus is { } attackerGuild
                && defender.GuildStatus is { } defenderGuild
                && attackerPlayer.GameContext is IGameServerContext serverContext
                && serverContext.AreGuildsRival(attackerGuild.GuildId, defenderGuild.GuildId)))
        {
            return true;
        }

        return GetProgress(defender) * 100L >= GetProgress(attackerPlayer) * (long)rules.MinimumProgressPercentToAttack;
    }

    /// <summary>
    /// Gets the percentages of zen which a killed player loses to another player.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <param name="victimIsPlayerKiller">If set to <c>true</c>, the killed player is a player killer.</param>
    /// <param name="killerIsPlayerKiller">If set to <c>true</c>, the killer is a player killer.</param>
    /// <returns>The percentage of the inventory money and of the vault money.</returns>
    public static (int Inventory, int Vault) GetZenLossPercentages(this MuNormalConfiguration rules, bool victimIsPlayerKiller, bool killerIsPlayerKiller)
    {
        if (!victimIsPlayerKiller)
        {
            return (rules.ZenPercentOfNormalVictim, 0);
        }

        var inventory = killerIsPlayerKiller ? rules.ZenPercentOfPlayerKillerByPlayerKiller : rules.ZenPercentOfPlayerKillerVictim;
        return (inventory, inventory / 2);
    }

    /// <summary>
    /// Moves the zen of a killed player to the killer.
    /// </summary>
    /// <param name="killed">The killed player.</param>
    /// <param name="killer">The killer.</param>
    /// <returns>The moved amount.</returns>
    public static int TransferZenOfKill(Player killed, Player killer)
    {
        if (killed == killer
            || killed.IsMobaClone
            || killer.IsMobaClone
            || killer.DuelRoom is not null
            || killed.GameContext.GetMuNormalRules() is not { } rules)
        {
            return 0;
        }

        var recentKills = RecentKills.GetValue(killed.GameContext, _ => new());
        var key = (killer.Name, killed.Name);
        var now = DateTime.UtcNow;
        if (recentKills.TryGetValue(key, out var lastKill) && now - lastKill < rules.SameVictimCooldown)
        {
            return 0;
        }

        recentKills[key] = now;

        // The kills in the room of a boss make the PK ranking of that boss; the same cooldown against killing the same victim again and again.
        if (MuNormalBossRoom.GetPvpBoss(killed.CurrentMap) is { } boss)
        {
            MuNormalBossVault.Of(killed.GameContext).AddPkKill(boss, killer.Name);
        }
        var (inventoryPercent, vaultPercent) = rules.GetZenLossPercentages(
            killed.SelectedCharacter?.State >= HeroState.PlayerKiller1stStage,
            killer.SelectedCharacter?.State >= HeroState.PlayerKiller1stStage);

        var moved = 0;
        var fromInventory = (int)(killed.Money * (long)inventoryPercent / 100);
        if (fromInventory > 0 && killer.TryAddMoney(fromInventory))
        {
            killed.TryRemoveMoney(fromInventory);
            moved += fromInventory;
        }

        var vault = killed.Account?.Vault;
        var fromVault = (int)((vault?.Money ?? 0) * (long)vaultPercent / 100);
        if (vault is not null && fromVault > 0 && killer.TryAddMoney(fromVault))
        {
            vault.Money -= fromVault;
            moved += fromVault;
        }

        MuNormalJournal.Write(killed.GameContext, "pvp", new { killer = killer.Name, victim = killed.Name, map = killed.CurrentMap?.Definition.Number, zen = moved });
        return moved;
    }

    private static int GetProgress(Player player)
        => player.Attributes is { } attributes
            ? GetProgress((int)attributes[Stats.Resets], (int)attributes[Stats.Level])
            : 0;
}
