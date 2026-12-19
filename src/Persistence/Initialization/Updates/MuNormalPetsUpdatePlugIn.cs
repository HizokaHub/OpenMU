// <copyright file="MuNormalPetsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The pets of the "MU normal" game: the pet in the pet slot gives the same as the same pet carried in the inventory.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("94BA9777-1670-49A6-A3D6-333005F29470")]
public class MuNormalPetsUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: pets";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Stores the reduced pet bonuses of the MU normal game in the database. Not needed: the MU normal server already sets these numbers in memory on its own. Only for the MU normal server.";

    private const byte PetGroup = 13;

    // The attributes which the update sets: what a pet has of them is replaced, everything else (speeds, flags) stays.
    private static readonly AttributeDefinition[] Managed =
    [
        Stats.AttackDamageIncrease, Stats.DamageReceiveDecrement, Stats.MaximumHealth, Stats.BonusExperienceRate, Stats.MoneyAmountRate,
        Stats.DefenseFinal, Stats.AttackSpeedAny, Stats.MinimumPhysBaseDmg, Stats.MaximumPhysBaseDmg, Stats.MinimumWizBaseDmg,
        Stats.MaximumWizBaseDmg, Stats.MinimumCurseBaseDmg, Stats.MaximumCurseBaseDmg,
    ];

    // The same numbers as MuNormalPets.
    private static readonly Dictionary<short, (AttributeDefinition Attribute, float Value, AggregateType Aggregate)[]> Pets = new()
    {
        [0] = [(Stats.DamageReceiveDecrement, 0.95f, AggregateType.Multiplicate), (Stats.MaximumHealth, 75f, AggregateType.AddRaw)],
        [1] = [(Stats.AttackDamageIncrease, 1.05f, AggregateType.Multiplicate)],
        [3] = [(Stats.AttackDamageIncrease, 1.06f, AggregateType.Multiplicate), (Stats.DamageReceiveDecrement, 0.95f, AggregateType.Multiplicate)],
        [64] = [(Stats.AttackDamageIncrease, 1.08f, AggregateType.Multiplicate), (Stats.AttackSpeedAny, 5f, AggregateType.AddRaw)],
        [65] = [(Stats.DamageReceiveDecrement, 0.92f, AggregateType.Multiplicate), (Stats.MaximumHealth, 75f, AggregateType.AddRaw)],
        [80] = [(Stats.BonusExperienceRate, 0.08f, AggregateType.AddRaw), (Stats.DamageReceiveDecrement, 0.97f, AggregateType.Multiplicate)],
        [106] = [(Stats.MoneyAmountRate, 1.08f, AggregateType.Multiplicate), (Stats.DamageReceiveDecrement, 0.97f, AggregateType.Multiplicate)],
        [123] = [(Stats.AttackDamageIncrease, 1.04f, AggregateType.Multiplicate), (Stats.BonusExperienceRate, 0.05f, AggregateType.AddRaw)],
    };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalPets;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var managedIds = Managed.Select(a => a.Id).ToHashSet();
        foreach (var (number, bonuses) in Pets)
        {
            if (gameConfiguration.Items.FirstOrDefault(i => i.Group == PetGroup && i.Number == number) is not { } pet)
            {
                continue;
            }

            foreach (var old in pet.BasePowerUpAttributes.Where(p => p.TargetAttribute is { } target && managedIds.Contains(target.Id)).ToList())
            {
                pet.BasePowerUpAttributes.Remove(old);
                await context.DeleteAsync(old).ConfigureAwait(false);
            }

            foreach (var (attribute, value, aggregate) in bonuses)
            {
                var powerUp = context.CreateNew<ItemBasePowerUpDefinition>();
                powerUp.TargetAttribute = attribute.GetPersistent(gameConfiguration);
                powerUp.BaseValue = value;
                powerUp.AggregateType = aggregate;
                pet.BasePowerUpAttributes.Add(powerUp);
            }
        }
    }
}
