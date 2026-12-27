namespace MhguLookup.Core.Models;

/// <summary>The armor and weapons made from a monster (equipment.json, by monster id).</summary>
public sealed record MonsterEquipment(IReadOnlyList<EquipmentArmor> Armor, IReadOnlyList<EquipmentWeapon> Weapons);

/// <summary>An armor set, as much of it as a link to its page shows.</summary>
public sealed record EquipmentArmor(int Id, string Name, int Rarity, string Class, string Gender);

/// <summary>A weapon, as much of it as a link to its page shows. <paramref name="Cls"/> is its class, w00 .. w14.</summary>
public sealed record EquipmentWeapon(string Cls, int Row, string Name, int Rarity);
