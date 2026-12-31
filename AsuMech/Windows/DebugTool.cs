using System;
using System.Collections.Generic;
using System.Linq;

namespace AsuMech.Windows;

// One entry of the Debug tab. Keywords are what its fields and buttons are called, for the search.
internal sealed record DebugTool(string Group, string Name, string Keywords, Action Draw)
{
    // Every word of the query has to be somewhere in the tool; groups keep the order they first appear in.
    public static IReadOnlyList<(string Group, IReadOnlyList<DebugTool> Tools)> Find(IEnumerable<DebugTool> tools, string query)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tools.Where(t => words.All(t.Mentions))
            .GroupBy(t => t.Group)
            .Select(g => (g.Key, (IReadOnlyList<DebugTool>)g.ToList()))
            .ToList();
    }

    private bool Mentions(string word)
        => $"{Group} {Name} {Keywords}".Contains(word, StringComparison.OrdinalIgnoreCase);
}
