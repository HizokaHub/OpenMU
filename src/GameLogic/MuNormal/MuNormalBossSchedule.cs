// <copyright file="MuNormalBossSchedule.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// The fixed rules of the boss rooms: which boss comes at which hour, the rank of a player,
/// the jewels of a room and the raffle of the prizes.
/// </summary>
public static class MuNormalBossSchedule
{
    /// <summary>
    /// The highest room rank: the eight ranks of the events and two veteran ranks.
    /// </summary>
    public const int HighestRank = 10;

    /// <summary>
    /// The names of the ten bosses, in the order in which they take turns.
    /// </summary>
    public static readonly IReadOnlyList<string> Names = new[]
    {
        "Reina de Hielo", "Balrog", "Hydra", "Zaikan", "Hell Maine",
        "F\u00e9nix Oscuro", "Selupan", "Drag\u00f3n Rojo", "Erohim", "Kundun",
    };

    private static readonly string[] Titles =
    {
        "La Reina de Hielo", "Balrog", "La Hydra", "Zaikan", "Hell Maine",
        "El F\u00e9nix Oscuro", "Selupan", "El Drag\u00f3n Rojo", "Erohim", "Kundun",
    };

    /// <summary>
    /// Gets the name of a boss with its article, as it starts a sentence.
    /// </summary>
    /// <param name="boss">The number of the boss, from 1 to 10.</param>
    /// <returns>The name.</returns>
    public static string GetTitle(int boss) => Titles[Math.Clamp(boss, 1, Titles.Length) - 1];

    /// <summary>
    /// Determines whether the room of a boss is programmed already.
    /// </summary>
    /// <param name="boss">The number of the boss, from 1 to 10.</param>
    /// <returns><c>true</c>, if so.</returns>
    public static bool IsProgrammed(int boss) => boss is MuNormalIceQueenRoom.Order or MuNormalBalrogRoom.Order or MuNormalHydraRoom.Order or MuNormalZaikanRoom.Order or MuNormalHellMaineRoom.Order or MuNormalDarkPhoenixRoom.Order or MuNormalSelupanRoom.Order or MuNormalRedDragonRoom.Order or MuNormalErohimRoom.Order or MuNormalKundunRoom.Order;

    /// <summary>
    /// Gets the boss of an hour. One boss comes per hour, so each one returns every ten hours.
    /// </summary>
    /// <param name="utcHour">A moment of the hour.</param>
    /// <returns>The number of the boss, from 1 to 10.</returns>
    public static int GetBoss(DateTime utcHour) => (int)((utcHour.Ticks / TimeSpan.TicksPerHour) % Names.Count) + 1;

    /// <summary>
    /// Gets the room rank of a character.
    /// </summary>
    /// <param name="resets">The resets.</param>
    /// <param name="level">The level.</param>
    /// <returns>The rank from 1 to 10, or 0 if the character is too weak for any room.</returns>
    public static int GetRank(int resets, int level)
    {
        if (resets >= 600)
        {
            return 10;
        }

        if (resets >= 300)
        {
            return 9;
        }

        return resets <= 0 && level < 30 ? 0 : RoomRanks.GetRank(resets, level);
    }

    /// <summary>
    /// Gets how many jewels the room of a rank shares out.
    /// </summary>
    /// <param name="rank">The rank.</param>
    /// <returns>The number of jewels.</returns>
    public static int GetJewelPot(int rank) => rank switch
    {
        <= 2 => 1,
        <= 4 => 2,
        <= 8 => 3,
        _ => 4,
    };

    /// <summary>
    /// Raffles a prize among the fighters: the more damage, the higher the chance.
    /// </summary>
    /// <typeparam name="T">The type of the fighter.</typeparam>
    /// <param name="damage">The fighters and their damage.</param>
    /// <param name="roll">A random number from 0 to 1.</param>
    /// <returns>The winner.</returns>
    public static T Raffle<T>(IReadOnlyList<(T Fighter, double Damage)> damage, double roll)
    {
        var target = roll * damage.Sum(d => d.Damage);
        foreach (var (fighter, amount) in damage)
        {
            target -= amount;
            if (target < 0)
            {
                return fighter;
            }
        }

        return damage[^1].Fighter;
    }
}
