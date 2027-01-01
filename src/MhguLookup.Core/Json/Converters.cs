using System.Text.Json;
using System.Text.Json.Serialization;
using MhguLookup.Core.Models;

namespace MhguLookup.Core.Json;

// Converters for the data files' positional rows. The files are only ever read, so writing is not supported.

/// <summary>Base for a read-only converter.</summary>
public abstract class ReadOnlyConverter<T> : JsonConverter<T>
{
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        throw new NotSupportedException($"{typeof(T).Name} is read from the data files and never written.");
}

/// <summary><c>[name, quantity]</c></summary>
public sealed class AmountConverter : ReadOnlyConverter<Amount>
{
    public override Amount Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var a = new Amount(Positional.String(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return a;
    }
}

/// <summary><c>[item, quantity]</c>, or <c>[category, points, "pts"]</c> for a material-point cost.</summary>
public sealed class MaterialConverter : ReadOnlyConverter<Material>
{
    public override Material Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var name = Positional.String(ref r);
        var qty = Positional.Int(ref r);
        if (!Positional.TryNext(ref r)) return new Material(name, qty, false);
        var points = r.GetString() == "pts";
        Positional.End(ref r);
        return new Material(name, qty, points);
    }
}

/// <summary><c>[item, quantity, percent]</c></summary>
public sealed class ChanceItemConverter : ReadOnlyConverter<ChanceItem>
{
    public override ChanceItem Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var c = new ChanceItem(Positional.String(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return c;
    }
}

/// <summary><c>[x on the area's map, y]</c>, then <c>x on the whole map, y</c> if it shows the area</summary>
public sealed class GatherPlaceConverter : ReadOnlyConverter<GatherPlace>
{
    public override GatherPlace Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        double x = Positional.Double(ref r), y = Positional.Double(ref r);
        if (!Positional.TryNext(ref r)) return new GatherPlace(x, y, null, null);
        var p = new GatherPlace(x, y, r.GetDouble(), Positional.Double(ref r));
        Positional.End(ref r);
        return p;
    }
}

/// <summary><c>[ticket id, item id, quantity]</c></summary>
public sealed class ElderTradeConverter : ReadOnlyConverter<ElderTrade>
{
    public override ElderTrade Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var trade = new ElderTrade(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return trade;
    }
}

/// <summary><c>[item id, percent]</c></summary>
public sealed class ElderGiftConverter : ReadOnlyConverter<ElderGift>
{
    public override ElderGift Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var gift = new ElderGift(Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return gift;
    }
}

/// <summary><c>[item id, quantity, percent, quantity, percent]</c>, the second pair on a RARE expedition; 0 when not in it</summary>
public sealed class HunterItemConverter : ReadOnlyConverter<HunterItem>
{
    public override HunterItem Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var i = new HunterItem(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return i;
    }
}

/// <summary><c>[item id, quantity, percent]</c></summary>
public sealed class TargetItemConverter : ReadOnlyConverter<TargetItem>
{
    public override TargetItem Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var i = new TargetItem(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return i;
    }
}

/// <summary><c>[item id, points or quantity]</c></summary>
public sealed class TradeItemConverter : ReadOnlyConverter<TradeItem>
{
    public override TradeItem Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var i = new TradeItem(Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return i;
    }
}

/// <summary><c>[x, y, width, height]</c></summary>
public sealed class MapBoxConverter : ReadOnlyConverter<MapBox>
{
    public override MapBox Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var b = new MapBox(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return b;
    }
}

/// <summary><c>[area it leads to, x, y, width, height]</c></summary>
public sealed class MapExitConverter : ReadOnlyConverter<MapExit>
{
    public override MapExit Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var e = new MapExit(Positional.Int(ref r),
            new MapBox(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r)));
        Positional.End(ref r);
        return e;
    }
}

