// <copyright file="MuNormalFeaturePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Switches on the rules of the "MU normal" game. Without it, the game behaves like the original.
/// </summary>
[PlugIn]
[Display(Name = "MU normal rules", Description = "Experience cap and weekend bonus, zen independent of the experience rate, master after 130 resets and party rules.")]
[Guid("7F2B4C1E-5A8D-4E36-9B0A-3D61C8F4A927")]
public class MuNormalFeaturePlugIn : IFeaturePlugIn, ISupportCustomConfiguration<MuNormalConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <inheritdoc/>
    public MuNormalConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new MuNormalConfiguration();
}
