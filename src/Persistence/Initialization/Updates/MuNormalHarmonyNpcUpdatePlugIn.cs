// <copyright file="MuNormalHarmonyNpcUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Puts Elphis, who turns a gemstone into a jewel of harmony, into Aida. Her only other place is the map of the
/// Kanturu event, which no player can reach.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("7B1C9E24-5A36-4D0F-8C71-2E94B6A3D5F8")]
public class MuNormalHarmonyNpcUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: harmony NPC";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Puts Elphis into Aida, next to the other harmony NPCs. Only for the MU normal server.";

    private const short Elphis = 368;

    private const short Aida = 33;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalHarmonyNpc;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.First(m => m.Number == Aida);
        var elphis = gameConfiguration.Monsters.First(m => m.Number == Elphis);
        if (map.MonsterSpawns.All(s => s.MonsterDefinition != elphis))
        {
            var spawn = context.CreateNew<MonsterSpawnArea>();
            spawn.SetGuid(Aida, Elphis);
            spawn.GameMap = map;
            spawn.MonsterDefinition = elphis;
            spawn.X1 = spawn.X2 = 82;
            spawn.Y1 = spawn.Y2 = 13;
            spawn.Direction = Direction.South;
            spawn.Quantity = 1;
            spawn.SpawnTrigger = SpawnTrigger.Automatic;
            map.MonsterSpawns.Add(spawn);
        }

        return ValueTask.CompletedTask;
    }
}
