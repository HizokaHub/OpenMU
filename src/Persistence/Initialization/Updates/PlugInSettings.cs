// <copyright file="PlugInSettings.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Changes the settings of plugins within a data update.
/// </summary>
internal static class PlugInSettings
{
    /// <summary>
    /// Activates a plugin with the given configuration.
    /// </summary>
    /// <typeparam name="TPlugIn">The type of the plugin.</typeparam>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="configuration">The configuration of the plugin.</param>
    public static void Configure<TPlugIn>(IContext context, GameConfiguration gameConfiguration, object configuration)
    {
        var plugInConfiguration = GetOrCreate<TPlugIn>(context, gameConfiguration);
        plugInConfiguration.IsActive = true;
        plugInConfiguration.SetConfiguration(configuration, null);
    }

    /// <summary>
    /// Activates or deactivates a plugin.
    /// </summary>
    /// <typeparam name="TPlugIn">The type of the plugin.</typeparam>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <param name="isActive">If set to <c>true</c>, the plugin is active.</param>
    public static void SetActive<TPlugIn>(IContext context, GameConfiguration gameConfiguration, bool isActive)
    {
        GetOrCreate<TPlugIn>(context, gameConfiguration).IsActive = isActive;
    }

    private static PlugInConfiguration GetOrCreate<TPlugIn>(IContext context, GameConfiguration gameConfiguration)
    {
        var typeId = typeof(TPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (plugInConfiguration is null)
        {
            plugInConfiguration = context.CreateNew<PlugInConfiguration>();
            plugInConfiguration.SetGuid(typeId);
            plugInConfiguration.TypeId = typeId;
            gameConfiguration.PlugInConfigurations.Add(plugInConfiguration);
        }

        return plugInConfiguration;
    }
}
