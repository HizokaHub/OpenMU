// <copyright file="MuNormalRulesUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Switches the base rules of the "MU normal" game on: experience, resets and Happy Hour.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("B1E6D3A4-2C97-4F58-8E0B-5A71C9D24F36")]
public class MuNormalRulesUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: base rules";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Experience x1000 with a level table of twice the experience (master x100), reset without losing stats with its zen costs, Happy Hour at 13:00 and 21:00 and the rules of the MU normal game. Only for the MU normal server.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalRules;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // The announced rate is 1000. The level table asks for twice the experience,
        // so characters level as fast as with a rate of 500 on the original table.
        // The Dark Horse is part of the Dark Lord from the start: no minimum level.
        if (gameConfiguration.Items.FirstOrDefault(item => item.Group == 13 && item.Number == 4) is { } darkHorse)
        {
            foreach (var requirement in darkHorse.Requirements.Where(r => Equals(r.Attribute, Stats.Level)).ToList())
            {
                darkHorse.Requirements.Remove(requirement);
            }
        }

        gameConfiguration.ExperienceRate = 1000;
        gameConfiguration.ExperienceFormula = $"2 * ({gameConfiguration.ExperienceFormula})";
        gameConfiguration.MasterExperienceRate = 100;

        PlugInSettings.Configure<MuNormalFeaturePlugIn>(context, gameConfiguration, new MuNormalConfiguration());
        PlugInSettings.Configure<ResetFeaturePlugIn>(context, gameConfiguration, CreateResetConfiguration());
        PlugInSettings.Configure<HappyHourPlugIn>(context, gameConfiguration, CreateHappyHourConfiguration());

        return ValueTask.CompletedTask;
    }

    private static ResetConfiguration CreateResetConfiguration() => new()
    {
        ResetLimit = 1000,
        RequiredLevel = 400,
        LevelAfterReset = 10,
        RequiredMoney = 1_000_000,
        MultiplyRequiredMoneyByResetCount = false,
        MoneyCostTiers =
        [
            new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 1, RequiredMoney = 1_000_000 },
            new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 51, RequiredMoney = 2_000_000 },
            new ResetConfiguration.ResetMoneyCostTier { MinimumResetCount = 131, RequiredMoney = 3_000_000 },
        ],

        // The character keeps its stats, so a reset doesn't give any points.
        ResetStats = false,
        PointsPerReset = 0,
        MultiplyPointsByResetCount = false,
        ReplacePointsPerReset = false,
        MoveHome = true,
        LogOut = false,
    };

    private static HappyHourConfiguration CreateHappyHourConfiguration() => new()
    {
        TaskDuration = TimeSpan.FromHours(1),
        PreStartMessageDelay = TimeSpan.Zero,
        StartMessage = "¡Empezó la Hora Feliz: experiencia x1,5 durante una hora!",
        EndMessage = "Terminó la Hora Feliz.",
        Timetable = [new TimeOnly(13, 0), new TimeOnly(21, 0)],
        ExperienceMultiplier = 1.5f,
    };

}
