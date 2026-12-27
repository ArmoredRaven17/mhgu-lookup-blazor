using System.Text.RegularExpressions;
using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

/// <summary>The listing orders and groupings that several tabs share or that need more than a sort.</summary>
public static partial class Grouping
{
    /// <summary>The quest categories, in the Quests tab's order.</summary>
    public static IReadOnlyList<string> QuestCategories { get; } = ["Village", "Hub", "Special Permit", "Arena", "Event", "Training"];

    /// <summary>The ranks, in order, for the categories listed by rank.</summary>
    public static IReadOnlyList<string> QuestRanks { get; } = ["Village Low Rank", "Low Rank", "High Rank", "G Rank"];

    /// <summary>A Special Permit quest's Deviant group: its number is 40XXYY, XX the Deviant and YY the permit level.</summary>
    public static int PermitGroup(Quest q) => q.Id / 100 % 100;

    /// <summary>
    /// Each Special Permit group's Deviant: the monster most of its quests target. The quest board records no group,
    /// and some levels add another monster, so it is decided by vote.
    /// </summary>
    public static IReadOnlyDictionary<int, MonsterRef> PermitMonsters(IEnumerable<Quest> quests)
    {
        var votes = new Dictionary<int, Dictionary<string, int>>();
        var names = new Dictionary<string, string>();
        foreach (var q in quests)
        {
            if (q.Category != "Special Permit" || q.Target?.Monster is not { } m) continue;
            var g = PermitGroup(q);
            var v = votes.TryGetValue(g, out var existing) ? existing : votes[g] = [];
            v[m] = v.GetValueOrDefault(m) + 1;
            if (q.Monsters.FirstOrDefault(x => x.Id == m)?.Name is { } n) names[m] = n;
        }
        return votes.ToDictionary(
            kv => kv.Key,
            kv =>
            {
                // the first monster with the most votes, as a stable sort would give
                var best = kv.Value.Aggregate((a, b) => b.Value > a.Value ? b : a).Key;
                return new MonsterRef(best, names.GetValueOrDefault(best, ""));
            });
    }

    /// <summary>The quests a monster is a boss in, in the Quests tab's order: category, stars, then the board's order.</summary>
    public static IReadOnlyList<Quest> QuestsWith(IEnumerable<Quest> quests, string monsterId) =>
        quests.Where(q => q.Monsters.Any(m => m.Id == monsterId))
            .OrderBy(q => IndexOf(QuestCategories, q.Category)).ThenBy(q => q.Level).ThenBy(q => q.Order)
            .ToList();

    /// <summary>
    /// A monster's armor as rows of [Blademaster, Gunner]. The game lists a set's Gunner version after its Blademaster
    /// one, with the same rarity and gender, though the names can differ (Tempest, Welkin). A piece both can wear has
    /// no other version, so it is alone in its row.
    /// </summary>
    public static IReadOnlyList<(EquipmentArmor? Blademaster, EquipmentArmor? Gunner)> ArmorRows(IReadOnlyList<EquipmentArmor> armor)
    {
        var rows = new List<(EquipmentArmor? Blademaster, EquipmentArmor? Gunner)>();
        foreach (var a in armor)
        {
            var open = a.Class != "Gunner" ? -1
                : rows.FindIndex(r => r.Gunner is null && r.Blademaster is { Class: "Blademaster" } b && b.Rarity == a.Rarity && b.Gender == a.Gender);
            if (open >= 0) rows[open] = (rows[open].Blademaster, a);
            else rows.Add(a.Class == "Gunner" ? (null, a) : (a, null));
        }
        return rows;
    }

    /// <summary>
    /// The columns a monster's weapons are shown in, each the rarities it holds, rising. Rarities are set side by side
    /// only to compare weapons of one type, so a rarity joins the column before it unless a type comes in both.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<int>> RarityColumns(IReadOnlyList<EquipmentWeapon> weapons)
    {
        var columns = new List<List<int>>();
        var types = new HashSet<string>();                                  // the types in the last column
        foreach (var rarity in weapons.GroupBy(w => w.Rarity).OrderBy(g => g.Key))
        {
            if (columns.Count == 0 || rarity.Any(w => types.Contains(w.Cls)))
            {
                columns.Add([]);
                types.Clear();
            }
            columns[^1].Add(rarity.Key);
            types.UnionWith(rarity.Select(w => w.Cls));
        }
        return columns;
    }

    /// <summary>An armor set an item is used to forge, and how many of the item each of those pieces takes.</summary>
    public sealed record ArmorUse(ArmorSet Set, IReadOnlyList<Amount> Pieces);

