// <copyright file="MuNormalRulesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.Resets;

/// <summary>
/// Tests for the rules of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalRulesTest
{
    private static readonly DateTime Wednesday = new(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime Saturday = new(2026, 12, 19, 15, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Verifies the eight room ranks.
    /// </summary>
    [TestCase(0, 30, 1)]
    [TestCase(0, 200, 1)]
    [TestCase(0, 201, 2)]
    [TestCase(1, 10, 3)]
    [TestCase(5, 400, 3)]
    [TestCase(6, 10, 4)]
    [TestCase(21, 10, 5)]
    [TestCase(41, 10, 6)]
    [TestCase(61, 10, 7)]
    [TestCase(90, 10, 7)]
    [TestCase(91, 10, 8)]
    [TestCase(1000, 400, 8)]
    public void RoomRank(int resets, int level, int expectedRank)
    {
        Assert.That(RoomRanks.GetRank(resets, level), Is.EqualTo(expectedRank));
    }

    /// <summary>
    /// Verifies weekend bonus and cap of the experience multiplier.
    /// </summary>
    [TestCase(false, 1.0f, 1000)]
    [TestCase(true, 1.0f, 1500)]
    [TestCase(false, 1.4f, 1400)]
    [TestCase(true, 1.8f, 2700)]
    [TestCase(true, 2.7f, 3000)]
    [TestCase(false, 4.0f, 3000)]
    public void ExperienceMultiplier(bool isWeekend, float playerRate, float expected)
    {
        var rules = new MuNormalConfiguration();

        var multiplier = rules.GetExperienceMultiplier(1000, playerRate, isWeekend ? Saturday : Wednesday);

        Assert.That(multiplier, Is.EqualTo(expected).Within(0.01));
    }

    /// <summary>
    /// Verifies that the weekend is decided by the time of Chile, not by UTC.
    /// </summary>
    [Test]
    public void WeekendFollowsTheConfiguredTimeZone()
    {
        var rules = new MuNormalConfiguration();

        // Monday, 01:00 UTC, which is still sunday evening in Chile.
        Assert.That(rules.IsWeekend(new DateTime(2026, 12, 21, 1, 0, 0, DateTimeKind.Utc)), Is.True);
        Assert.That(rules.IsWeekend(new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc)), Is.False);
    }

    /// <summary>
    /// Verifies the factors of party members.
    /// </summary>
    [Test]
    public void PartyFactors()
    {
        var rules = new MuNormalConfiguration { FullPartyExperienceFactor = 0.6f };

        Assert.That(rules.GetPartyExperienceFactor(1), Is.EqualTo(1));
        Assert.That(rules.GetPartyExperienceFactor(3), Is.EqualTo(0.8f).Within(0.001));
        Assert.That(rules.GetPartyExperienceFactor(5), Is.EqualTo(0.6f).Within(0.001));
        Assert.That(rules.GetPartyRankFactor(6, 8), Is.EqualTo(1));
        Assert.That(rules.GetPartyRankFactor(5, 8), Is.EqualTo(0.5f));
    }

    /// <summary>
    /// Verifies that the master experience is locked until the required resets, only when the rules are active.
    /// </summary>
    [Test]
    public async Task MasterExperienceUnlocksWithResetsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        Assert.That(player.IsMasterExperienceUnlocked(), Is.True);

        player.GameContext.FeaturePlugIns.AddPlugIn(new MuNormalFeaturePlugIn { Configuration = new MuNormalConfiguration() }, true);
        player.Attributes![Stats.Resets] = 129;
        Assert.That(player.IsMasterExperienceUnlocked(), Is.False);

        player.Attributes[Stats.Resets] = 130;
        Assert.That(player.IsMasterExperienceUnlocked(), Is.True);
    }

    /// <summary>
    /// Verifies the money costs of the reset tiers.
    /// </summary>
    [TestCase(0, 1_000_000)]
    [TestCase(49, 1_000_000)]
    [TestCase(50, 2_000_000)]
    [TestCase(129, 2_000_000)]
    [TestCase(130, 3_000_000)]
    [TestCase(999, 3_000_000)]
    public void ResetMoneyTiers(int currentResetCount, int expectedZen)
    {
        var configuration = new ResetConfiguration
        {
            RequiredMoney = 1,
            MultiplyRequiredMoneyByResetCount = true,
            MoneyCostTiers =
            [
                new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 1, RequiredMoney = 1_000_000 },
                new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 51, RequiredMoney = 2_000_000 },
                new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 131, RequiredMoney = 3_000_000 },
            ],
        };

        var progression = ResetProgressionCalculator.Calculate(currentResetCount, 0, configuration);

        Assert.That(progression.RequiredZen, Is.EqualTo(expectedZen));
    }

    /// <summary>
    /// Verifies the zen which a killed player loses.
    /// </summary>
    [TestCase(false, false, 3, 0)]
    [TestCase(false, true, 3, 0)]
    [TestCase(true, false, 6, 3)]
    [TestCase(true, true, 10, 5)]
    public void ZenLossOfPlayerKill(bool victimIsKiller, bool killerIsKiller, int inventory, int vault)
    {
        var rules = new MuNormalConfiguration();

        Assert.That(rules.GetZenLossPercentages(victimIsKiller, killerIsKiller), Is.EqualTo((inventory, vault)));
    }

    /// <summary>
    /// Verifies that the zen goes to the killer, but only once in a while for the same victim.
    /// </summary>
    [Test]
    public async Task ZenMovesToTheKillerAsync()
    {
        var killer = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var victim = await PlayerTestHelper.CreatePlayerAsync(killer.GameContext).ConfigureAwait(false);
        killer.GameContext.FeaturePlugIns.AddPlugIn(new MuNormalFeaturePlugIn { Configuration = new MuNormalConfiguration() }, true);
        killer.SelectedCharacter!.Name = "Killer";
        victim.SelectedCharacter!.Name = "Victim";
        killer.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        killer.Money = 0;
        victim.Money = 1_000_000;

        Assert.That(MuNormalPvp.TransferZenOfKill(victim, killer), Is.EqualTo(30_000));
        Assert.That(MuNormalPvp.TransferZenOfKill(victim, killer), Is.EqualTo(0));
        Assert.That(victim.Money, Is.EqualTo(970_000));
        Assert.That(killer.Money, Is.EqualTo(30_000));
    }

    /// <summary>
    /// Verifies that a much weaker player can't be attacked first.
    /// </summary>
    [Test]
    public async Task WeakPlayersCantBeAttackedFirstAsync()
    {
        var strong = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var weak = await PlayerTestHelper.CreatePlayerAsync(strong.GameContext).ConfigureAwait(false);
        strong.GameContext.FeaturePlugIns.AddPlugIn(new MuNormalFeaturePlugIn { Configuration = new MuNormalConfiguration() }, true);
        strong.Attributes![Stats.Level] = 400;
        weak.Attributes![Stats.Level] = 200;

        Assert.That(weak.IsMuNormalAttackAllowed(strong), Is.False);
        Assert.That(strong.IsMuNormalAttackAllowed(weak), Is.True);

        weak.Attributes[Stats.Level] = 280;
        Assert.That(weak.IsMuNormalAttackAllowed(strong), Is.True);
    }

    /// <summary>
    /// Verifies that floods and repetitions in the chat are stopped.
    /// </summary>
    [Test]
    public async Task ChatFloodIsStoppedAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.FeaturePlugIns.AddPlugIn(new MuNormalFeaturePlugIn { Configuration = new MuNormalConfiguration() }, true);
        var now = Wednesday;

        Assert.That(MuNormalChatGuard.Allow(player, "hola", now), Is.True);
        Assert.That(MuNormalChatGuard.Allow(player, "hola", now), Is.True);
        Assert.That(MuNormalChatGuard.Allow(player, "hola", now), Is.False);
        Assert.That(MuNormalChatGuard.Allow(player, "a", now), Is.True);
        Assert.That(MuNormalChatGuard.Allow(player, "b", now), Is.True);
        Assert.That(MuNormalChatGuard.Allow(player, "c", now), Is.True);
        Assert.That(MuNormalChatGuard.Allow(player, "d", now), Is.False);
        Assert.That(MuNormalChatGuard.Allow(player, "d", now.AddSeconds(11)), Is.True);
    }
}
