using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AsuMech.Windows.Asu;

// The end of the run's log as a report carries it: no player names, session codes, addresses or
// user folders.
internal static class ReportLog
{
    public const int MaxChars = 64 * 1024;

    // These name other players, session codes and servers.
    private static readonly string[] LeftOut = ["[Multiplayer]", "[RelayClient]", "[RelayPings]", "[StudyRelay]"];

    private static readonly Regex UserFolder = new(@"((?:[A-Za-z]:)?[\\/](?:Users|home)[\\/])[^\\/\r\n]+", RegexOptions.IgnoreCase);

    public static string Tail(IReadOnlyList<string> lines, string? playerName)
    {
        var kept = new List<string>();
        var chars = 0;
        foreach (var line in lines.Reverse().Where(l => !LeftOut.Any(l.Contains)))
        {
            var clean = Clean(line, playerName);
            chars += clean.Length + 1;
            if (chars > MaxChars) break;
            kept.Add(clean);
        }
        kept.Reverse();
        return string.Join('\n', kept);
    }

    private static string Clean(string line, string? playerName)
    {
        line = UserFolder.Replace(line, "$1~");
        return string.IsNullOrWhiteSpace(playerName) ? line : line.Replace(playerName, "(player)", StringComparison.OrdinalIgnoreCase);
    }
}
