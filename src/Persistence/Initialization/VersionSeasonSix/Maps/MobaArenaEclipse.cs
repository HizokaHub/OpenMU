// <copyright file="MobaArenaEclipse.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The new MOBA arena (map 201, "Arena del Eclipse"), next to the current one (<see cref="MobaArena"/>).
/// Its walk mask (<c>Terrain202.att</c>) is the one of <c>docs/mapa100/eclipse</c>.
/// </summary>
internal class MobaArenaEclipse : BaseMapInitializer
{
    /// <summary>
    /// The number of the map.
    /// </summary>
    internal const byte Number = 201;

    /// <summary>
    /// The name of the map.
    /// </summary>
    internal const string Name = "MOBA Eclipse";

    /// <summary>
    /// Initializes a new instance of the <see cref="MobaArenaEclipse"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public MobaArenaEclipse(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <inheritdoc/>
    protected override byte MapNumber => Number;

    /// <inheritdoc/>
    protected override string MapName => Name;
}
