// <copyright file="MuNormalJournal.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

/// <summary>
/// The local record of the "MU normal" game, for the review with real players:
/// one file per day with one JSON object per line.
/// </summary>
public static class MuNormalJournal
{
    private static readonly object Lock = new();

    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    /// <summary>
    /// Writes an entry, if the "MU normal" rules are active and the record is switched on.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="kind">The kind of the entry.</param>
    /// <param name="data">The data of the entry.</param>
    public static void Write(IGameContext gameContext, string kind, object data)
    {
        if (gameContext.GetMuNormalRules() is not { } rules || string.IsNullOrWhiteSpace(rules.JournalDirectory))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var line = JsonSerializer.Serialize(new { time = now, kind, data }, Options);
        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(rules.JournalDirectory);
                File.AppendAllText(Path.Combine(rules.JournalDirectory, $"{now:yyyy-MM-dd}.jsonl"), line + Environment.NewLine);
            }
        }
        catch (IOException)
        {
            // The record must never disturb the game.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }
}
