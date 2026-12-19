// <copyright file="PlayerStateDeathTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic;

/// <summary>Whoever can be hit must be able to die, whatever window is open.</summary>
[TestFixture]
public class PlayerStateDeathTest
{
    /// <summary>Every state a player can be attacked in leads to death.</summary>
    [Test]
    public void CanDieWithAWindowOpen()
    {
        var states = new[]
        {
            PlayerState.EnteredWorld, PlayerState.NpcDialogOpened, PlayerState.PartyRequest,
            PlayerState.GuildRequest, PlayerState.TradeRequested, PlayerState.TradeOpened,
        };

        foreach (var state in states)
        {
            Assert.That(state.PossibleTransitions, Does.Contain(PlayerState.Dead), state.Name);
        }
    }
}
