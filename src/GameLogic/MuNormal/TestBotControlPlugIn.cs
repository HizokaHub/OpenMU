// <copyright file="TestBotControlPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Starts the <see cref="TestBotControl"/> of a game.
/// </summary>
[Guid("A8D2F4C6-5B1E-4E07-9C3A-6F2B8D0E1A74")]
[PlugIn]
[Display(Name = "Test bot control", Description = "Orders for test bots through files in the folder 'bots' next to the server.")]
public class TestBotControlPlugIn : IPeriodicTaskPlugIn
{
    private static readonly ConditionalWeakTable<GameContext, Task> Running = new();

    /// <inheritdoc />
    public ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        _ = Running.GetValue(gameContext, context => Task.Run(() => new TestBotControl(context).RunAsync()));
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        // Nothing to force: the orders are read all the time.
    }
}
