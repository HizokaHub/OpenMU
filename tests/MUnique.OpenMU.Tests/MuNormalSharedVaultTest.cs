// <copyright file="MuNormalSharedVaultTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.IO;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the vault of the boss prizes with several game servers and a damaged file.
/// </summary>
[TestFixture]
public class MuNormalSharedVaultTest
{
    /// <summary>
    /// An account gets one turn per round, also when it changes the game server.
    /// </summary>
    [Test]
    public void OneServerPerRound()
    {
        var vault = new MuNormalBossVault(null);
        var first = new object();
        var second = new object();
        var round = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);

        Assert.That(vault.TryClaimBossRound("account", round, first), Is.True);
        Assert.That(vault.TryClaimBossRound("account", round, first), Is.True);
        Assert.That(vault.TryClaimBossRound("account", round, second), Is.False);
        Assert.That(vault.TryClaimBossRound("account", round.AddHours(1), second), Is.True);
    }

    /// <summary>
    /// A damaged file is kept aside, so the next save doesn't destroy it.
    /// </summary>
    [Test]
    public void DamagedFileIsKept()
    {
        var directory = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "boss-vault.json"), "{ half a file");
            var vault = new MuNormalBossVault(directory);
            vault.Add("account", new(14, 13, 0));

            Assert.That(Directory.GetFiles(directory, "*.bad"), Has.Length.EqualTo(1));
            Assert.That(new MuNormalBossVault(directory).GetPrizes("account"), Has.Count.EqualTo(1));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
