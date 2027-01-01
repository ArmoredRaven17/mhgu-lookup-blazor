using System.Text.RegularExpressions;
using MhguLookup.Core.Models;
using MhguLookup.Core.Theme;

namespace MhguLookup.Core.Lists;

/// <summary>A group of the filter's ammo choices.</summary>
/// <param name="Internal">The gun's internal ammo; otherwise what it loads into its clip.</param>
/// <param name="Names">Without the level: "Normal S".</param>
public sealed record AmmoChoices(string Title, bool Internal, IReadOnlyList<string> Names);

/// <summary>What the weapon filter offers for a class: only what its weapons have. An empty list is a section the class lacks.</summary>
public sealed partial record WeaponFilterOptions(
    IReadOnlyList<string> Elements,
    bool Sharpness,
    IReadOnlyList<string> FirstNotes,
    IReadOnlyList<string> OtherNotes,
    IReadOnlyList<string> Shelling,
    IReadOnlyList<string> Coatings,
    IReadOnlyList<string> Shots,
    IReadOnlyList<AmmoChoices> Ammo)
{
    /// <summary>The choice for a weapon without an element.</summary>
    public const string Raw = "Raw";

    // The MHFU LookUp's choices in its order, with GU's own after them.
    private static readonly string[] NoteOrder = ["White", "Purple", "Blue", "Sky Blue", "Yellow", "Red", "Green", "Orange"];
    private static readonly string[] ShellingOrder = ["Normal", "Long", "Wide"];
    private static readonly string[] ShotOrder = ["Rapid", "Pierce", "Spread", "Heavy"];
    private static readonly string[] CoatingOrder =
        ["Power Coating", "Poison Coating", "Para Coating", "Sleep Coating", "C.Range Coating", "Elem Coating", "Exhaust Coating", "Blast Coating"];
    private static readonly (string Title, string[] Names)[] ClipAmmo =
    [
        ("Raw Ammo", ["Normal S", "Pierce S", "Pellet S", "Crag S", "Clust S"]),
        ("Support Ammo", ["Recover S", "Poison S", "Para S", "Sleep S", "Exhaust S"]),
        ("Element Ammo", ["Flaming S", "Water S", "Thunder S", "Freeze S", "Dragon S"]),
        ("Other Ammo", ["Tranq S", "Paint S"]),
    ];

    /// <param name="ammoOrder">The game's order of its ammo, for the internal ammo.</param>
    public static WeaponFilterOptions For(WeaponClass cls, IReadOnlyList<string> ammoOrder)
    {
        var levels = cls.Weapons.SelectMany(w => w.Levels).ToList();
        var elements = cls.Weapons.SelectMany(w => new[] { w.Element, w.Element2 }).OfType<string>().ToHashSet();
        var notes = levels.Select(l => l.Notes).OfType<IReadOnlyList<string>>().ToList();
        var bows = levels.Select(l => l.Bow).OfType<BowStats>().ToList();
        var guns = levels.Select(l => l.Gun).OfType<GunStats>().ToList();
        var clip = guns.SelectMany(g => g.Ammo).Select(a => WithoutLevel(a.Name)).ToHashSet();
        return new WeaponFilterOptions(
            elements.Count == 0 ? [] : [Raw, .. Ordered(elements, [.. GameColors.Element.Keys])],
            levels.Any(l => l.Sharp is not null),
            Ordered(notes.Select(n => n[0]), NoteOrder),
            Ordered(notes.SelectMany(n => n.Skip(1)), NoteOrder),
            Ordered(cls.Weapons.Select(w => w.Shelling).OfType<string>(), ShellingOrder),
            Ordered(bows.SelectMany(b => b.Coatings).Select(WithoutLevel), CoatingOrder),
            Ordered(bows.SelectMany(b => b.Shots).Select(WithoutLevel), ShotOrder),
            guns.Count == 0 ? [] :
            [
                .. ClipAmmo.Select(g => new AmmoChoices(g.Title, false, g.Names.Where(clip.Contains).ToList())),
                new AmmoChoices("Internal Ammo", true, Ordered(guns.SelectMany(g => g.Internal).Select(a => WithoutLevel(a.Ammo)), ammoOrder)),
            ]);
    }

    // The names, each once, in the order given; one the order lacks comes last.
    private static List<string> Ordered(IEnumerable<string> names, IReadOnlyList<string> order) =>
        names.Distinct().OrderBy(n => Grouping.IndexOf(order, n) is >= 0 and var i ? i : int.MaxValue).ThenBy(n => n, StringComparer.Ordinal).ToList();

    [GeneratedRegex(@" Lv(\d)$")]
    private static partial Regex LevelSuffix();

    /// <summary>"Pierce S Lv2" → "Pierce S".</summary>
    public static string WithoutLevel(string name) => LevelSuffix().Replace(name, "");

    /// <summary>"Rapid Lv4" → 4; 0 without a level.</summary>
    public static int LevelOf(string name) => LevelSuffix().Match(name) is { Success: true } m ? m.Groups[1].Value[0] - '0' : 0;
}

