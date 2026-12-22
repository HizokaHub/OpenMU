// <copyright file="IShowBossBannerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// The state of the banner which offers the boss rooms.
/// </summary>
public enum BossBannerState : byte
{
    /// <summary>The boss appears soon, the player can register.</summary>
    Register = 1,

    /// <summary>The player is registered and enters when the time runs out.</summary>
    Registered = 2,

    /// <summary>The boss is alive, the player can enter.</summary>
    Enter = 3,
}

/// <summary>
/// Interface of a view whose implementation shows the banner of the boss rooms.
/// </summary>
public interface IShowBossBannerPlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows the banner. The client drops it by itself when it's not sent again within a few seconds.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="seconds">The seconds until the boss appears, or until the room closes.</param>
    /// <param name="title">The name of the boss.</param>
    /// <returns>A task.</returns>
    ValueTask ShowBossBannerAsync(BossBannerState state, int seconds, string title);
}
