// <copyright file="MuNormalBossFruit.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using MUnique.OpenMU.AttributeSystem;

/// <summary>
/// The fruit of the boss, the own prize of Hell Maine: the normal fruit item with its own level. A right click
/// gives 200 points to one stat of the class, picked by chance. It never fails and it can be traded.
/// </summary>
public static class MuNormalBossFruit
{
    /// <summary>
    /// The item group.
    /// </summary>
    public const byte Group = 13;

    /// <summary>
    /// The item number, the fruit.
    /// </summary>
    public const short Number = 15;

    /// <summary>
    /// The item level which marks a fruit of the boss; the normal fruits have 0 to 4.
    /// </summary>
    public const byte Level = 15;

    /// <summary>
    /// The points of one fruit.
    /// </summary>
    public const int Points = 200;

    /// <summary>
    /// The most points which one character can get from these fruits.
    /// </summary>
    public const int MaximumPoints = 10000;

    /// <summary>
    /// Gets the points which the next fruit gives.
    /// </summary>
    /// <param name="used">The points which the character already got from these fruits.</param>
    /// <param name="roomInStat">The points which still fit into the picked stat.</param>
    /// <returns>The points.</returns>
    public static int GetPoints(int used, double roomInStat)
        => (int)Math.Max(0, Math.Min(Math.Min(Points, MaximumPoints - used), roomInStat));

    /// <summary>
    /// Adds the points of a fruit of the boss to a stat of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The stat and the added points; <c>null</c>, if nothing fits anymore.</returns>
    public static (AttributeDefinition Stat, int Points)? TryApply(Player player)
    {
        if (player.SelectedCharacter?.CharacterClass is not { } characterClass || player.Attributes is not { } attributes)
        {
            return null;
        }

        var vault = MuNormalBossVault.Of(player.GameContext);
        var used = vault.GetBossFruitPoints(player.Name);
        var stats = characterClass.StatAttributes
            .Where(s => s.IncreasableByPlayer && s.Attribute is not null)
            .Select(s => s.Attribute!)
            .Where(a => GetPoints(used, (a.MaximumValue ?? float.MaxValue) - attributes[a]) > 0)
            .ToList();
        if (stats.Count == 0)
        {
            return null;
        }

        var stat = stats[Rand.NextInt(0, stats.Count)];
        var points = GetPoints(used, (stat.MaximumValue ?? float.MaxValue) - attributes[stat]);
        attributes[stat] += points;
        vault.AddBossFruitPoints(player.Name, points);
        return (stat, points);
    }
}
