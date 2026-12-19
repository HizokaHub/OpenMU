// <copyright file="MuNormalBossVault.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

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

    private readonly object _lock = new();

    private readonly string? _path;

    private readonly Data _data = new(new(), new());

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
                this._data = data;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // It starts empty then.
        }
    }

    /// <summary>
    /// Gets the vault of a game.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <returns>The vault.</returns>
    public static MuNormalBossVault Of(IGameContext gameContext)
        => Vaults.GetValue(gameContext, context => new(context.GetMuNormalRules()?.JournalDirectory));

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
    /// Lets the time of the buff of an online character pass.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <param name="seconds">The passed seconds.</param>
    public void Tick(string character, int seconds)
    {
        lock (this._lock)
        {
            var left = this.GetExperienceBuffUnlocked(character);
            if (left <= 0 || seconds <= 0)
            {
                return;
            }

            left -= seconds;
            if (left <= 0)
            {
                this._data.ExperienceBuffs.Remove(character);
                this.Save();
                return;
            }

            this._data.ExperienceBuffs[character] = left;
            if (left % 60 < seconds)
            {
                this.Save();
            }
        }
    }

    private int GetExperienceBuffUnlocked(string character)
        => this._data.ExperienceBuffs.TryGetValue(character, out var seconds) ? seconds : 0;

    private void Save()
    {
        if (this._path is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(this._path)!);
            File.WriteAllText(this._path, JsonSerializer.Serialize(this._data));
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
    public sealed record Prize(byte Group, short Number, int LastsHours);

    private sealed record Data(Dictionary<string, List<Prize>> Prizes, Dictionary<string, int> ExperienceBuffs);
}
