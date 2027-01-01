using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

/// <summary>One kind of drop (Carve, Capture, Break, …) with its parts.</summary>
public sealed record DropSection(string Title, IReadOnlyList<DropPart> Parts);

/// <param name="Name">The part a break is of; null for the other kinds.</param>
public sealed record DropPart(string? Name, IReadOnlyList<DropColumn> Columns);

/// <param name="Title">The rank, with the Special Permit levels when the rank has a list for each band of them.</param>
/// <param name="StartsRow">The first of a rank's several lists: a Deviant's ranks go under one another.</param>
public sealed record DropColumn(string Title, IReadOnlyList<RewardRow> Rows, bool StartsRow);

/// <summary>A monster's carves and drops by kind, each rank's list beside the others.</summary>
public static class MonsterDrops
{
    private static readonly string[] Ranks = ["Low Rank", "High Rank", "G Rank"];

    private static readonly (string Title, Func<MonsterRewards, IReadOnlyList<RewardList>?> Lists)[] Kinds =
    [
        ("Carve", r => r.Carve), ("Tail Carve", r => r.Tail), ("Mine", r => r.Mine), ("Gather", r => r.Gather),
        ("Shiny Drop", r => r.Shiny), ("Capture", r => r.Capture),
    ];

    /// <summary>
    /// The kinds the monster has. A rank's list shows when it is the only one of its kind there, or when every one is
    /// named by its Special Permit levels; other multiple lists (some extra shiny drops) are left out until they can be
    /// labelled, as are breaks with no part name.
    /// </summary>
    public static IReadOnlyList<DropSection> Sections(IReadOnlyDictionary<string, MonsterRewards>? rewards)
    {
        if (rewards is null) return [];
        var ranks = Ranks.Where(rewards.ContainsKey).Select(r => (Name: r, Rewards: rewards[r])).ToList();
        var sections = Kinds.Select(k => new DropSection(k.Title,
        [
            new DropPart(null, ranks
                .Select(r => (r.Name, Lists: k.Lists(r.Rewards) ?? []))
                .Where(r => r.Lists.Count == 1 || r.Lists.All(l => l.Levels is not null))
                .SelectMany(r => r.Lists.Select((l, i) => new DropColumn(Title(r.Name, l.Levels), l.Rows, r.Lists.Count > 1 && i == 0)))
                .ToList()),
        ]));
        return [.. sections.Where(s => s.Parts[0].Columns.Count > 0), .. Breaks(ranks)];
    }

    private static IEnumerable<DropSection> Breaks(IReadOnlyList<(string Name, MonsterRewards Rewards)> ranks)
    {
        // A part that breaks twice has two lists in a rank: the first ones go together, and the second ones.
        var parts = new List<(string Name, int Nth, List<DropColumn> Columns)>();
        foreach (var (rank, rewards) in ranks)
        {
            var breaks = rewards.Break ?? [];
            var bands = breaks.Select(b => b.Band).Distinct().Count();
            if (breaks.Any(b => b.Name is null) || (bands > 1 && breaks.Any(b => b.Levels is null))) continue;
            var first = breaks.Count > 0 ? breaks[0].Band : 0;
            foreach (var same in breaks.GroupBy(b => (b.Band, b.Name)))
            {
                foreach (var (b, nth) in same.Select((b, i) => (b, i)))
                {
                    var at = parts.FindIndex(p => p.Name == b.Name && p.Nth == nth);
                    if (at < 0)
                    {
                        at = parts.Count;
                        parts.Add((b.Name!, nth, []));
                    }
                    parts[at].Columns.Add(new DropColumn(Title(rank, bands > 1 ? b.Levels : null), b.Rows, bands > 1 && b.Band == first));
                }
            }
        }
        if (parts.Count > 0) yield return new DropSection("Break", parts.Select(p => new DropPart(p.Name, p.Columns)).ToList());
    }

    private static string Title(string rank, string? levels) => levels is null ? rank : $"{rank} {levels}";
}
