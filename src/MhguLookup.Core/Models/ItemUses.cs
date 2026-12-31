namespace MhguLookup.Core.Models;

/// <summary>item-uses.json: what takes an item besides a recipe. A recipe's own file lists what it takes.</summary>
public sealed record ItemUseData(IReadOnlyList<ItemQuest>? Quests, IReadOnlyList<ItemRequest>? Requests, ItemPoints? Points);

/// <summary>A quest to deliver the item in.</summary>
/// <param name="Sub">Asked for by the subquest, not the main objective.</param>
public sealed record ItemQuest(int Quest, string Title, string Category, string Stars, int Qty, bool Sub);

/// <summary>A villager's request for the item, and the Canteen ingredient it unlocks if it does.</summary>
public sealed record ItemRequest(string Npc, int Qty, int? Ingredient, string? IngredientName);

/// <summary>The material points one of the item is worth, and the materials it counts as.</summary>
public sealed record ItemPoints(int Each, IReadOnlyList<string> Kinds);
