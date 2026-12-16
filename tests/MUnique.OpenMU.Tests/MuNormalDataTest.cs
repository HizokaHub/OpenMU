// <copyright file="MuNormalDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;
using DataInitialization = MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization;

/// <summary>
/// Tests for the data updates of the "MU normal" game.
/// </summary>
[TestFixture]
public class MuNormalDataTest
{
    /// <summary>
    /// Verifies that the rules are not part of a new database, but can be applied as an update.
    /// </summary>
    [Test]
    public async Task BaseRulesUpdateAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);

        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var installed = await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false);
        Assert.That(installed.Any(u => u.Version == (int)UpdateVersion.MuNormalRules), Is.False);
        Assert.That(configuration.ExperienceRate, Is.EqualTo(1));

        await new MuNormalRulesUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(configuration.ExperienceRate, Is.EqualTo(500));
        Assert.That(configuration.MasterExperienceRate, Is.EqualTo(100));

        var reset = Read<ResetFeaturePlugIn, ResetConfiguration>(configuration);
        Assert.That(reset.ResetStats, Is.False);
        Assert.That(reset.PointsPerReset, Is.Zero);
        Assert.That(reset.LogOut, Is.False);
        Assert.That(ResetProgressionCalculator.Calculate(50, 0, reset).RequiredZen, Is.EqualTo(2_000_000));
        Assert.That(ResetProgressionCalculator.Calculate(50, 0, reset).PointsForReset, Is.Zero);
        Assert.That(Read<MuNormalFeaturePlugIn, MuNormalConfiguration>(configuration).MinimumResetsForMaster, Is.EqualTo(130));
    }

    private static TConfiguration Read<TPlugIn, TConfiguration>(GameConfiguration configuration)
        where TConfiguration : class
    {
        var plugIn = configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(TPlugIn).GUID);
        Assert.That(plugIn.IsActive, Is.True);
        return plugIn.GetConfiguration<TConfiguration>(null)!;
    }
}
