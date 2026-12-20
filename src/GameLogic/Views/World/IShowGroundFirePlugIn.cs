// <copyright file="IShowGroundFirePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Views.World;

/// <summary>
/// Interface of a view whose implementation shows the fire on the ground.
/// </summary>
public interface IShowGroundFirePlugIn : IViewPlugIn
{
    /// <summary>
    /// Shows all patches of fire which are on the ground; an empty list puts them out.
    /// </summary>
    /// <param name="patches">The patches.</param>
    /// <returns>A task.</returns>
    ValueTask ShowGroundFireAsync(IReadOnlyList<GroundFire> patches);
}

/// <summary>
/// A square of fire on the ground.
/// </summary>
/// <param name="X">The column of the center.</param>
/// <param name="Y">The row of the center.</param>
/// <param name="Radius">The tiles it reaches to each side.</param>
/// <param name="IsBurning">Whether it burns already; otherwise it's only announced.</param>
/// <param name="IsWater">Whether it's a burst of water of the Hydra instead of fire.</param>
public sealed record GroundFire(byte X, byte Y, byte Radius, bool IsBurning, bool IsWater = false, bool IsPoison = false);
