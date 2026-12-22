// <copyright file="MuNormalTalismanUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.MuNormal;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The talisman of luck of the "MU normal" game, the own prize of Zaikan.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("3C0D7A52-8E41-4B7F-9C15-6A2F4D8B1E90")]
public class MuNormalTalismanUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: talisman";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Creates the talisman of luck, the prize of Zaikan. Only for the MU normal server.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalTalisman;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (!gameConfiguration.Items.Any(i => i.Group == MuNormalTalisman.Group && i.Number == MuNormalTalisman.Number))
        {
            var talisman = context.CreateNew<ItemDefinition>();
            talisman.Name = "Talisman of Luck";
            talisman.Group = MuNormalTalisman.Group;
            talisman.Number = MuNormalTalisman.Number;

            // The client shows the durability as the added percentage. It can't be stacked beyond it.
            talisman.Durability = MuNormalTalisman.Points;
            talisman.Width = 1;
            talisman.Height = 1;
            talisman.SetGuid(talisman.Group, talisman.Number);
            gameConfiguration.Items.Add(talisman);
        }

        return ValueTask.CompletedTask;
    }
}