public enum AffinityFilter { Any, Positive, Negative }

/// <summary>
/// The Weapons tab's filter, as in the MHFU LookUp. A weapon is judged by its top level, the one its page opens on.
/// </summary>
public sealed class WeaponFilter
{
    public string Name { get; set; } = "";
    public HashSet<string> Elements { get; private init; } = [];
    public int MinAttack { get; set; }
    public int MinSlots { get; set; }
    public AffinityFilter Affinity { get; set; }
    public bool DefenseBonus { get; set; }

    /// <summary>The colour the gauge must reach, as its index from red; 0 for any.</summary>
    public int MinSharpness { get; set; }

    /// <summary>The notes the horn must have; the first is its first note. Empty for any.</summary>
    public string[] Notes { get; private init; } = ["", "", ""];

    public string Shelling { get; set; } = "";
    public int MinShellLevel { get; set; }
    public HashSet<string> Coatings { get; private init; } = [];

    /// <summary>The shot types wanted, each with its lowest level.</summary>
    public Dictionary<string, int> Shots { get; private init; } = [];

    /// <summary>The charge level one of <see cref="Shots"/> must be at; 0 for any.</summary>
    public int ChargeLevel { get; set; }

    /// <summary>The ammo wanted, by the group it was chosen in.</summary>
    public HashSet<(string Group, string Name)> Ammo { get; private init; } = [];

    public bool IsActive => Name.Length > 0 || Elements.Count > 0 || MinAttack > 0 || MinSlots > 0 || Affinity != AffinityFilter.Any || DefenseBonus
        || MinSharpness > 0 || Notes.Any(n => n.Length > 0) || Shelling.Length > 0 || MinShellLevel > 0
        || Coatings.Count > 0 || Shots.Count > 0 || Ammo.Count > 0;

    public WeaponFilter Clone() => new()
    {
        Name = Name, Elements = [.. Elements], MinAttack = MinAttack, MinSlots = MinSlots, Affinity = Affinity, DefenseBonus = DefenseBonus,
        MinSharpness = MinSharpness, Notes = [.. Notes], Shelling = Shelling, MinShellLevel = MinShellLevel,
        Coatings = [.. Coatings], Shots = new(Shots), ChargeLevel = ChargeLevel, Ammo = [.. Ammo],
    };

    /// <summary>
    /// The filter with only what the class offers. It is kept from class to class, and a choice made for another class
    /// (a coating, a note) would hide every weapon of this one.
    /// </summary>
    public WeaponFilter For(WeaponFilterOptions options)
    {
        var f = Clone();
        f.Elements.IntersectWith(options.Elements);
        if (!options.Sharpness) f.MinSharpness = 0;
        if (options.FirstNotes.Count == 0) Array.Fill(f.Notes, "");
        if (options.Shelling.Count == 0) (f.Shelling, f.MinShellLevel) = ("", 0);
        f.Coatings.IntersectWith(options.Coatings);
        foreach (var shot in f.Shots.Keys.Except(options.Shots).ToList()) f.Shots.Remove(shot);
        f.Ammo.RemoveWhere(a => !options.Ammo.Any(g => g.Title == a.Group && g.Names.Contains(a.Name)));
        return f;
    }

