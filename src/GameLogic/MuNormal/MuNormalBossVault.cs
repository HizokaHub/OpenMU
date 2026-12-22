// <copyright file="MuNormalBossVault.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;

/// <summary>
/// The vault of the boss prizes: items which wait to be claimed (per account) and the remaining time of the buffs
/// (per character). It is kept in a file, so that it survives a restart of the server.
/// </summary>
public sealed class MuNormalBossVault
{
    private const string FileName = "boss-vault.json";

    private static readonly ConditionalWeakTable<IGameContext, MuNormalBossVault> Vaults = new();

    private static readonly ConcurrentDictionary<string, Lazy<MuNormalBossVault>> SharedVaults = new(StringComparer.OrdinalIgnoreCase);

    private readonly object _lock = new();

    // Only in memory: on which game server an account fought in the current round.
    private readonly Dictionary<string, (DateTime Round, object Server)> _bossRounds = new();

    private readonly string? _path;

    private Data _data = new(new(), new(), new(), new(), new(), new(), new(), new());

    /// <summary>
    /// Initializes a new instance of the <see cref="MuNormalBossVault"/> class.
    /// </summary>
    /// <param name="directory">The folder of the file; empty to keep it in memory only.</param>
    public MuNormalBossVault(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        this._path = Path.Combine(directory, FileName);
        try
        {
            if (File.Exists(this._path) && JsonSerializer.Deserialize<Data>(File.ReadAllText(this._path)) is { } data)
            {
                // Older files don't have all of these.
                this._data = data with { PkKills = data.PkKills ?? new(), GuildBlessings = data.GuildBlessings ?? new(), DamageBuffs = data.DamageBuffs ?? new(), DefenseBuffs = data.DefenseBuffs ?? new(), BossFruitPoints = data.BossFruitPoints ?? new(), DragonSlayers = data.DragonSlayers ?? new() };
            }
        }
        catch (JsonException)
        {
            // It starts empty then, but the damaged file is kept: the next save would overwrite it.
            KeepDamaged(this._path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // It starts empty then.
        }
    }

    /// <summary>
    /// Gets the vault of a game.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <returns>The vault.</returns>
    /// <remarks>
    /// All game servers of this process which keep it in the same folder share one vault. With one vault each, every
    /// save would overwrite the prizes of the others.
    /// </remarks>
    public static MuNormalBossVault Of(IGameContext gameContext)
        => Vaults.GetValue(gameContext, context =>
        {
            var directory = context.GetMuNormalRules()?.JournalDirectory;
            return string.IsNullOrWhiteSpace(directory)
                ? new(directory)
                : SharedVaults.GetOrAdd(Path.GetFullPath(directory), path => new(() => new MuNormalBossVault(path))).Value;
        });

    /// <summary>
    /// Notes that an account fights the boss of a round on a game server. Changing the server doesn't give a second prize.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="round">The moment at which the boss appears.</param>
    /// <param name="server">The game server.</param>
    /// <returns><c>false</c>, if the account already fought it on another game server.</returns>
    public bool TryClaimBossRound(string account, DateTime round, object server)
    {
        lock (this._lock)
        {
            if (this._bossRounds.TryGetValue(account, out var claim) && claim.Round == round)
            {
                return ReferenceEquals(claim.Server, server);
            }

            this._bossRounds[account] = (round, server);
            return true;
        }
    }

    /// <summary>
    /// Puts a prize into the vault of an account.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="prize">The prize.</param>
    public void Add(string account, Prize prize)
    {
        lock (this._lock)
        {
            if (!this._data.Prizes.TryGetValue(account, out var list))
            {
                this._data.Prizes[account] = list = new();
            }

            list.Add(prize);
            this.Save();
        }
    }

    /// <summary>
    /// Gets the prizes which wait for an account.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <returns>The prizes.</returns>
    public IReadOnlyList<Prize> GetPrizes(string account)
    {
        lock (this._lock)
        {
            return this._data.Prizes.TryGetValue(account, out var list) ? list.ToList() : new List<Prize>();
        }
    }

    /// <summary>
    /// Takes a prize out of the vault.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="prize">The prize.</param>
    public void Remove(string account, Prize prize)
    {
        lock (this._lock)
        {
            if (this._data.Prizes.TryGetValue(account, out var list) && list.Remove(prize))
            {
                this.Save();
            }
        }
    }

    /// <summary>
    /// Gets the points which a character got from the fruits of the boss.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The points.</returns>
    public int GetBossFruitPoints(string character)
    {
        lock (this._lock)
        {
            return this._data.BossFruitPoints!.GetValueOrDefault(character);
        }
    }

    /// <summary>
    /// Counts points which a character got from a fruit of the boss.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="points">The points.</param>
    public void AddBossFruitPoints(string character, int points)
    {
        lock (this._lock)
        {
            this._data.BossFruitPoints![character] = this._data.BossFruitPoints.GetValueOrDefault(character) + points;
            this.Save();
        }
    }

    /// <summary>
    /// Sets the experience buff of a character; a new one renews the time, it doesn't add up.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The seconds.</param>
    public void SetExperienceBuff(string character, int seconds)
    {
        lock (this._lock)
        {
            this._data.ExperienceBuffs[character] = Math.Max(seconds, this.GetExperienceBuffUnlocked(character));
            this.Save();
        }
    }

    /// <summary>
    /// Gets the remaining seconds of the experience buff.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The seconds.</returns>
    public int GetExperienceBuffSeconds(string character)
    {
        lock (this._lock)
        {
            return this.GetExperienceBuffUnlocked(character);
        }
    }

    /// <summary>
    /// Sets the damage buff of a character; a new one renews the time, it doesn't add up.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The seconds.</param>
    public void SetDamageBuff(string character, int seconds)
    {
        lock (this._lock)
        {
            this._data.DamageBuffs![character] = Math.Max(seconds, this._data.DamageBuffs.GetValueOrDefault(character));
            this.Save();
        }
    }

    /// <summary>
    /// Gets the remaining seconds of the damage buff.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The seconds.</returns>
    public int GetDamageBuffSeconds(string character)
    {
        lock (this._lock)
        {
            return this._data.DamageBuffs!.GetValueOrDefault(character);
        }
    }

    /// <summary>
    /// Sets the defense buff of a character; a new one renews the time, it doesn't add up.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The seconds.</param>
    public void SetDefenseBuff(string character, int seconds)
    {
        lock (this._lock)
        {
            this._data.DefenseBuffs![character] = Math.Max(seconds, this._data.DefenseBuffs.GetValueOrDefault(character));
            this.Save();
        }
    }

    /// <summary>
    /// Gets the remaining seconds of the defense buff.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The seconds.</returns>
    public int GetDefenseBuffSeconds(string character)
    {
        lock (this._lock)
        {
            return this._data.DefenseBuffs!.GetValueOrDefault(character);
        }
    }

    /// <summary>
    /// Gets the factor on the damage which a character takes.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>0.9 with the defense buff, otherwise 1.</returns>
    public double GetDamageTakenFactor(string character) => this.GetDefenseBuffSeconds(character) > 0 ? 0.9 : 1;

    /// <summary>
    /// Sets the title of the dragon slayer of a character (red aura and more zen); a new one renews the time.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The duration.</param>
    public void SetDragonSlayer(string character, int seconds)
    {
        lock (this._lock)
        {
            this._data.DragonSlayers![character] = Math.Max(seconds, this._data.DragonSlayers.GetValueOrDefault(character));
            this.Save();
        }
    }

    /// <summary>
    /// Sets the guild blessing of Erohim of a character; a new one renews the time, it doesn't add up.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The seconds.</param>
    public void SetGuildBlessing(string character, int seconds)
    {
        lock (this._lock)
        {
            this._data.GuildBlessings![character] = Math.Max(seconds, this._data.GuildBlessings.GetValueOrDefault(character));
            this.Save();
        }
    }

    /// <summary>
    /// Gets the remaining seconds of the guild blessing.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The seconds.</returns>
    public int GetGuildBlessingSeconds(string character)
    {
        lock (this._lock)
        {
            return this._data.GuildBlessings!.GetValueOrDefault(character);
        }
    }

    /// <summary>
    /// Gives the whole server the blessing of Kundun. The first kill gives one hour; each further kill while it
    /// lasts adds ten minutes, up to two hours from the first one.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The remaining time of the blessing.</returns>
    public TimeSpan AddServerBlessing(DateTime utcNow)
    {
        lock (this._lock)
        {
            if (this._data.ServerBlessingStart is { } start && this._data.ServerBlessingEnd is { } end && end > utcNow)
            {
                var longer = end + TimeSpan.FromMinutes(10);
                var latest = start + TimeSpan.FromHours(2);
                this._data = this._data with { ServerBlessingEnd = longer < latest ? longer : latest };
            }
            else
            {
                this._data = this._data with { ServerBlessingStart = utcNow, ServerBlessingEnd = utcNow + TimeSpan.FromHours(1) };
            }

            this.Save();
            return this._data.ServerBlessingEnd!.Value - utcNow;
        }
    }

    /// <summary>
    /// Gets the remaining time of the blessing of Kundun.
    /// </summary>
    /// <param name="utcNow">The current time.</param>
    /// <returns>The remaining time; zero without a blessing.</returns>
    public TimeSpan GetServerBlessing(DateTime utcNow)
    {
        lock (this._lock)
        {
            return this._data.ServerBlessingEnd is { } end && end > utcNow ? end - utcNow : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Gets the factor on experience and on the chance of drops of a character from the blessings.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The factor; 1 without a blessing.</returns>
    public double GetBlessingFactor(string character)
        => (this.GetGuildBlessingSeconds(character) > 0 ? MuNormalGuildBlessing.Factor : 1.0)
            * (this.GetServerBlessing(DateTime.UtcNow) > TimeSpan.Zero ? MuNormalKundunRoom.BlessingFactor : 1.0);

    /// <summary>
    /// Counts a kill of a player by another one in the room of a boss, for the PK ranking of that boss.
    /// </summary>
    /// <param name="boss">The order number of the boss.</param>
    /// <param name="killer">The name of the killer.</param>
    public void AddPkKill(int boss, string killer)
    {
        lock (this._lock)
        {
            var key = GetPkKey(boss, killer);
            this._data.PkKills![key] = this._data.PkKills.GetValueOrDefault(key) + 1;
            this.Save();
        }
    }

    /// <summary>
    /// Gets the best killers of the room of a boss.
    /// </summary>
    /// <param name="boss">The order number of the boss.</param>
    /// <param name="count">How many to return.</param>
    /// <returns>The names and kills, the one with most kills first.</returns>
    public IReadOnlyList<(string Character, int Kills)> GetPkRanking(int boss, int count)
    {
        var prefix = GetPkKey(boss, string.Empty);
        lock (this._lock)
        {
            return this._data.PkKills!
                .Where(e => e.Key.StartsWith(prefix, StringComparison.Ordinal))
                .Select(e => (Character: e.Key[prefix.Length..], Kills: e.Value))
                .OrderByDescending(e => e.Kills)
                .ThenBy(e => e.Character, StringComparer.Ordinal)
                .Take(count)
                .ToList();
        }
    }

    /// <summary>
    /// Gets the remaining seconds of the title of the dragon slayer.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The seconds; 0 if the character doesn't have the title.</returns>
    public int GetDragonSlayerSeconds(string character)
    {
        lock (this._lock)
        {
            return this._data.DragonSlayers!.GetValueOrDefault(character);
        }
    }

    /// <summary>
    /// Lets the time of the buffs of an online character pass.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The passed seconds.</param>
    public void Tick(string character, int seconds)
    {
        if (seconds <= 0)
        {
            return;
        }

        lock (this._lock)
        {
            var experienceChanged = Pass(this._data.ExperienceBuffs, character, seconds);
            var damageChanged = Pass(this._data.DamageBuffs!, character, seconds);
            var defenseChanged = Pass(this._data.DefenseBuffs!, character, seconds);
            var slayerChanged = Pass(this._data.DragonSlayers!, character, seconds);
            var blessingChanged = Pass(this._data.GuildBlessings!, character, seconds);
            if (experienceChanged || damageChanged || defenseChanged || slayerChanged || blessingChanged)
            {
                this.Save();
            }
        }
    }

    /// <summary>
    /// Lets the time of one buff pass.
    /// </summary>
    /// <returns><c>true</c>, if it's worth saving: the buff ended or another minute passed.</returns>
    private static bool Pass(Dictionary<string, int> buffs, string character, int seconds)
    {
        if (!buffs.TryGetValue(character, out var left))
        {
            return false;
        }

        left -= seconds;
        if (left <= 0)
        {
            buffs.Remove(character);
            return true;
        }

        buffs[character] = left;
        return left % 60 < seconds;
    }

    private int GetExperienceBuffUnlocked(string character)
        => this._data.ExperienceBuffs.TryGetValue(character, out var seconds) ? seconds : 0;

    private static string GetPkKey(int boss, string character) => $"{boss}:{character}";

    private static void KeepDamaged(string path)
    {
        try
        {
            File.Copy(path, $"{path}.{DateTime.UtcNow:yyyyMMdd-HHmmss}.bad", true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nothing else to do.
        }
    }

    private void Save()
    {
        if (this._path is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(this._path)!);
            // Written aside and then moved over: a cut in the middle of writing must not lose the prizes.
            var temporary = this._path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this._data));
            File.Move(temporary, this._path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The vault must never disturb the game.
        }
    }

    /// <summary>
    /// A prize which waits to be claimed.
    /// </summary>
    /// <param name="Group">The item group.</param>
    /// <param name="Number">The item number.</param>
    /// <param name="LastsHours">How long it lasts from the claim on; 0 for items which stay.</param>
    /// <param name="Level">The item level.</param>
    public sealed record Prize(byte Group, short Number, int LastsHours, byte Level = 0);

    private sealed record Data(Dictionary<string, List<Prize>> Prizes, Dictionary<string, int> ExperienceBuffs, Dictionary<string, int>? DamageBuffs, Dictionary<string, int>? DefenseBuffs, Dictionary<string, int>? BossFruitPoints, Dictionary<string, int>? DragonSlayers = null, Dictionary<string, int>? PkKills = null, Dictionary<string, int>? GuildBlessings = null, DateTime? ServerBlessingStart = null, DateTime? ServerBlessingEnd = null);
}
