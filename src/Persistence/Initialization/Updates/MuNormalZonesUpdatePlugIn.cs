// <copyright file="MuNormalZonesUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The hunting zones of the "MU normal" game, groups of monsters on a few fields
/// (see <c>docs/mu-normal-zonas-altas.md</c>).
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("6A0F2D8C-49B1-4C73-A5E8-2D9B17F4C360")]
public class MuNormalZonesUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: hunting zones";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the hunting zones of 5, 8 and 12 monsters and doubles the monsters of the third floor of the Dungeon. Only for the MU normal server.";

    private const short DungeonNumber = 1;

    /// <summary>
    /// The half size of a zone, so it covers 7 x 7 fields.
    /// </summary>
    private const int ZoneRadius = 3;

    /// <summary>
    /// The first spawn number of a zone, far above the numbers of the maps.
    /// </summary>
    private const short FirstSpawnNumber = 5000;

    /// <summary>
    /// The zones: map number, center, monster and number of monsters.
    /// </summary>
    public static readonly IReadOnlyList<(short Map, byte X, byte Y, string Monster, short Quantity)> Zones =
    [
        (4, 101, 170, "Cursed Wizard", 12),
        (0, 133, 183, "Skeleton Warrior", 8),
        (0, 187, 119, "Budge Dragon", 8),
        (0, 146, 74, "Bull Fighter", 8),
        (0, 78, 112, "Hound", 8),
        (3, 148, 108, "Chain Scorpion", 8),
        (3, 152, 76, "Goblin", 8),
        (51, 111, 216, "Hideous Rabbit", 8),
        (51, 36, 158, "Strange Rabbit", 8),
        (33, 115, 18, "Death Tree", 5),
        (33, 180, 18, "Death Tree", 8),
        (33, 229, 133, "Forest Orc", 5),
        (33, 226, 59, "Death Rider", 12),
        (33, 169, 127, "Death Rider", 5),
        (33, 115, 100, "Blue Golem", 5),
        (33, 195, 205, "Bloody Orc", 8),
        (33, 76, 220, "Bloody Orc", 8),
        (33, 24, 189, "Bloody Golem", 12),
        (33, 131, 192, "Bloody Golem", 5),
        (33, 52, 54, "Bloody Witch Queen", 8),
        (33, 47, 123, "Bloody Witch Queen", 12),
        (37, 181, 225, "Splinter Wolf", 5),
        (37, 46, 230, "Splinter Wolf", 5),
        (37, 121, 234, "Splinter Wolf", 8),
        (37, 233, 133, "Iron Rider", 5),
        (37, 173, 165, "Iron Rider", 12),
        (37, 224, 72, "Satyros", 5),
        (37, 180, 18, "Blade Hunter", 8),
        (37, 121, 29, "Blade Hunter", 5),
        (37, 59, 35, "Berserker", 8),
        (37, 54, 98, "Berserker", 8),
        (37, 75, 165, "Berserker Warrior", 12),
        (37, 130, 113, "Gigantis Warrior", 12),
        (80, 199, 37, "Bone Scorpion", 8),
        (80, 209, 102, "Bone Scorpion", 12),
        (80, 224, 165, "Bone Scorpion", 5),
        (80, 106, 185, "Bone Scorpion", 8),
        (80, 37, 144, "Crypta", 5),
        (80, 43, 82, "Crypos", 5),
        (81, 122, 57, "Condra", 5),
        (81, 56, 58, "Condra", 5),
        (81, 203, 69, "Condra", 5),
        (81, 146, 113, "Condra", 8),
        (81, 66, 137, "Condra", 8),
        (81, 211, 130, "Narcondra", 12),
        (57, 172, 212, "Giant Mammoth", 12),
        (57, 150, 134, "Ice Giant", 8),
        (57, 208, 154, "Ice Giant", 5),
        (57, 136, 180, "Coolutin", 5),
        (57, 121, 91, "Dark Mammoth", 5),
        (57, 207, 30, "Iron Knight", 5),
        (57, 220, 89, "Iron Knight", 8),
        (57, 109, 220, "Iron Knight", 5),
        (57, 37, 87, "Dark Giant", 8),
        (57, 69, 138, "Dark Giant", 8),
        (57, 41, 227, "Dark Giant", 12),
        (57, 99, 31, "Dark Iron Knight", 12),
        (56, 234, 202, "Sapi-Unus", 12),
        (56, 176, 220, "Thunder Napin", 5),
        (56, 234, 13, "Shadow Pawn", 8),
        (56, 55, 20, "Sapi-Tres", 5),
        (56, 9, 53, "Sapi-Tres", 5),
        (56, 42, 226, "Sapi-Tres", 8),
        (56, 234, 82, "Ghost Napin", 12),
        (56, 153, 15, "Sapi Queen", 8),
        (56, 217, 144, "Sapi Queen", 12),
        (56, 39, 118, "Ice Napin", 5),
        (56, 108, 226, "Ice Napin", 8),
        (56, 132, 168, "Shadow Master", 5),
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalZones;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 15, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var number = FirstSpawnNumber;
        foreach (var zone in Zones)
        {
            var map = gameConfiguration.Maps.First(m => m.Number == zone.Map && m.Discriminator == 0);
            var spawn = context.CreateNew<MonsterSpawnArea>();
            spawn.SetGuid(zone.Map, number++);
            spawn.GameMap = map;
            spawn.MonsterDefinition = gameConfiguration.Monsters.First(m => m.Designation == zone.Monster);
            spawn.Quantity = zone.Quantity;
            spawn.Direction = Direction.Undefined;
            spawn.SpawnTrigger = SpawnTrigger.Automatic;
            spawn.X1 = (byte)(zone.X - ZoneRadius);
            spawn.X2 = (byte)(zone.X + ZoneRadius);
            spawn.Y1 = (byte)(zone.Y - ZoneRadius);
            spawn.Y2 = (byte)(zone.Y + ZoneRadius);
            map.MonsterSpawns.Add(spawn);
        }

        DoubleThirdDungeonFloor(gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void DoubleThirdDungeonFloor(GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.First(m => m.Number == DungeonNumber && m.Discriminator == 0);

        // The third floor is the western part of the map.
        var spawns = map.MonsterSpawns.Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.X1 <= 45 && s.Y1 is >= 50 and <= 130);
        foreach (var spawn in spawns.Where(s => s.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster))
        {
            spawn.Quantity *= 2;
        }
    }
}