    /// <param name="sharpness">weapons.json's sharpness table.</param>
    public bool Matches(Weapon w, WeaponFilterOptions options, IReadOnlyList<int[]> sharpness)
    {
        var l = w.Levels[^1];
        return (Name.Length == 0 || w.Forms.Select(f => f.Name).Append(w.Name).Any(n => n.Contains(Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            && (Elements.Count == 0 || Elements.Contains(w.Element ?? WeaponFilterOptions.Raw) || w.Element2 is { } second && Elements.Contains(second))
            && l.Raw >= MinAttack
            && l.Slots >= MinSlots
            && Affinity switch { AffinityFilter.Positive => l.Aff > 0, AffinityFilter.Negative => l.Aff < 0, _ => true }
            && (!DefenseBonus || l.Defense > 0)
            && (MinSharpness == 0 || l.Sharp is not null && ReachesSharpness(l, sharpness))
            && HasNotes(l.Notes)
            && (Shelling.Length == 0 || w.Shelling == Shelling)
            && (MinShellLevel == 0 || l.ShellLv >= MinShellLevel)
            && (Coatings.Count == 0 || l.Bow is { } bow && bow.Coatings.Any(c => Coatings.Contains(WeaponFilterOptions.WithoutLevel(c))))
            && HasShots(l.Bow)
            && HasAmmo(l.Gun, options);
    }

    // With Handicraft +2, as the MHFU LookUp counts the gauge with its Sharpness +1 skill.
    private bool ReachesSharpness(WeaponLevel l, IReadOnlyList<int[]> sharpness) =>
        GameColors.SharpSegments(sharpness[l.SharpRow], l.SharpLength + 50).Skip(MinSharpness).Any(length => length > 0);

    private bool HasNotes(IReadOnlyList<string>? notes)
    {
        if (Notes.All(n => n.Length == 0)) return true;
        if (notes is null) return false;
        return (Notes[0].Length == 0 || notes[0] == Notes[0])
            && Notes.Skip(1).Where(n => n.Length > 0).GroupBy(n => n).All(want => notes.Skip(1).Count(n => n == want.Key) >= want.Count());
    }

    private bool HasShots(BowStats? bow)
    {
        if (Shots.Count == 0) return true;
        if (bow is null) return false;
        bool Wanted(string shot) => Shots.TryGetValue(WeaponFilterOptions.WithoutLevel(shot), out var min) && WeaponFilterOptions.LevelOf(shot) >= min;
        // At one charge level a single shot is fired, so any of the wanted ones will do; otherwise the bow needs each.
        if (ChargeLevel > 0) return ChargeLevel <= bow.Shots.Count && Wanted(bow.Shots[ChargeLevel - 1]);
        return Shots.Keys.All(type => bow.Shots.Any(s => WeaponFilterOptions.WithoutLevel(s) == type && Wanted(s)));
    }

    // Any one of a group's, for every group something was chosen in.
    private bool HasAmmo(GunStats? gun, WeaponFilterOptions options)
    {
        if (Ammo.Count == 0) return true;
        if (gun is null) return false;
        var clip = gun.Ammo.Select(a => WeaponFilterOptions.WithoutLevel(a.Name)).ToHashSet();
        var inside = gun.Internal.Select(a => WeaponFilterOptions.WithoutLevel(a.Ammo)).ToHashSet();
        return Ammo.GroupBy(a => a.Group).All(g => g.Any(a => (options.Ammo.First(o => o.Title == g.Key).Internal ? inside : clip).Contains(a.Name)));
    }
}
