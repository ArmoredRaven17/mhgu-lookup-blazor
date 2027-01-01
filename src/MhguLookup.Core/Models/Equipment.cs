using MhguLookup.Core.Json;
using System.Text.Json.Serialization;

namespace MhguLookup.Core.Models;

// weapons.json, weapons/wNN.json, armor.json, decorations.json, horn-songs.json

/// <summary>weapons.json: the weapon classes, and the sharpness table every weapon's gauge is a row of.</summary>
/// <param name="Sharpness">Per row, where each of the 7 colours (red .. purple) ends.</param>
public sealed record WeaponIndex(IReadOnlyList<WeaponClassInfo> Classes, IReadOnlyList<int[]> Sharpness);

public sealed record WeaponClassInfo(string Id, string Name, int Count);

/// <summary>weapons/wNN.json: one weapon class, its weapons in upgrade-tree order.</summary>
public sealed record WeaponClass(string Id, string Name, IReadOnlyList<Weapon> Weapons);

public sealed record Weapon(
    int Row,
    string Name,
    IReadOnlyList<WeaponForm> Forms,
    int Rarity,
    int Depth,
    string? Element,
    string? Element2,
    string? Phial,
    string? Shelling,
    IReadOnlyList<ForgeRecipe>? Create,
    TreeLink? From,
    IReadOnlyList<TreeLink> Into,
    IReadOnlyList<WeaponLevel> Levels);

/// <summary>A name the weapon takes from level <see cref="From"/> on, with the game's text for it.</summary>
public sealed record WeaponForm(string Name, string Text, int From);

public sealed record ForgeRecipe(int Level, int Zenny, IReadOnlyList<Material> Mats);

/// <summary>A link in the upgrade tree: a weapon's row and the level the upgrade happens at.</summary>
public sealed record TreeLink(int Row, int Level);

/// <param name="Cost">The materials for the level: at level 1, for upgrading into the weapon.</param>
/// <param name="Zenny">What that costs in zenny.</param>
public sealed record WeaponLevel(
    int Lv,
    int Raw,
    int Aff,
    int Defense,
    int Slots,
    int? Ele,
    int? Ele2,
    int[]? Sharp,
    int? PhialValue,
    int? ShellLv,
    IReadOnlyList<string>? Notes,
    BowStats? Bow,
    GunStats? Gun,
    IReadOnlyList<Material>? Cost,
    int? Zenny)
{
    /// <summary>The row of the sharpness table this level's gauge comes from.</summary>
    public int SharpRow => Sharp![0];

    /// <summary>The gauge's length at Handicraft +0.</summary>
    public int SharpLength => Sharp![1];
}

/// <param name="Open">How many charge levels are open without the Load Up skill.</param>
/// <param name="Boost">The coatings the bow boosts.</param>
public sealed record BowStats(string Arc, int Open, IReadOnlyList<string> Shots, IReadOnlyList<string> Coatings, IReadOnlyList<string>? Boost);

public sealed record GunStats(
    string Reload,
    string Recoil,
    string Deviation,
    IReadOnlyList<Amount> Ammo,
    IReadOnlyList<InternalAmmo> Internal,
    IReadOnlyList<Amount>? Crouch,
    IReadOnlyList<RapidFire>? Rapid);

/// <summary>horn-songs.json</summary>
public sealed record HornSongs(IReadOnlyDictionary<string, string> Colours, IReadOnlyList<HornSong> Songs);

/// <param name="Encore">The effect when the song is played again while it lasts.</param>
/// <param name="Times">How long it lasts, for each of the effects a song has; null when it works at once.</param>
/// <param name="Extends">It adds its time to every song effect still running, and has none of its own.</param>
public sealed record HornSong(
    IReadOnlyList<string> Notes, string Name, string Effect, string Encore, IReadOnlyList<SongTimes>? Times, bool Extends)
{
    /// <summary>"3'", or "+30"" for a song that only extends the others.</summary>
    public string? Duration => Text(t => t.First, Extends);

    /// <summary>"+1'30"": an encore adds to the time left, up to the full duration.</summary>
    public string? EncoreDuration => Text(t => t.Repeat, true);

    /// <summary>Both with the Horn Maestro skill: "4', +2'".</summary>
    public string? MaestroDuration => Times is null ? null : $"{Text(t => t.FirstSkill, Extends)}, {Text(t => t.RepeatSkill, true)}";

    // Effects that last the same are given once. Written as in the MHFU LookUp: 1'30".
    private string? Text(Func<SongTimes, int> of, bool adds) => Times is null ? null : string.Join(" / ", Times.Select(of).Distinct().Select(s =>
        (adds ? "+" : "") + (s >= 60 ? $"{s / 60}'" : "") + (s % 60 > 0 ? $"{s % 60}\"" : "")));
}

/// <summary>A song effect's seconds: the first play and each encore, then both with Horn Maestro.</summary>
[JsonConverter(typeof(SongTimesConverter))]
public sealed record SongTimes(int First, int Repeat, int FirstSkill, int RepeatSkill);

/// <summary>An armor set from armor.json, which comes in the game's own listing order.</summary>
/// <param name="Event">Listed after the last RARE 11 set: the event sets.</param>
/// <param name="Class">Blademaster, Gunner or Both.</param>
/// <param name="Gender">Male, Female or Both.</param>
/// <param name="Res">Fire, water, thunder, ice and dragon resistance of each piece.</param>
/// <param name="Defense">Each piece's defense per upgrade level.</param>
/// <param name="Upgrades">The cost of level 2, 3, …</param>
public sealed record ArmorSet(
    int Id,
    string Name,
    int Rarity,
    int Sort,
    bool Event,
    string Class,
    string Gender,
    int Zenny,
    IReadOnlyList<int> Res,
    IReadOnlyList<int> Defense,
    IReadOnlyList<ArmorPiece> Pieces,
    IReadOnlyList<IReadOnlyList<Material>> Upgrades);

public sealed record ArmorPiece(string Slot, string Name, string Desc, int Slots, IReadOnlyList<Amount> Skills, IReadOnlyList<Material>? Create);

/// <param name="Id">Its item id.</param>
public sealed record Decoration(int Id, string Name, string Desc, int Slots, IReadOnlyList<Amount> Skills, IReadOnlyList<IReadOnlyList<Material>> Recipes)
{
    /// <summary>The skill it gives; every jewel gives one, and can take from another.</summary>
    public Amount Gives => Skills.First(s => s.Qty > 0);

    /// <summary>Its name with the skill's in place of its own, as the game ends them: "Antidote Jwl 1" is "Poison Jwl 1".</summary>
    public string SkillName => $"{Gives.Name} Jwl {Slots}";
}
