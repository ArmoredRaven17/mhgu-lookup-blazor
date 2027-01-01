using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

/// <param name="Title">The rank, or for a Deviant the Special Permit levels ("I–IV").</param>
public sealed record DropLevel(string Title, IReadOnlyList<DropSection> Sections);

/// <summary>One kind of drop (Carve, Capture, Break, …) with its parts.</summary>
public sealed record DropSection(string Title, IReadOnlyList<DropPart> Parts);

/// <param name="Name">The part a break is of; null for the other kinds.</param>
public sealed record DropPart(string? Name, IReadOnlyList<RewardRow> Rows);

/// <summary>
/// A monster's carves and drops, a level at a time. A level is a rank, except for a Deviant: its quests are Special
/// Permits, and its drops change with their levels.
/// </summary>
public static class MonsterDrops
{
    private static readonly string[] Ranks = ["Low Rank", "High Rank", "G Rank"];

    /// <summary>The Special Permit levels in order. Deviants met from Low Rank split them differently from the others.</summary>
    private static readonly string[] PermitLevels =
        ["I–III", "I–IV", "IV–V", "V–VIII", "VI–VIII", "IX–X", "G1–G2", "G3–G5", "EX"];

    private static readonly (string Title, Func<MonsterRewards, IReadOnlyList<RewardList>?> Lists)[] Kinds =
    [
        ("Carve", r => r.Carve), ("Tail Carve", r => r.Tail), ("Mine", r => r.Mine), ("Gather", r => r.Gather),
        ("Shiny Drop", r => r.Shiny), ("Capture", r => r.Capture),
    ];

    /// <summary>True when the monster's levels are Special Permit ones.</summary>
    public static bool ByPermit(IReadOnlyDictionary<string, MonsterRewards>? rewards) =>
        rewards is not null && rewards.Values.Any(r => PermitsOf(r).Any());

    /// <summary>
    /// The levels the monster has something to show at, in order. A Deviant's lists at a rank none of its quests are in
    /// have no permit levels and are left out.
    /// </summary>
    public static IReadOnlyList<DropLevel> Levels(IReadOnlyDictionary<string, MonsterRewards>? rewards)
    {
        if (rewards is null) return [];
        var byPermit = ByPermit(rewards);
        return Ranks.Where(rewards.ContainsKey)
            .SelectMany(rank => byPermit
                ? PermitsOf(rewards[rank]).Distinct().OrderBy(p => Array.IndexOf(PermitLevels, p))
                    .Select(p => new DropLevel(p, Sections(rewards[rank], p)))
                : [new DropLevel(rank, Sections(rewards[rank], null))])
            .Where(l => l.Sections.Count > 0)
            .ToList();
    }

    /// <summary>The wanted level, or for a monster without it, its closest lower one, else its first.</summary>
    public static DropLevel Closest(IReadOnlyList<DropLevel> levels, string? wanted)
    {
        var at = Place(wanted);
        return levels.LastOrDefault(l => Place(l.Title) <= at) ?? levels[0];

        static int Place(string? title) => Math.Max(Array.IndexOf(Ranks, title), Array.IndexOf(PermitLevels, title));
    }

    private static IEnumerable<string> PermitsOf(MonsterRewards r) =>
        Kinds.SelectMany(k => k.Lists(r) ?? []).Select(l => l.Levels)
            .Concat((r.Break ?? []).Select(b => b.Levels)).OfType<string>();

    /// <summary>
    /// A kind with one unnamed list has it at every level. Several lists show only when each is named by its permit levels;
    /// others (some extra shiny drops) are left out until they can be labelled, as are breaks with no part name.
    /// </summary>
    private static List<DropSection> Sections(MonsterRewards rewards, string? permit)
    {
        var sections = new List<DropSection>();
        foreach (var (title, of) in Kinds)
        {
            var lists = of(rewards) ?? [];
            if (lists.Count > 1 && lists.Any(l => l.Levels is null)) continue;
            if (lists.FirstOrDefault(l => l.Levels is null || l.Levels == permit) is { } list)
                sections.Add(new(title, [new(null, list.Rows)]));
        }

        var breaks = rewards.Break ?? [];
        if (breaks.All(b => b.Name is not null) && (permit is not null || breaks.Select(b => b.Band).Distinct().Count() == 1))
        {
            var parts = breaks.Where(b => b.Levels is null || b.Levels == permit).Select(b => new DropPart(b.Name, b.Rows)).ToList();
            if (parts.Count > 0) sections.Add(new("Break", parts));
        }
        return sections;
    }
}
