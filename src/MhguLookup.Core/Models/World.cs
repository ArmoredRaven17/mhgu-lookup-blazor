using System.Text.Json.Serialization;
using MhguLookup.Core.Json;

namespace MhguLookup.Core.Models;

// monsters.json, quests.json, gathering.json, map-areas.json, items.json, combos.json, styles.json

/// <summary>monsters.json</summary>
/// <param name="Classes">The monster classes, in listing order.</param>
public sealed record MonsterData(IReadOnlyList<string> Classes, IReadOnlyList<Monster> Monsters)
{
    public static MonsterData Empty { get; } = new([], []);
}

/// <param name="Quests">[rank, how many quests have it at that rank]</param>
/// <param name="ListClass">Listed under this class's heading instead of its own.</param>
/// <param name="Rewards">Per rank (Low Rank, High Rank, G Rank).</param>
/// <param name="Rage">What being enraged multiplies; null when it changes nothing or the monster has no quest stats.</param>
/// <param name="Ailments">Its own tolerances; a quest scales them (<see cref="QuestStats.Status"/>).</param>
/// <param name="Traps">How long each trap holds it. A trap whose effect has not been read is left out.</param>
public sealed record Monster(
    string Id,
    string Name,
    bool Small,
    string Class,
    IReadOnlyList<Amount> Quests,
    string? ListClass,
    HitZones? Hz,
    IReadOnlyDictionary<string, MonsterRewards>? Rewards,
    Rage? Rage = null,
    IReadOnlyList<Ailment>? Ailments = null,
    IReadOnlyList<Trap>? Traps = null);

/// <param name="Def">The damage it takes, so higher is weaker, as in <see cref="QuestStats"/>.</param>
public sealed record Rage(double Atk, double Def);

/// <summary>A monster's hit zones: each zone's damage row, then its parts.</summary>
public sealed record HitZones(IReadOnlyList<HitZone> Zones, IReadOnlyList<MonsterPart> Parts);

/// <param name="Row">The damage taken, keyed by zone type (cut, impact, fire, …).</param>
public sealed record HitZone(string Name, IReadOnlyDictionary<string, int> Row);

/// <param name="Extract">The Kinsect extract colour: red, orange, white or green.</param>
public sealed record MonsterPart(string Name, int Stagger, int? Break, string? Extract);

/// <summary>Every carve and drop list the game has for a monster at one rank.</summary>
public sealed record MonsterRewards(
    IReadOnlyList<RewardList>? Carve,
    IReadOnlyList<RewardList>? Tail,
    IReadOnlyList<RewardList>? Mine,
    IReadOnlyList<RewardList>? Capture,
    IReadOnlyList<RewardList>? Shiny,
    IReadOnlyList<RewardList>? Gather,
    IReadOnlyList<BreakList>? Break);

/// <param name="Band">A Deviant's level band.</param>
/// <param name="Slot">The slot of a shiny drop or gathered list (some monsters have several).</param>
/// <param name="Levels">The Special Permit levels that use this band.</param>
public sealed record RewardList(int? Band, int? Slot, string? Levels, IReadOnlyList<RewardRow> Rows);

/// <param name="Name">The parts the break comes from, as the Parts table names them.</param>
public sealed record BreakList(int N, int Band, string? Levels, string? Name, IReadOnlyList<RewardRow> Rows);

/// <summary>A boss's stats in a quest: HP with the range the quest's difficulty rolls, and the multipliers.</summary>
/// <param name="Size">The smallest and the largest it can be, in percent.</param>
public sealed record QuestStats(int Hp, int HpMin, int HpMax, double Atk, double Def, double Stagger, IReadOnlyList<int> Size, IReadOnlyList<StatusStat> Status);

/// <summary>A quest from quests.json.</summary>
/// <param name="Others">The quest text's other monsters.</param>
/// <param name="Category">Village, Hub, Arena, Event, Special Permit or Training.</param>
/// <param name="Stars">"3★", "G2★", "Permit Lv 4".</param>
/// <param name="Order">The quest boards' order.</param>
/// <param name="Time">Minutes.</param>
public sealed record Quest(
    int Id,
    string Title,
    string Client,
    string Desc,
    string Others,
    string Objective,
    QuestTarget? Target,
    string Failure,
    string Subquest,
    string Category,
    string Stars,
    int Level,
    string Rank,
    bool Key,
    int Order,
    string Locale,
    int Time,
    int Fee,
    int Reward,
    int Hrp,
    int SubReward,
    int SubHrp,
    IReadOnlyList<string> Requirements,
    IReadOnlyList<QuestMonster> Monsters,
    IReadOnlyList<QuestReward>? Rewards = null);

/// <summary>One of a quest's reward tables. It holds one list of items or several, each with the game's own flag.</summary>
/// <param name="Slot">A, B, C, D or Sub.</param>
/// <param name="Flag">When <see cref="Items"/> applies: see tools/build_quests.py in MHGU LookUp.</param>
/// <param name="Guaranteed">The item the first pick always gives; the other picks are rolled.</param>
/// <param name="More">The table's further lists.</param>
public sealed record QuestReward(
    string Slot,
    int Flag,
    IReadOnlyList<ChanceItem> Items,
    Amount? Guaranteed,
    IReadOnlyList<QuestRewardList>? More)
{
    /// <summary>A list the quest always gives one item from.</summary>
    private const int Always = 3;

    /// <summary>A list that replaces the table's first one in some states of the quest.</summary>
    private const int Alternate = 4;

    /// <summary>
    /// The lists that can be shown without saying when they apply: a table's only list, every list that is always
    /// given, or the list an alternate would replace. A table whose lists each have a condition has none.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ChanceItem>> PlainLists =>
        More is null || More.All(m => m.Flag == Alternate) ? [Items]
        : Flag == Always && More.All(m => m.Flag == Always) ? [Items, .. More.Select(m => m.Items)]
        : [];
}

