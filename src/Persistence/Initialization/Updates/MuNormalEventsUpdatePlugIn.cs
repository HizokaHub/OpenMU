// <copyright file="MuNormalEventsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The event calendar and the travel levels of the "MU normal" game.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("2E7A91C4-0D58-4F6B-8C13-A9B45E62D7F0")]
public class MuNormalEventsUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: event calendar and travel";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Blood Castle, Chaos Castle and Devil Square every 2 hours at different minutes, White Wizard twice a day, no red dragon invasion, Chile time, Swamp from level 340 and Vulcanus from level 400. Only for the MU normal server.";

    private const string TimeZoneId = "America/Santiago";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalEvents;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 16, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        SetTimetable<BloodCastleStartPlugIn, BloodCastleStartConfiguration>(context, gameConfiguration, BloodCastleStartConfiguration.Default, EveryTwoHours(0, 5));
        SetTimetable<ChaosCastleStartPlugIn, ChaosCastleStartConfiguration>(context, gameConfiguration, ChaosCastleStartConfiguration.Default, EveryTwoHours(0, 35));
        SetTimetable<DevilSquareStartPlugIn, DevilSquareStartConfiguration>(context, gameConfiguration, DevilSquareStartConfiguration.Default, EveryTwoHours(1, 5));
        SetTimetable<WhiteWizardInvasionPlugIn, PeriodicInvasionConfiguration>(context, gameConfiguration, InvasionConfigurationDefaults.WhiteWizard, [new TimeOnly(15, 0), new TimeOnly(23, 0)]);
        PlugInSettings.SetActive<RedDragonInvasionPlugIn>(context, gameConfiguration, false);

        SetTravelLevel(gameConfiguration, "PeaceSwamp", 340);
        SetTravelLevel(gameConfiguration, "Vulcanus", 400);

        foreach (var systemConfiguration in await context.GetAsync<SystemConfiguration>().ConfigureAwait(false))
        {
            systemConfiguration.TimeZoneId = TimeZoneId;
        }
    }

    private static List<TimeOnly> EveryTwoHours(int firstHour, int minute)
        => Enumerable.Range(0, 12).Select(i => new TimeOnly(firstHour + (2 * i), minute)).ToList();

    /// <summary>
    /// Changes the timetable of an event and keeps the rest of its settings. The stored settings are changed
    /// as JSON, because their format depends on the reference handler which wrote them.
    /// </summary>
    private static void SetTimetable<TPlugIn, TConfiguration>(IContext context, GameConfiguration gameConfiguration, TConfiguration defaultConfiguration, List<TimeOnly> timetable)
        where TConfiguration : PeriodicTaskConfiguration
    {
        var typeId = typeof(TPlugIn).GUID;
        var existing = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (existing is not null
            && !string.IsNullOrWhiteSpace(existing.CustomConfiguration)
            && JsonNode.Parse(existing.CustomConfiguration) is JsonObject settings)
        {
            var times = timetable.Select(time => (JsonNode)JsonValue.Create(time.ToString("HH:mm:ss", CultureInfo.InvariantCulture))).ToArray();
            settings[nameof(PeriodicTaskConfiguration.Timetable)] = new JsonArray(times);
            existing.CustomConfiguration = settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            existing.IsActive = true;
            return;
        }

        defaultConfiguration.Timetable = timetable;
        PlugInSettings.Configure<TPlugIn>(context, gameConfiguration, defaultConfiguration);
    }

    private static void SetTravelLevel(GameConfiguration gameConfiguration, string warpName, int level)
    {
        foreach (var warp in gameConfiguration.WarpList.Where(w => w.Name.ValueInNeutralLanguage == warpName))
        {
            warp.LevelRequirement = level;
        }
    }
}
