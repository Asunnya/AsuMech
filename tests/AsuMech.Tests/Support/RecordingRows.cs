using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using AsuMech.Core.Game.Trace;

namespace AsuMech.Tests;

// A recording's rows of the given kinds only. Parsing a whole lockout first takes gigabytes, so the
// other kinds are dropped as text.
internal static class RecordingRows
{
    public static StreamReader Open(string file)
    {
        Stream stream = File.OpenRead(file);
        if (file.EndsWith(".gz", System.StringComparison.OrdinalIgnoreCase)) stream = new GZipStream(stream, CompressionMode.Decompress);
        return new StreamReader(stream, Encoding.UTF8);
    }

    public static List<Dictionary<string, string>> Load(string file, IReadOnlySet<string> kinds)
    {
        using var reader = Open(file);
        var kept = new StringBuilder();
        var keep = true;
        var inQuote = false;
        while (reader.ReadLine() is { } line)
        {
            if (!inQuote)
            {
                var kindStart = line.IndexOf(',') + 1;
                var kindEnd = kindStart > 0 ? line.IndexOf(',', kindStart) : -1;
                keep = kept.Length == 0 || kindEnd > kindStart && kinds.Contains(line[kindStart..kindEnd]);
            }
            if (keep) kept.Append(line).Append('\n');
            if (line.Count(c => c == '"') % 2 == 1) inQuote = !inQuote;
        }
        return SimTimeline.Read(kept.ToString());
    }
}
