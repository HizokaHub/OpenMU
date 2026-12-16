// <copyright file="IOptionalConfigurationUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

/// <summary>
/// An update which switches a game mode on. It is not part of the data of a new database,
/// so it's offered to be installed there, too.
/// </summary>
public interface IOptionalConfigurationUpdatePlugIn : IConfigurationUpdatePlugIn
{
}
