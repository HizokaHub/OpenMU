// <copyright file="MuNormalVaultWindowTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the buttons of the window of the vault of the boss prizes.
/// </summary>
[TestFixture]
public class MuNormalVaultWindowTest
{
    /// <summary>
    /// A button takes its own prize, "all" takes everything, and a position which is gone takes nothing.
    /// </summary>
    [Test]
    public void ButtonsTakeTheRightPrizes()
    {
        MuNormalBossVault.Prize[] prizes = [new(13, 1, 24), new(14, 13, 0), new(14, 14, 0)];
        Assert.That(MuNormalVaultActions.Select(prizes, 1), Is.EqualTo(new[] { prizes[1] }));
        Assert.That(MuNormalVaultActions.Select(prizes, MuNormalVaultActions.All), Is.EqualTo(prizes));
        Assert.That(MuNormalVaultActions.Select(prizes, 3), Is.Empty);
        Assert.That(MuNormalVaultActions.Select([], 0), Is.Empty);
    }
}
