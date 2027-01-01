using System.Text.Json.Serialization;
using MhguLookup.Core.Json;

namespace MhguLookup.Core.Models;

/// <summary>ranch.json: what the Palico Ranch offers. Every Opens is how it is unlocked; empty means from the start.</summary>
public sealed record Ranch(Dojo Dojo, MeownsterHunters Hunters, Trader Trader);

/// <param name="Exp">What each round of Intense Training gives: without an item, then with each of <paramref name="Training"/>.</param>
/// <param name="Retrain">The item that lets you choose the new Support Move or Palico Skill.</param>
public sealed record Dojo(
    IReadOnlyList<IReadOnlyList<int>> Exp,
    IReadOnlyList<int> Training,
    int Retrain,
    IReadOnlyList<DojoGroup> Menu);

public sealed record DojoGroup(string Name, IReadOnlyList<DojoOption> Options);

public sealed record DojoOption(string Name, string Desc);

/// <param name="SecretColor">The color of a RARE expedition's extra circle.</param>
/// <param name="ScrapItem">The id that stands for one of the rank's <paramref name="Scraps"/>.</param>
/// <param name="Scraps">By rank.</param>
public sealed record MeownsterHunters(
    IReadOnlyList<HunterLocale> Locales,
    IReadOnlyList<CircleColor> Colors,
    int SecretColor,
    int ScrapItem,
    IReadOnlyList<IReadOnlyList<int>> Scraps);

/// <param name="Bias">The Support Bias of the Palicoes that match it.</param>
/// <param name="Kinds">The kinds of material whose circles have it.</param>
public sealed record CircleColor(string Name, string Rgb, string Bias, IReadOnlyList<string> Kinds);

/// <param name="Ranks">Low, High and G Rank.</param>
public sealed record HunterLocale(string Name, IReadOnlyList<HunterRank> Ranks);

/// <param name="Cost">In Wycademy Points, lowest first.</param>
/// <param name="Each">The two lists every Palico sent brings one item from.</param>
/// <param name="Secret">The item of a RARE expedition's extra circle.</param>
public sealed record HunterRank(
    IReadOnlyList<AwardText> Opens,
    IReadOnlyList<int> Cost,
    IReadOnlyList<HunterCircle> Circles,
    IReadOnlyList<IReadOnlyList<HunterItem>> Each,
    IReadOnlyList<HunterTarget> Targets,
    int Secret);

public sealed record HunterCircle(string Kind, int Color, IReadOnlyList<HunterItem> Items);

[JsonConverter(typeof(HunterItemConverter))]
public sealed record HunterItem(int Item, int Qty, int Percent, int RareQty, int RarePercent);

/// <summary>A large monster that can be on the expedition, and what its circle gives.</summary>
public sealed record HunterTarget(string Monster, int Color, IReadOnlyList<TargetItem> Items);

[JsonConverter(typeof(TargetItemConverter))]
public sealed record TargetItem(int Item, int Qty, int Percent);

/// <param name="Carts">How each of the three carts is unlocked.</param>
/// <param name="Goods">The three stocks of Trade Goods, one of which is out at a time.</param>
public sealed record Trader(
    IReadOnlyList<TradeContact> Contacts,
    IReadOnlyList<IReadOnlyList<AwardText>> Carts,
    IReadOnlyList<TradeStock> Goods,
    IReadOnlyList<SpecialGood> Special);

/// <param name="Orders">What can be ordered, with its points.</param>
/// <param name="Filler">What comes back instead of an item that could not be had, with its quantity.</param>
/// <param name="Bonus">What may come back as well; the second one only after <paramref name="Second"/>.</param>
/// <param name="FeedBonus">The same when Kinsect feed is ordered.</param>
public sealed record TradeContact(
    string Name,
    IReadOnlyList<AwardText> Opens,
    IReadOnlyList<TradeItem> Orders,
    IReadOnlyList<TradeItem> Filler,
    IReadOnlyList<TradeItem> Bonus,
    IReadOnlyList<TradeItem> FeedBonus,
    IReadOnlyList<AwardText> Second);

/// <param name="Amount">Its points, or how many of it.</param>
[JsonConverter(typeof(TradeItemConverter))]
public sealed record TradeItem(int Item, int Amount);

public sealed record TradeStock(IReadOnlyList<AwardText> Opens, IReadOnlyList<TradeItem> Items);

public sealed record SpecialGood(int Item, int Points, IReadOnlyList<AwardText> Opens);
