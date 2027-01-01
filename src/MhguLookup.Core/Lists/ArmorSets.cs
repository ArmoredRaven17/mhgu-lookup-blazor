using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

/// <summary>What the Armor Sets tab works out from the sets: skill totals, the skills they activate, and a set's other versions.</summary>
public static class ArmorSets
{
    public static IReadOnlyList<string> Slots { get; } = ["Head", "Chest", "Arms", "Waist", "Legs"];

    private const string TorsoUp = "Torso Up";

    /// <param name="Points">Per slot, in <see cref="Slots"/>' order; null where the piece does not have the skill.</param>
    public sealed record SkillRow(string Name, IReadOnlyList<int?> Points, int Total);

    /// <param name="Bad">It comes from negative points.</param>
    public sealed record ActiveSkill(string Name, bool Bad);

    /// <summary>
    /// A set's skill points, slot by slot, highest total first. As the game adds them up (0xdf964), the chest's points
    /// count once more for each piece with Torso Up, which has no points or skill of its own.
    /// </summary>
    public static IReadOnlyList<SkillRow> SkillRows(ArmorSet set)
    {
        var chest = 1 + set.Pieces.Count(p => p.Skills.Any(k => k.Name == TorsoUp));
        return set.Pieces.SelectMany(p => p.Skills).Select(k => k.Name).Distinct()
            .Select(name =>
            {
                var points = Slots.Select(slot => set.Pieces.Where(p => p.Slot == slot).SelectMany(p => p.Skills)
                    .Where(k => k.Name == name).Select(k => (int?)(k.Qty * (slot == "Chest" ? chest : 1))).FirstOrDefault()).ToList();
                return new SkillRow(name, points, points.Sum() ?? 0);
            })
            .OrderByDescending(r => r.Total).ThenBy(r => r.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The skills the whole set activates: for each tree, the furthest step its total reaches.</summary>
    public static IReadOnlyList<ActiveSkill> Activated(ArmorSet set, IReadOnlyDictionary<string, SkillTree> trees, IReadOnlyDictionary<int, Skill> skills)
    {
        var active = new List<ActiveSkill>();
        foreach (var row in SkillRows(set))
        {
            if (!trees.TryGetValue(row.Name, out var tree)) continue;
            var step = tree.Ladder.Where(s => s.Points > 0 ? row.Total >= s.Points : row.Total <= s.Points).MaxBy(s => Math.Abs(s.Points));
            if (step is not null) active.Add(new ActiveSkill(skills[step.Skill].Name, step.Points < 0));
        }
        return active;
    }

    public static bool Fits(ArmorSet set, string cls, string gender) =>
        (set.Class == "Both" || set.Class == cls) && (set.Gender == "Both" || set.Gender == gender);

    /// <summary>
    /// The version of a set for the other class or gender, itself when it fits already, or null when there is none.
    /// The game lists a set's Gunner version after its Blademaster one (see <see cref="Grouping.ArmorRows"/>). The
    /// versions for men and women have the same name, or are forged from exactly the same materials (Arc and Storge).
    /// </summary>
    public static ArmorSet? Version(IReadOnlyList<ArmorSet> sets, ArmorSet set, string cls, string gender)
    {
        ArmorSet? found = set;
        if (found.Class != "Both" && found.Class != cls) found = OtherClass(sets, found);
        if (found is not null && found.Gender != "Both" && found.Gender != gender) found = OtherGender(sets, found);
        return found;
    }

    private static ArmorSet? OtherClass(IReadOnlyList<ArmorSet> sets, ArmorSet set)
    {
        // The nth of a rarity and gender goes with the nth of the other class.
        var alike = sets.Where(s => s.Rarity == set.Rarity && s.Gender == set.Gender && s.Event == set.Event && s.Class != "Both").ToList();
        var n = alike.Where(s => s.Class == set.Class).ToList().IndexOf(set);
        return alike.Where(s => s.Class != set.Class).ElementAtOrDefault(n);
    }

    private static ArmorSet? OtherGender(IReadOnlyList<ArmorSet> sets, ArmorSet set)
    {
        var others = sets.Where(s => s.Class == set.Class && s.Rarity == set.Rarity && s.Event == set.Event
                                     && s.Gender != "Both" && s.Gender != set.Gender).ToList();
        var materials = Materials(set);
        return others.FirstOrDefault(s => s.Name == set.Name)
            ?? (materials.Count == 0 ? null : others.FirstOrDefault(s => materials.SetEquals(Materials(s))));
    }

    private static HashSet<string> Materials(ArmorSet set) => set.Pieces.SelectMany(p => p.Create ?? []).Select(m => m.Name).ToHashSet();
}