public sealed record QuestRewardList(int Flag, IReadOnlyList<ChanceItem> Items);

/// <summary>A quest's main target: a monster, or an item to deliver.</summary>
public sealed record QuestTarget(string? Monster, int? Item);

/// <summary>A locale's gathering points, by rank and area.</summary>
public sealed record GatherMap(int Map, string Name, IReadOnlyList<GatherRank> Ranks)
{
    /// <summary>The name of every item its points can give, fishing spots included.</summary>
    public IEnumerable<string> ItemNames =>
        Ranks.SelectMany(r => r.Areas).SelectMany(a => a.Points).SelectMany(p => p.AllItems).Select(i => i.Name).Distinct();
}

public sealed record GatherRank(string Rank, IReadOnlyList<GatherArea> Areas);

public sealed record GatherArea(int Area, string Name, IReadOnlyList<GatherPoint> Points);

/// <summary>
/// A gathering point. A fixed point has <see cref="Items"/>; a random point rolls one of its <see cref="Outcomes"/>;
/// a fishing spot has a list per bait.
/// </summary>
/// <param name="Kind">Gathering, Ore Mining, Insect Catching or Fishing.</param>
/// <param name="At">Where it is on the maps: one place, or for a random point every place the quest can put it.
/// Null when the game has no place for it.</param>
/// <param name="Secret">In the secret area, where that is a ledge in an ordinary area.</param>
public sealed record GatherPoint(
    string Kind,
    IReadOnlyList<ChanceItem>? Items,
    bool Random,
    IReadOnlyList<GatherOutcome>? Outcomes,
    IReadOnlyList<GatherBait>? Baits,
    IReadOnlyList<GatherPlace>? At,
    bool Secret = false)
{
    /// <summary>Every item the point can give.</summary>
    public IEnumerable<ChanceItem> AllItems =>
        Items ?? Outcomes?.SelectMany(o => o.Items) ?? Baits?.SelectMany(b => b.Items) ?? [];
}

/// <summary>A place on the area's map and on the whole locale's, in the drawings' own pixels.</summary>
/// <param name="WholeX">Null, as is <paramref name="WholeY"/>, for an area the whole map does not show.</param>
[JsonConverter(typeof(GatherPlaceConverter))]
public sealed record GatherPlace(double AreaX, double AreaY, double? WholeX, double? WholeY)
{
    /// <summary>Every map drawing is this many pixels wide and high.</summary>
    public const int MapSize = 256;
}

/// <summary>Where a locale's areas are on its map drawings, base camp included, in the drawings' own pixels.</summary>
public sealed record LocaleAreas(int Map, IReadOnlyList<MapArea> Areas);

/// <param name="Area">0 is the base camp.</param>
/// <param name="Shape">Its outline on the whole locale's drawing, an SVG path; null if that does not show it.</param>
/// <param name="Label">Its number (the base camp's tent) there; null likewise.</param>
/// <param name="Exits">The numbers at the exits on the area's own drawing.</param>
/// <param name="Secret">A secret area of its own: no other area leads into it.</param>
public sealed record MapArea(int Area, string Name, string? Shape, MapBox? Label, IReadOnlyList<MapExit> Exits, bool Secret = false)
{
    public string Title => Secret ? $"{Name} (Secret Area)" : Name;
}

[JsonConverter(typeof(MapExitConverter))]
public sealed record MapExit(int Area, MapBox Box);

[JsonConverter(typeof(MapBoxConverter))]
public sealed record MapBox(int X, int Y, int Width, int Height);

public sealed record GatherOutcome(int Chance, IReadOnlyList<ChanceItem> Items);

public sealed record GatherBait(string Bait, IReadOnlyList<ChanceItem> Items);

/// <param name="Buy">Only for an item the shop sells.</param>
/// <param name="Value">What one is worth when a cost asks for a Material Type instead of an item.</param>
/// <param name="Types">The Material Types it counts as; null when it is no material.</param>
/// <param name="Section">The section of the Items list it is under.</param>
/// <param name="Part">The part of that section, such as the monster a material is from; null for one listed before the parts.</param>
public sealed record Item(int Id, string Name, string Desc, int Rarity, int Carry, int? Buy, int Sell, int? Value, IReadOnlyList<string>? Types,
    string Section, string? Part);

/// <param name="Ids">The item ids of A, B and the result.</param>
/// <param name="Qty">The fewest and the most it makes.</param>
public sealed record Combo(string A, string B, string Result, int Rate, int[] Qty, int[] Ids)
{
    /// <summary>As the game's combining menu shows it: "3", or "2-4".</summary>
    public string Amount => Qty[0] == Qty[1] ? $"{Qty[0]}" : $"{Qty[0]}-{Qty[1]}";
}

/// <summary>A Hunting Style: the style select's summary and description, and its SP State.</summary>
public sealed record Style(string Key, string Name, string Short, string Full, string Sp);
