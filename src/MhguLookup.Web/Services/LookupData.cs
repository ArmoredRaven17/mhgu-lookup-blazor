using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;
using MhguLookup.Core;
using MhguLookup.Core.Models;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace MhguLookup.Web.Services;

/// <summary>
/// Loads the game data from <c>wwwroot/data/*.json</c>. Each file is fetched once per session and shared,
/// so switching tabs never downloads it again.
/// </summary>
public sealed class LookupData(HttpClient http)
{
    private static LookupJsonContext Ctx => LookupJsonContext.Default;

    private readonly ConcurrentDictionary<string, Task<object>> _cache = new();

    public Task<SkillData> Skills() => Load("skills.json", Ctx.SkillData);
    public Task<List<Style>> Styles() => Load("styles.json", Ctx.ListStyle);
    public Task<List<HunterArt>> Arts() => Load("arts.json", Ctx.ListHunterArt);
    public Task<WeaponIndex> WeaponIndex() => Load("weapons.json", Ctx.WeaponIndex);
    public Task<WeaponClass> WeaponClass(string id) => Load($"weapons/{id}.json", Ctx.WeaponClass);
    public Task<HornSongs> HornSongs() => Load("horn-songs.json", Ctx.HornSongs);
    public Task<WeaponInfo> WeaponInfo() => Load("weapon-info.json", Ctx.WeaponInfo);
    public Task<List<ArmorSet>> Armor() => Load("armor.json", Ctx.ListArmorSet);
    public Task<List<Decoration>> Decorations() => Load("decorations.json", Ctx.ListDecoration);
    public Task<MonsterData> Monsters() => Load("monsters.json", Ctx.MonsterData);
    public Task<Dictionary<string, MonsterEquipment>> Equipment() => Load("equipment.json", Ctx.DictionaryStringMonsterEquipment);
    public Task<List<Quest>> Quests() => Load("quests.json", Ctx.ListQuest);
    public Task<List<GatherMap>> Gathering() => Load("gathering.json", Ctx.ListGatherMap);
    public Task<VeggieElder> VeggieElder() => Load("veggie-elder.json", Ctx.VeggieElder);
    public Task<Ranch> Ranch() => Load("ranch.json", Ctx.Ranch);
    public Task<List<LocaleAreas>> MapAreas() => Load("map-areas.json", Ctx.ListLocaleAreas);
    public Task<Dictionary<string, List<ItemSource>>> Sources() => Load("sources.json", Ctx.DictionaryStringListItemSource);
    public Task<Dictionary<string, ItemUseData>> ItemUses() => Load("item-uses.json", Ctx.DictionaryStringItemUseData);
    public Task<List<Combo>> Combos() => Load("combos.json", Ctx.ListCombo);
    public Task<Canteen> Canteen() => Load("canteen.json", Ctx.Canteen);
    public Task<List<Item>> Items() => Load("items.json", Ctx.ListItem);
    public Task<Palico> Palico() => Load("palico.json", Ctx.Palico);
    public Task<List<Award>> Awards() => Load("awards.json", Ctx.ListAward);
    public Task<List<PetCostume>> PetCostumes() => Load("pet-costumes.json", Ctx.ListPetCostume);
    public Task<ItemIconMap> ItemIcons() => Load("item-icons.json", Ctx.ItemIconMap);
    public Task<EquipIconMap> EquipIcons() => Load("equip-icons.json", Ctx.EquipIconMap);
    public Task<Dictionary<string, string>> MonsterIcons() => Load("monster-icons.json", Ctx.DictionaryStringString);

    private IReadOnlyDictionary<string, int>? _itemIds;

    /// <summary>Each item's id by its name, to link an item that is only named.</summary>
    public async Task<IReadOnlyDictionary<string, int>> ItemIds() =>
        _itemIds ??= (await Items()).ToDictionary(i => i.Name, i => i.Id);

    private async Task<T> Load<T>(string file, JsonTypeInfo<T> type) where T : class
    {
        var task = _cache.GetOrAdd(file, async f => await Fetch($"data/{f}", type));
        try
        {
            return (T)await task;
        }
        catch
        {
            _cache.TryRemove(file, out _);   // let a later visit retry a failed download
            throw;
        }
    }

    // GitHub Pages lets a browser reuse a file for ten minutes, which after an update would pair the new app with old data.
    // NoCache asks the server first; an unchanged file is not downloaded again.
    private async Task<object> Fetch<T>(string path, JsonTypeInfo<T> type) where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.SetBrowserRequestCache(BrowserRequestCache.NoCache);
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync(type) ?? throw new InvalidDataException($"{path} is empty.");
    }
}
