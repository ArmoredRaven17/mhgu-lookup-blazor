using System.Globalization;

namespace MhguLookup.Core.Models;

/// <summary>weapon-info.json: the numbers behind the Weapons tab's info sheets (tools/build_weapon_info.py in mhgu-lookup).</summary>
/// <param name="Sharpness">Red to purple.</param>
/// <param name="Recoil">Each recoil rating's name, and what it takes off an ammo's recoil.</param>
/// <param name="Reload">The same for reload.</param>
public sealed record WeaponInfo(
    IReadOnlyList<SharpnessRate> Sharpness,
    IReadOnlyList<ArrowType> Bow,
    IReadOnlyList<ShellType> Shells,
    WyvernsFire WyvernsFire,
    IReadOnlyList<AmmoType> Ammo,
    IReadOnlyList<Amount> Recoil,
    IReadOnlyList<Amount> Reload);

public sealed record SharpnessRate(double Raw, double Element);

/// <param name="Levels">Per level, the power of each arrow, or of each hit of a piercing one.</param>
public sealed record ArrowType(string Name, string Desc, IReadOnlyList<int[]> Levels);

/// <param name="Levels">Per shelling level, the shell's damage and its Fire damage.</param>
public sealed record ShellType(string Name, string Desc, IReadOnlyList<int[]> Levels);

/// <param name="Long">Long shelling's, which is stronger.</param>
public sealed record WyvernsFire(IReadOnlyList<int[]> Levels, IReadOnlyList<int[]> Long);

public sealed record AmmoType(string Name, string Desc, IReadOnlyList<AmmoLevel> Levels);

/// <param name="Lv">Null for an ammo with one level.</param>
/// <param name="Hits">Null when it deals no damage of its own, or the count is not known.</param>
/// <param name="Attack">The element is a percentage of the gun's attack.</param>
/// <param name="Burst">The explosion or blades that follow the hit.</param>
public sealed record AmmoLevel(
    int? Lv,
    int Power,
    int? Hits,
    int Recoil,
    int Reload,
    bool Attack,
    IReadOnlyList<Amount> Effects,
    AmmoBurst? Burst)
{
    /// <summary>The Effect column's text, in the MHFU LookUp's wording: "Fire — ATP × 0.45", "Fire 30 · Dmg 25".</summary>
    public string EffectText
    {
        get
        {
            var parts = Effects.Select(e => Attack
                ? $"{e.Name} — ATP × {(e.Qty / 100.0).ToString("0.00", CultureInfo.InvariantCulture)}"
                : $"{e.Name} {e.Qty}").ToList();
            if (Burst is { } b)
            {
                parts.AddRange(b.Effects.Select(e => $"{e.Name} {e.Qty}"));
                if (b.Power > 0) parts.Add($"Dmg {b.Power}{(b.Hits > 1 ? $"×{b.Hits}" : "")}");
            }
            return string.Join(" · ", parts);
        }
    }
}

public sealed record AmmoBurst(int Power, int Hits, IReadOnlyList<Amount> Effects);
