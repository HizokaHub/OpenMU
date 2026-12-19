// <copyright file="MuNormalHuntTracker.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

/// <summary>
/// Counts the hunting time of a day in blocks of 5 minutes. A block counts, when at least one monster was killed in it.
/// The accounts of the same IP address add their blocks together, so two of them hunting at once spend twice as fast.
/// </summary>
public sealed class MuNormalHuntTracker
{
    /// <summary>
    /// The length of a block in minutes.
    /// </summary>
    public const int BlockMinutes = 5;

    private readonly object _lock = new();

    private HashSet<HuntBlock> _blocks = new();

    private DateOnly _day;

    /// <summary>
    /// Records a kill.
    /// </summary>
    /// <param name="account">The account of the killer.</param>
    /// <param name="ipAddress">The IP address of the killer, if it's known.</param>
    /// <param name="localNow">The local time of the server region.</param>
    /// <returns>The used minutes before and after the kill.</returns>
    public (int Before, int After) Record(string account, string ipAddress, DateTime localNow)
    {
        lock (this._lock)
        {
            this.StartDay(localNow);
            var before = this.GetUsedMinutesUnlocked(account, ipAddress);
            this._blocks.Add(new HuntBlock(account, ipAddress, (int)localNow.TimeOfDay.TotalMinutes / BlockMinutes));
            return (before, this.GetUsedMinutesUnlocked(account, ipAddress));
        }
    }

    /// <summary>
    /// Gets the used minutes of today: the higher of the own ones and the ones of all accounts of the IP address.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="ipAddress">The IP address, if it's known.</param>
    /// <param name="localNow">The local time of the server region.</param>
    /// <returns>The used minutes.</returns>
    public int GetUsedMinutes(string account, string ipAddress, DateTime localNow)
    {
        lock (this._lock)
        {
            this.StartDay(localNow);
            return this.GetUsedMinutesUnlocked(account, ipAddress);
        }
    }

    /// <summary>
    /// Gets the blocks of today, to keep them over a restart of the server.
    /// </summary>
    /// <returns>The day and its blocks.</returns>
    public (DateOnly Day, IReadOnlyList<HuntBlock> Blocks) GetSnapshot()
    {
        lock (this._lock)
        {
            return (this._day, this._blocks.ToList());
        }
    }

    /// <summary>
    /// Restores the blocks of a day.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <param name="blocks">The blocks.</param>
    public void Restore(DateOnly day, IEnumerable<HuntBlock> blocks)
    {
        lock (this._lock)
        {
            this._day = day;
            this._blocks = blocks.ToHashSet();
        }
    }

    private void StartDay(DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        if (today != this._day)
        {
            this._day = today;
            this._blocks.Clear();
        }
    }

    private int GetUsedMinutesUnlocked(string account, string ipAddress)
    {
        // A block of an account counts once, even if the IP address changed within it.
        var own = this._blocks.Where(b => b.Account == account).Select(b => b.Block).Distinct().Count();
        var shared = string.IsNullOrEmpty(ipAddress)
            ? 0
            : this._blocks.Where(b => b.IpAddress == ipAddress).Select(b => (b.Account, b.Block)).Distinct().Count();
        return Math.Max(own, shared) * BlockMinutes;
    }

    /// <summary>
    /// A block of 5 minutes, in which an account hunted.
    /// </summary>
    /// <param name="Account">The account.</param>
    /// <param name="IpAddress">The IP address.</param>
    /// <param name="Block">The number of the block of the day.</param>
    public sealed record HuntBlock(string Account, string IpAddress, int Block);
}