    /// <summary>
    /// The armor sets with a piece whose forging recipe uses the item, in the order given (the game's own). A
    /// material-point cost names a category, not an item, and upgrade costs are not forging, so neither counts.
    /// </summary>
    public static IReadOnlyList<ArmorUse> ArmorUsing(IEnumerable<ArmorSet> sets, string item) =>
        sets.Select(s => new ArmorUse(s, s.Pieces
                .Select(p => new Amount(p.Name, (p.Create ?? []).Where(m => !m.IsPoints && m.Name == item).Sum(m => m.Qty)))
                .Where(p => p.Qty > 0)
                .ToList()))
            .Where(u => u.Pieces.Count > 0)
            .ToList();

    /// <summary>A weapon an item is used to make: each way to make it that takes the item, and how many it takes.</summary>
    public sealed record WeaponUse(WeaponClass Class, Weapon Weapon, IReadOnlyList<Amount> Ways);

    /// <summary>
    /// The weapons made with the item, by forging or by upgrading another weapon into them, in the order given and
    /// each class's own order. The ways are worded as a weapon's Material List words them. Raising a weapon's level
    /// is not making it, and material points name a category, not an item, so neither counts.
    /// </summary>
    public static IReadOnlyList<WeaponUse> WeaponsUsing(IEnumerable<WeaponClass> classes, string item)
    {
        var uses = new List<WeaponUse>();
        foreach (var cls in classes)
        {
            foreach (var w in cls.Weapons)
            {
                var ways = new List<Amount>();
                foreach (var c in w.Create ?? [])
                {
                    if (Quantity(c.Mats) is > 0 and var n) ways.Add(new(c.Level == 1 ? "Forge" : $"Forge at Lv {c.Level}", n));
                }
                if (w.From is { } from && Quantity(w.Levels[0].Cost ?? []) is > 0 and var up)
                {
                    var name = cls.Weapons.FirstOrDefault(x => x.Row == from.Row)?.Name ?? $"#{from.Row}";
                    ways.Add(new($"Upgrade from {name} at Lv {from.Level}", up));
                }
                if (ways.Count > 0) uses.Add(new(cls, w, ways));
            }
        }
        return uses;

        int Quantity(IReadOnlyList<Material> mats) => mats.Where(m => !m.IsPoints && m.Name == item).Sum(m => m.Qty);
    }

    [GeneratedRegex(" (I|II|III)$")]
    private static partial Regex TierSuffix();

    /// <summary>A Hunter Art's name without its tier: "Absolute Evasion II" → "Absolute Evasion".</summary>
    public static string ArtBaseName(string name) => TierSuffix().Replace(name, "");

    /// <summary>
    /// The weapon order of the Guild Card's weapon usage: GS, LS, SnS, DB, Hammer, HH, Lance, GL, SA, CB, IG, LBG, HBG, Bow.
    /// </summary>
    public static IReadOnlyList<string> GuildCardOrder { get; } =
        ["w00", "w07", "w01", "w11", "w02", "w12", "w03", "w09", "w08", "w14", "w13", "w06", "w04", "w10"];

    /// <summary>Each weapon's colour on the Guild Card, as the MHGU Save Editor shows it.</summary>
    public static IReadOnlyDictionary<string, string> GuildCardColors { get; } = new Dictionary<string, string>
    {
        ["w00"] = "#ff505b", ["w07"] = "#9beaf1", ["w01"] = "#dfd65f", ["w11"] = "#6ac083", ["w02"] = "#c3a3d2",
        ["w12"] = "#f89a64", ["w03"] = "#9fbcff", ["w09"] = "#f4baf5", ["w08"] = "#aaaaaa", ["w14"] = "#fc5800",
        ["w13"] = "#f5f5f5", ["w06"] = "#acd56b", ["w04"] = "#f8899c", ["w10"] = "#55edc4",
    };

    /// <summary>An Art group: one Art and its tiers, keyed by the first tier's id.</summary>
    public sealed record ArtGroup(string Key, string Name, IReadOnlyList<HunterArt> Tiers)
    {
        public string? Weapon => Tiers[0].Weapon;
        public int Category => Tiers[0].Category;
    }

    /// <summary>
    /// The Hunter Arts with each Art's tiers together, generic Arts first, then by weapon in the Guild Card's order,
    /// each weapon's Arts in the game's own order.
    /// </summary>
    public static IReadOnlyList<ArtGroup> ArtGroups(IEnumerable<HunterArt> arts) =>
        arts.GroupBy(a => ArtBaseName(a.Name))
            .Select(g => new ArtGroup(g.First().Id.ToString(), g.Key, g.ToList()))
            .OrderBy(g => g.Weapon is null ? -1 : IndexOf(GuildCardOrder, g.Weapon))
            .ThenBy(g => g.Category)
            .ToList();

    /// <summary>The index in the list, or -1 (as JavaScript's indexOf, so unknown values sort first).</summary>
    public static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (var i = 0; i < list.Count; i++) if (list[i] == value) return i;
        return -1;
    }
}
