// <copyright file="MobaPk.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using MUnique.OpenMU.GameLogic.Views.Character;

/// <summary>
/// The PK of the arena: the color of the name of a champion shows how many champions it killed without dying, so
/// that the other team knows whom to hunt. It has no punishment; the reward for ending the streak is the shutdown
/// gold of <see cref="MobaGold"/>. The PK rules of MU don't apply to champions.
/// </summary>
public static class MobaPk
{
    /// <summary>Kills without dying from which on the champion is a player killer.</summary>
    public const int KillerStreak = 5;

    /// <summary>Kills without dying from which on the champion is a murderer.</summary>
    public const int MurdererStreak = 7;

    /// <summary>
    /// Gets the state of the name for a streak.
    /// </summary>
    /// <param name="streak">The champion kills without dying.</param>
    /// <returns>The state.</returns>
    public static HeroState StateFor(int streak) => streak switch
    {
        >= MurdererStreak => HeroState.PlayerKiller2ndStage,
        >= KillerStreak => HeroState.PlayerKiller1stStage,
        >= MobaGold.ShutdownStreakThreshold => HeroState.PlayerKillWarning,
        _ => HeroState.Normal,
    };

    /// <summary>
    /// Sets the state which the streak of the champion asks for and shows it to everybody who sees him.
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <returns>A task.</returns>
    public static async ValueTask ApplyAsync(Player champion)
    {
        if (!champion.IsMobaClone || champion.SelectedCharacter is not { } character)
        {
            return;
        }

        var state = StateFor(champion.MobaState.KillStreak);
        if (character.State == state)
        {
            return;
        }

        // No remaining seconds: it doesn't wear off with time, only with a death.
        character.State = state;
        await champion.ForEachWorldObserverAsync<IUpdateCharacterHeroStatePlugIn>(p => p.UpdateCharacterHeroStateAsync(champion), true).ConfigureAwait(false);
    }
}
