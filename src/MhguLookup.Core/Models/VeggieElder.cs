using System.Text.Json.Serialization;
using MhguLookup.Core.Json;

namespace MhguLookup.Core.Models;

/// <summary>veggie-elder.json: what the Veggie Elder trades and gives, and where he is. He is in 15 locales.</summary>
/// <param name="Trades">What he trades in every one of them.</param>
/// <param name="NotOn">The quests in his locales that he is not on.</param>
/// <param name="TalkAgain">The chance in percent that he can be talked to again after each talk.</param>
public sealed record VeggieElder(
    IReadOnlyList<ElderTrade> Trades,
    IReadOnlyList<ElderLocale> Maps,
    IReadOnlyList<int> NotOn,
    IReadOnlyList<int> TalkAgain);

/// <param name="Trades">What he trades only here.</param>
/// <param name="Gifts">What he gives a hunter who has no ticket to trade: one of these.</param>
public sealed record ElderLocale(int Map, IReadOnlyList<ElderTrade> Trades, IReadOnlyList<ElderGift> Gifts, IReadOnlyList<ElderSpot> Spots)
{
    /// <summary>The places he stands in: one, or the day's and the night's when they differ.</summary>
    public IReadOnlyList<ElderSpot> Places => Spots.DistinctBy(s => (s.Area, s.At)).ToList();
}

[JsonConverter(typeof(ElderTradeConverter))]
public sealed record ElderTrade(int Ticket, int Item, int Qty);

[JsonConverter(typeof(ElderGiftConverter))]
public sealed record ElderGift(int Item, int Percent);

/// <param name="Area">0 is the base camp.</param>
public sealed record ElderSpot(int Area, bool Night, GatherPlace At)
{
    public string Time => Night ? "Night" : "Day";
}
