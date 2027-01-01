using System.Text.RegularExpressions;
using MhguLookup.Core.Models;

namespace MhguLookup.Core.Lists;

/// <summary>Tickets that differ only by their numeral and trade for the same item, as one row: "Redhelm Hunter I-XV".</summary>
/// <param name="Ticket">The first one's id.</param>
public sealed record TicketRow(string Name, int Ticket, int Item);

public static partial class ElderTrades
{
    public static IReadOnlyList<TicketRow> Rows(IEnumerable<ElderTrade> trades, IReadOnlyDictionary<int, string> names) =>
        trades.Select(t => (Trade: t, Name: names[t.Ticket], Numeral: Numeral().Match(names[t.Ticket])))
            .GroupBy(t => (Series: t.Numeral.Success ? t.Name[..t.Numeral.Index] : t.Name, Numbered: t.Numeral.Success, t.Trade.Item))
            .Select(g => new TicketRow(
                g.Count() == 1 ? g.First().Name : $"{g.First().Name}-{g.Last().Numeral.Value.Trim()}", g.First().Trade.Ticket, g.Key.Item))
            .ToList();

    [GeneratedRegex(" [IVX]+$")]
    private static partial Regex Numeral();
}
