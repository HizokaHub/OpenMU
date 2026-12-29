// <copyright file="SelectCharacterAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Character;

using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.Persistence;

/// <summary>
/// Action to select a character and enter the world with it.
/// </summary>
public class SelectCharacterAction
{
    /// <summary>
    /// Selects the character and enters the world.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="characterName">Name of the character.</param>
    public async ValueTask SelectCharacterAsync(Player player, string characterName)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        if (player.PlayerState.CurrentState != PlayerState.CharacterSelection)
        {
            player.Logger.LogError("Could not select character because of wrong current player state: {0}", player.PlayerState.CurrentState);
            await player.DisconnectAsync().ConfigureAwait(false);
            return;
        }

        var realCharacter = player.Account?.Characters.FirstOrDefault(c => c.Name.Equals(characterName));

        if (realCharacter is not null
            && player.Account is { } matchAccount
            && MobaMatchRegistry.TryGetState(matchAccount.GetId(), out var waitingState)
            && waitingState is not null)
        {
            // A champion which was dead when its player left may still be waiting to respawn. The match can end
            // meanwhile, so the match is looked up again below.
            await MobaGhostPlayer.WaitForPendingAsync(waitingState).ConfigureAwait(false);
            if (player.PlayerState.CurrentState != PlayerState.CharacterSelection)
            {
                return; // The player left while waiting.
            }
        }

        if (realCharacter is not null
            && player.Account is { } account
            && MobaMatchRegistry.TryGetClone(account.GetId(), out var clone)
            && clone is not null
            && MobaMatchRegistry.TryGetState(account.GetId(), out var championState)
            && championState is not null)
        {
            // The account is in a MOBA match: enter the world as the ephemeral clone
            // held by the registry, not the real character. Level, EXP, points, K/D/A,
            // team and cooldowns are the champion's own state object (it survives
            // reconnects); the body (health, position) comes from the ghost which stood
            // in for the disconnected player, if there is one.
            var ghostBody = await MobaGhostPlayer.TakeOverAsync(championState).ConfigureAwait(false);
            if (ghostBody is { } body)
            {
                clone.PositionX = (byte)body.Position.X;
                clone.PositionY = (byte)body.Position.Y;
            }
            else if (!championState.Placed)
            {
                // First entry: start at the team's base (the clone is built at the old arena centre, which now
                // sits next to an enemy turret).
                var baseSpot = MobaLayout.Of(championState.Arena).NearestWalkable(MobaLayout.Of(championState.Arena).ShopOf(MobaTeam.Blue).X, MobaLayout.Of(championState.Arena).ShopOf(MobaTeam.Blue).Y);
                if (championState.Team == MobaTeam.Red)
                {
                    baseSpot = MobaLayout.Of(championState.Arena).NearestWalkable(MobaLayout.Of(championState.Arena).ShopOf(MobaTeam.Red).X, MobaLayout.Of(championState.Arena).ShopOf(MobaTeam.Red).Y);
                }

                clone.PositionX = (byte)baseSpot.X;
                clone.PositionY = (byte)baseSpot.Y;
            }

            championState.Placed = true;
            championState.LastInputUtc = DateTime.UtcNow;
            championState.AfkStage = MobaAfkStage.Active;

            player.MobaRealCharacter = realCharacter;
            player.SuppressPersistence = true;
            player.IsMobaClone = true;
            player.MobaState = championState;

            // The match is played on its own map instance, or on the shared arena for the /moba shortcut.
            player.BoundMap = championState.Arena;
            player.Died -= OnMobaChampionDied;
            player.Died += OnMobaChampionDied;
            await player.SetSelectedCharacterAsync(clone).ConfigureAwait(false);
            MobaCloneFactory.OnCloneAttached(player);
            ghostBody?.Vitals?.ApplyTo(player);

            // Default team until real matchmaking assigns one; overridable with /mobateam.
            MobaTeams.Set(player, championState.Team == MobaTeam.None ? MobaTeam.Blue : championState.Team);

            var arenaMap = championState.Arena ?? await player.GameContext.GetMapAsync(MobaCloneFactory.ArenaMapNumber).ConfigureAwait(false);
            if (arenaMap is not null)
            {
                await MobaArenaBoot.EnsureAsync(arenaMap, player.GameContext).ConfigureAwait(false);
            }

            player.Logger.LogInformation("Account {0} entered the MOBA match as a clone of '{1}'.", account.LoginName, characterName);
            return;
        }

        await player.SetSelectedCharacterAsync(realCharacter).ConfigureAwait(false);
        if (player.SelectedCharacter is null)
        {
            player.Logger.LogError("Could not select character because character not found: [{0}]", characterName);
            await player.DisconnectAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Handles the death of a human MOBA champion (or its ghost): EXP / K-D-A bookkeeping and the respawn notice.
    /// </summary>
    /// <param name="sender">The champion.</param>
    /// <param name="death">The death information.</param>
    public static void OnMobaChampionDied(object? sender, DeathInformation death)
    {
        if (sender is Player victim)
        {
            _ = MobaExperience.HandleChampionDeathAsync(victim, death);
            _ = AnnounceRespawnAsync(victim);
        }
    }

    /// <summary>
    /// Tells a human champion how long the death costs. The respawn itself (delay and the
    /// spot next to the team's shop) is handled by <see cref="PlugIns.Moba.MobaRespawn"/>.
    /// </summary>
    private static async Task AnnounceRespawnAsync(Player victim)
    {
        try
        {
            if (victim is Offline.OfflinePlayer)
            {
                return;
            }

            var seconds = (int)Math.Ceiling(victim.MobaState.LastRespawnDelay.TotalSeconds);
            await victim.ShowBlueMessageAsync($"[MOBA] Reapareces en {seconds} s.").ConfigureAwait(false);
        }
        catch
        {
            // best effort
        }
    }
}