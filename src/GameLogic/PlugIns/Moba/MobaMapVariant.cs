// <copyright file="MobaMapVariant.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Which arena the MOBA is played on: the current one, or the new one (design 01, "Arena del Eclipse") when the
/// environment variable <c>MOBA_MAPA</c> is <c>eclipse</c> at server start. The client reads the same variable.
/// </summary>
public static class MobaMapVariant
{
    /// <summary>Gets a value indicating whether the new arena is active.</summary>
    public static bool IsEclipse { get; } = string.Equals(Environment.GetEnvironmentVariable("MOBA_MAPA"), "eclipse", StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets the column of the middle lane.</summary>
    public static int CentreX => IsEclipse ? 128 : 118;

    /// <summary>Gets the spot of the red half which corresponds to a spot of the blue half.</summary>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <returns>The mirror image on the new arena, the 180 degree turn on the current one.</returns>
    public static (int X, int Y) Mirror(int x, int y) => IsEclipse ? (x, 255 - y) : (236 - x, 255 - y);
}