/// <summary><c>[item id, item name, quantity, percent]</c></summary>
public sealed class RewardRowConverter : ReadOnlyConverter<RewardRow>
{
    public override RewardRow Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var row = new RewardRow(Positional.Int(ref r), Positional.String(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return row;
    }
}

/// <summary><c>[first, repeat, first with Horn Maestro, repeat with Horn Maestro]</c>, in seconds.</summary>
public sealed class SongTimesConverter : ReadOnlyConverter<SongTimes>
{
    public override SongTimes Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var times = new SongTimes(Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return times;
    }
}

/// <summary><c>[ammo, total, clip]</c></summary>
public sealed class InternalAmmoConverter : ReadOnlyConverter<InternalAmmo>
{
    public override InternalAmmo Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var a = new InternalAmmo(Positional.String(ref r), Positional.Int(ref r), Positional.Int(ref r));
        Positional.End(ref r);
        return a;
    }
}

/// <summary><c>[ammo, shots, power %, wait]</c></summary>
public sealed class RapidFireConverter : ReadOnlyConverter<RapidFire>
{
    public override RapidFire Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var a = new RapidFire(Positional.String(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.String(ref r));
        Positional.End(ref r);
        return a;
    }
}

/// <summary><c>[status, initial, step, max]</c></summary>
public sealed class StatusStatConverter : ReadOnlyConverter<StatusStat>
{
    public override StatusStat Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var s = new StatusStat(Positional.String(ref r), Positional.Double(ref r), Positional.Double(ref r), Positional.Double(ref r));
        Positional.End(ref r);
        return s;
    }
}

/// <summary><c>[name, initial, increase, max, seconds or null, damage or null, [amount, seconds] or null]</c></summary>
public sealed class AilmentConverter : ReadOnlyConverter<Ailment>
{
    public override Ailment Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var (name, initial, increase, max) = (Positional.String(ref r), Positional.Int(ref r), Positional.Int(ref r), Positional.Int(ref r));
        double? duration = Positional.NextIsNull(ref r) ? null : r.GetDouble();
        var damage = Positional.NullableInt(ref r);
        (int, double)? recovery = null;
        if (!Positional.NextIsNull(ref r))
        {
            recovery = (Positional.Int(ref r), Positional.Double(ref r));
            Positional.End(ref r);
        }
        Positional.End(ref r);
        return new Ailment(name, initial, increase, max, duration, damage, recovery);
    }
}

/// <summary><c>[item, [normal, enraged, exhausted] or null]</c></summary>
public sealed class TrapConverter : ReadOnlyConverter<Trap>
{
    public override Trap Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var item = Positional.String(ref r);
        TrapTimes? times = null;
        if (!Positional.NextIsNull(ref r))
        {
            times = new TrapTimes(Positional.Double(ref r), Positional.Double(ref r), Positional.Double(ref r));
            Positional.End(ref r);
        }
        Positional.End(ref r);
        return new Trap(item, times);
    }
}

/// <summary><c>[kind, where, detail, percent or null]</c></summary>
public sealed class ItemSourceConverter : ReadOnlyConverter<ItemSource>
{
    public override ItemSource Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var s = new ItemSource(Positional.String(ref r), Positional.String(ref r), Positional.String(ref r), Positional.NullableInt(ref r));
        Positional.End(ref r);
        return s;
    }
}

/// <summary><c>[monster id, name, stats in this quest]</c>; the stats may be missing or null.</summary>
public sealed class QuestMonsterConverter : ReadOnlyConverter<QuestMonster>
{
    public override QuestMonster Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        Positional.Start(ref r);
        var id = Positional.String(ref r);
        var name = Positional.String(ref r);
        if (!Positional.TryNext(ref r)) return new QuestMonster(id, name, null);
        var stats = r.TokenType == JsonTokenType.Null ? null : JsonSerializer.Deserialize(ref r, LookupJsonContext.Default.QuestStats);
        Positional.End(ref r);
        return new QuestMonster(id, name, stats);
    }
}
