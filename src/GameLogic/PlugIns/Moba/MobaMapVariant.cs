// <copyright file="MobaMapVariant.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// The arenas the MOBA is played on: the current one (map 200) and the new one (map 201, design 01, "Arena del
/// Eclipse"). Both exist at the same time; only game masters can go to the new one for now.
/// </summary>
public sealed class MobaMapVariant
{
    /// <summary>The map number of the current arena.</summary>
    public const ushort ClassicNumber = 200;

    /// <summary>The map number of the new arena.</summary>
    public const ushort EclipseNumber = 201;

    private MobaMapVariant(ushort number)
    {
        this.Number = number;
    }

    /// <summary>Gets the current arena.</summary>
    public static MobaMapVariant Classic { get; } = new(ClassicNumber);

    /// <summary>Gets the new arena.</summary>
    public static MobaMapVariant Eclipse { get; } = new(EclipseNumber);

    /// <summary>Gets the map number.</summary>
    public ushort Number { get; }

    /// <summary>Gets a value indicating whether this is the new arena.</summary>
    public bool IsEclipse => this.Number == EclipseNumber;

    /// <summary>Gets the column of the middle lane.</summary>
    public int CentreX => this.IsEclipse ? 128 : 118;

    /// <summary>Gets whether a map number is one of the arenas.</summary>
    /// <param name="mapNumber">The map number.</param>
    /// <returns><see langword="true"/> for an arena.</returns>
    public static bool IsArena(int mapNumber) => mapNumber is ClassicNumber or EclipseNumber;

    /// <summary>Gets the arena of a map number; every other number gives the current arena.</summary>
    /// <param name="mapNumber">The map number.</param>
    /// <returns>The arena.</returns>
    public static MobaMapVariant Of(int mapNumber) => mapNumber == EclipseNumber ? Eclipse : Classic;

    /// <summary>Gets the arena of a map; without a map (or on another map) the current arena.</summary>
    /// <param name="map">The map.</param>
    /// <returns>The arena.</returns>
    public static MobaMapVariant Of(GameMap? map) => Of(map?.MapId ?? ClassicNumber);

    /// <summary>Gets the spot of the red half which corresponds to a spot of the blue half.</summary>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <returns>The mirror image on the new arena, the 180 degree turn on the current one.</returns>
    public (int X, int Y) Mirror(int x, int y) => this.IsEclipse ? (x, 255 - y) : (236 - x, 255 - y);
}
