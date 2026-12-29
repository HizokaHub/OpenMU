// <copyright file="MobaEclipseArenaUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the new MOBA arena (map 201) next to the current one (map 200), which is not changed, and hosts it on every
/// game server which hosts the current one. Only game masters can get there (<c>/mobaeclipse</c>).
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("5E0A7D31-8C24-4B96-9F1D-B36E2A84C057")]
public class MobaEclipseArenaUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MOBA: Eclipse arena";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the new MOBA arena (map 201), only for game masters. The current arena stays as it is.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MobaEclipseArena;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Maps.Any(m => m.Number == MobaArenaEclipse.Number))
        {
            return;
        }

        var current = gameConfiguration.Maps.First(m => m.Number == MobaArena.Number);
        new MobaArenaEclipse(context, gameConfiguration).Initialize();
        var eclipse = gameConfiguration.Maps.First(m => m.Number == MobaArenaEclipse.Number);
        eclipse.SafezoneMap = current.SafezoneMap;
        eclipse.ExpMultiplier = current.ExpMultiplier;

        foreach (var server in await context.GetAsync<GameServerConfiguration>().ConfigureAwait(false))
        {
            if (server.Maps.Any(m => m.Number == MobaArena.Number))
            {
                server.Maps.Add(eclipse);
            }
        }
    }
}
