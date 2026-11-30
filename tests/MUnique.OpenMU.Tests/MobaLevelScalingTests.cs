// <copyright file="MobaLevelScalingTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;

/// <summary>
/// Tests that the maximum life, mana and shield of a champion land on the level curve (<see cref="MobaProgression.SetAbsolute"/>).
/// </summary>
[TestFixture]
public class MobaLevelScalingTests
{
    /// <summary>A geared champion which reconnects already has multipliers on the attribute; the result must still be the value.</summary>
    /// <param name="multiplier">The multiplier on the attribute.</param>
    [TestCase(1.0f)]
    [TestCase(1.5f)]
    [TestCase(2.4f)]
    public void LandsOnTheValueWithMultipliers(float multiplier)
    {
        var attributes = new AttributeSystem(Array.Empty<IAttribute>(), Array.Empty<IAttribute>(), Array.Empty<AttributeRelationship>());
        attributes.AddElement(new SimpleElement(30000, AggregateType.AddRaw), Stats.MaximumMana);
        attributes.AddElement(new SimpleElement(multiplier, AggregateType.Multiplicate), Stats.MaximumMana);

        MobaProgression.SetAbsolute(attributes, Stats.MaximumMana, 3400);

        Assert.That(attributes[Stats.MaximumMana], Is.EqualTo(3400).Within(1));
    }
}
