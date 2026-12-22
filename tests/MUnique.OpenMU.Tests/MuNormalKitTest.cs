// <copyright file="MuNormalKitTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.IO;
using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Tests for the welcome kit of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalKitTest
{
    /// <summary>
    /// The zen of the kit is given once per account, no matter how often its characters are deleted.
    /// </summary>
    [Test]
    public void ZenIsGivenOncePerAccount()
    {
        var directory = Path.Combine(Path.GetTempPath(), "openmu-kit-" + Guid.NewGuid().ToString("N"));
        try
        {
            var account = Guid.NewGuid();
            Assert.That(MuNormalKit.TryClaimZen(directory, account), Is.True);
            Assert.That(MuNormalKit.TryClaimZen(directory, account), Is.False);
            Assert.That(MuNormalKit.TryClaimZen(directory, Guid.NewGuid()), Is.True);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
