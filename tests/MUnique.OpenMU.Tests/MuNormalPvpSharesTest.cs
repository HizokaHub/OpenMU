// <copyright file="MuNormalPvpSharesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>The 60/20/10/10 share of the prize of the Red Dragon.</summary>
[TestFixture]
public class MuNormalPvpSharesTest
{
    /// <summary>The shares always add up to the whole prize.</summary>
    [Test]
    public void SharesAddUpToOne()
    {
        var party = new object();
        var shares = MuNormalPvpShares.Calculate([60, 30, 10], [party, party, null], 2);

        Assert.That(shares.Sum(), Is.EqualTo(1.0).Within(1e-9));
    }

    /// <summary>Alone, with no party, the last hit counts: 60 % damage, 10 % last hit, 10 % taking part, scaled to 1.</summary>
    [Test]
    public void WithoutPartyThatPartGoesToTheOthers()
    {
        var shares = MuNormalPvpShares.Calculate([75, 25], [null, null], 1);

        // Unscaled: a = 0.45 + 0.05, b = 0.15 + 0.05 + 0.10 = 0.30; the whole is 0.80.
        Assert.That(shares[0], Is.EqualTo(0.50 / 0.80).Within(1e-9));
        Assert.That(shares[1], Is.EqualTo(0.30 / 0.80).Within(1e-9));
    }

    /// <summary>The party with the most damage splits its 20 % equally among its members.</summary>
    [Test]
    public void TopPartySplitsItsPartEqually()
    {
        var top = new object();
        var other = new object();
        var shares = MuNormalPvpShares.Calculate([40, 20, 50], [top, top, other], -1);

        // Parties: top 60 > other 50. Unscaled: 0.6*d/110 + 0.05*... the whole is 0.90 (no last hit).
        var whole = 0.9;
        Assert.That(shares[0], Is.EqualTo((0.6 * 40 / 110 + 0.1 / 3 + 0.1) / whole).Within(1e-9));
        Assert.That(shares[1], Is.EqualTo((0.6 * 20 / 110 + 0.1 / 3 + 0.1) / whole).Within(1e-9));
        Assert.That(shares[2], Is.EqualTo((0.6 * 50 / 110 + 0.1 / 3) / whole).Within(1e-9));
    }

    /// <summary>No one: nothing to share.</summary>
    [Test]
    public void NoFightersNoShares()
    {
        Assert.That(MuNormalPvpShares.Calculate([], [], -1), Is.Empty);
    }
}
