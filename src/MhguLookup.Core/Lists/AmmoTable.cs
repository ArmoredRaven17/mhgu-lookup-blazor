using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

public sealed record AmmoGroup(string Title, IReadOnlyList<AmmoRow> Rows);

/// <param name="Cells">The clip size at Lv1, 2 and 3: "—" where the gun cannot load that level, "" where the ammo has no such level.</param>
public sealed record AmmoRow(string Name, IReadOnlyList<string> Cells);

/// <summary>A bowgun's ammo as the MHFU LookUp lays it out: a row per ammo with its clip size at each level, in groups.</summary>
public static class AmmoTable
{
    // The MHFU LookUp's groups and order. Exhaust is GU's, and the game counts it with the other statuses.
    private static readonly (string Group, string Name, int Levels)[] Layout =
    [
        ("Main Ammo", "Normal S", 3), ("Main Ammo", "Pierce S", 3), ("Main Ammo", "Pellet S", 3), ("Main Ammo", "Crag S", 3),
        ("Main Ammo", "Clust S", 3),
        ("Status", "Poison S", 2), ("Status", "Para S", 2), ("Status", "Sleep S", 2), ("Status", "Exhaust S", 2),
        ("Elemental", "Flaming S", 1), ("Elemental", "Water S", 1), ("Elemental", "Thunder S", 1), ("Elemental", "Freeze S", 1),
        ("Elemental", "Dragon S", 1),
        ("Support", "Recover S", 2),
        ("Misc", "Tranq S", 1), ("Misc", "Paint S", 1),
    ];

    public static IReadOnlyList<AmmoGroup> Groups(IReadOnlyList<Amount> ammo)
    {
        var clips = ammo.ToDictionary(a => a.Name, a => a.Qty);
        return Layout.Select(l => (l.Group, Row: new AmmoRow(l.Name, Enumerable.Range(1, 3).Select(lv => Cell(l.Name, l.Levels, lv)).ToList())))
            .Where(r => r.Row.Cells.Any(c => c is not ("" or "—")))
            .GroupBy(r => r.Group, r => r.Row)
            .Select(g => new AmmoGroup(g.Key, g.ToList()))
            .ToList();

        // An ammo with one level can be named without it ("Paint S").
        string Cell(string name, int levels, int lv) =>
            lv > levels ? ""
            : clips.TryGetValue($"{name} Lv{lv}", out var n) || (levels == 1 && clips.TryGetValue(name, out n)) ? n.ToString()
            : "—";
    }
}
