using MhguLookup.Core.Lists;
using MhguLookup.Core.Models;
using MhguLookup.Core.Theme;

namespace MhguLookup.Core.Tests;

/// <summary>Every data file the app ships reads into its model, including the positional rows and tagged unions.</summary>
public class AllDataTests
{
    private static LookupJsonContext Ctx => LookupJsonContext.Default;

    private static (WeaponClass Class, WeaponFilterOptions Options) Filterable(string id)
    {
        var cls = DataFiles.Load($"weapons/{id}.json", Ctx.WeaponClass);
        return (cls, WeaponFilterOptions.For(cls, DataFiles.Load("weapon-info.json", Ctx.WeaponInfo).Ammo.Select(a => a.Name).ToList()));
    }

    private static List<Weapon> Filtered(string id, Action<WeaponFilter> set)
    {
        var (cls, options) = Filterable(id);
        var filter = new WeaponFilter();
        set(filter);
        var sharpness = DataFiles.Load("weapons.json", Ctx.WeaponIndex).Sharpness;
        var active = filter.For(options);
        return cls.Weapons.Where(w => active.Matches(w, options, sharpness)).ToList();
    }

    [Fact]
    public void Weapon_filter_offers_everything_the_weapons_have()
    {
        foreach (var file in DataFiles.WeaponClassFiles())
        {
            var (cls, o) = Filterable(Path.GetFileNameWithoutExtension(file));
            Assert.Equal(cls.Id is "w04" or "w06", o.Elements.Count == 0);
            Assert.Equal(cls.Id is not ("w04" or "w06" or "w10"), o.Sharpness);
            Assert.Equal(cls.Id == "w12", o.FirstNotes.Count > 0);
            Assert.Equal(cls.Id == "w09", o.Shelling.Count > 0);
            Assert.Equal(cls.Id == "w10", o.Shots.Count > 0);
            foreach (var gun in cls.Weapons.SelectMany(w => w.Levels).Select(l => l.Gun).OfType<GunStats>())
            {
                Assert.All(gun.Ammo, a => Assert.Contains(o.Ammo, g => !g.Internal && g.Names.Contains(WeaponFilterOptions.WithoutLevel(a.Name))));
                Assert.All(gun.Internal, a => Assert.Contains(o.Ammo, g => g.Internal && g.Names.Contains(WeaponFilterOptions.WithoutLevel(a.Ammo))));
            }
        }
        Assert.Equal(["White", "Purple"], Filterable("w12").Options.FirstNotes);
        Assert.Equal(["Blue", "Sky Blue", "Yellow", "Red", "Green", "Orange"], Filterable("w12").Options.OtherNotes);
        Assert.Equal(["Rapid", "Pierce", "Spread", "Heavy"], Filterable("w10").Options.Shots);
        Assert.Equal(8, Filterable("w10").Options.Coatings.Count);
    }

    [Fact]
    public void Weapon_filter_judges_a_weapon_by_its_top_level()
    {
        Assert.Equal(136, Filtered("w00", _ => { }).Count);
        Assert.Equal(59, Filtered("w00", f => f.Elements.Add("Raw")).Count);
        Assert.Equal(59 + 9, Filtered("w00", f => f.Elements.UnionWith(["Raw", "Fire"])).Count);
        Assert.Equal(19, Filtered("w00", f => f.DefenseBonus = true).Count);
        Assert.Equal(20, Filtered("w00", f => f.MinSlots = 3).Count);
        Assert.All(Filtered("w00", f => { f.MinAttack = 350; f.Affinity = AffinityFilter.Negative; }), w => Assert.True(w.Levels[^1] is { Raw: >= 350, Aff: < 0 }));
        Assert.Contains(Filtered("w00", f => f.Name = "aged great"), w => w.Name == "Worn Great Sword");      // its last form's name
        Assert.Equal(11 + 8 + 7, Filtered("w09", f => f.MinShellLevel = 5).Count);
        Assert.Equal(7, Filtered("w09", f => { f.Shelling = "Wide"; f.MinShellLevel = 5; }).Count);
        Assert.Equal(14, Filtered("w12", f => f.Notes[0] = "White").Count);
        Assert.Equal(16, Filtered("w10", f => f.Coatings.Add("Blast Coating")).Count);

        // A gauge that reaches a colour reaches those below it.
        var reaching = Enumerable.Range(2, 5).Select(c => Filtered("w00", f => f.MinSharpness = c).Count).ToList();
        Assert.Equal(reaching.OrderDescending(), reaching);
        Assert.True(reaching[^1] is > 0 and < 136);
    }

    [Fact]
    public void Weapon_filter_matches_bow_shots_and_gun_ammo()
    {
        Assert.All(Filtered("w10", f => { f.Shots["Heavy"] = 4; f.Shots["Rapid"] = 2; }), w =>
        {
            var shots = w.Levels[^1].Bow!.Shots;
            Assert.Contains(shots, s => s is "Heavy Lv4" or "Heavy Lv5");
            Assert.Contains(shots, s => s.StartsWith("Rapid") && s != "Rapid Lv1");
        });
        var third = Filtered("w10", f => { f.Shots["Heavy"] = 5; f.Shots["Pierce"] = 5; f.ChargeLevel = 3; });
        Assert.NotEmpty(third);
        Assert.All(third, w => Assert.True(w.Levels[^1].Bow!.Shots[2] is "Heavy Lv5" or "Pierce Lv5"));

        // Any of a group, and every group: loaded ammo and internal ammo are separate.
        var guns = Filtered("w06", f => f.Ammo.UnionWith([("Element Ammo", "Flaming S"), ("Element Ammo", "Water S"), ("Internal Ammo", "Slicing S")]));
        Assert.NotEmpty(guns);
        Assert.All(guns, w =>
        {
            Assert.Contains(w.Levels[^1].Gun!.Ammo, a => a.Name.StartsWith("Flaming S") || a.Name.StartsWith("Water S"));
            Assert.Contains(w.Levels[^1].Gun!.Internal, a => a.Ammo.StartsWith("Slicing S"));
        });
    }

    [Fact]
    public void Weapon_filter_drops_what_another_class_was_filtered_by()
    {
        var filter = new WeaponFilter { Shelling = "Wide", MinSharpness = 6 };
        filter.Coatings.Add("Power Coating");
        filter.Notes[0] = "White";
        filter.Shots["Rapid"] = 3;
        filter.Ammo.Add(("Raw Ammo", "Normal S"));
        Assert.True(filter.IsActive);
        Assert.Equal(6, filter.For(Filterable("w00").Options).MinSharpness);
        filter.MinSharpness = 0;
        Assert.False(filter.For(Filterable("w00").Options).IsActive);
        Assert.True(filter.IsActive);      // still set for the next class
    }

    [Fact]
    public void Weapons_every_class_reads_and_its_tree_links_resolve()
    {
        var index = DataFiles.Load("weapons.json", Ctx.WeaponIndex);
        Assert.Equal(14, index.Classes.Count);
        Assert.All(index.Sharpness, row => Assert.Equal(7, row.Length));

        foreach (var file in DataFiles.WeaponClassFiles())
        {
            var cls = DataFiles.Load(file, Ctx.WeaponClass);
            var rows = cls.Weapons.Select(w => w.Row).ToHashSet();
            Assert.Equal(index.Classes.Single(c => c.Id == cls.Id).Count, cls.Weapons.Count);
            Assert.All(cls.Weapons, w =>
            {
                Assert.NotEmpty(w.Levels);
                Assert.All(w.Into, t => Assert.Contains(t.Row, rows));
                if (w.From is { } from) Assert.Contains(from.Row, rows);
                Assert.All(w.Levels.Where(l => l.Sharp is not null), l => Assert.InRange(l.SharpRow, 0, index.Sharpness.Count - 1));
            });
        }
    }

    [Fact]
    public void Weapon_info_covers_every_rating_shot_shell_and_ammo_a_weapon_has()
    {
        var info = DataFiles.Load("weapon-info.json", Ctx.WeaponInfo);
        Assert.Equal(7, info.Sharpness.Count);
        Assert.Equal([12, 4, 3, 2], info.Bow.Single(t => t.Name == "Rapid").Levels[3]);
        Assert.Equal([10, 4], info.Shells.Single(t => t.Name == "Normal").Levels[0]);
        Assert.Equal([30, 10], info.WyvernsFire.Long[0]);

        var shots = info.Bow.SelectMany(t => t.Levels.Select((_, i) => $"{t.Name} Lv{i + 1}")).ToHashSet();
        var ammo = info.Ammo.SelectMany(a => a.Levels.Select(l => l.Lv is { } lv ? $"{a.Name} Lv{lv}" : a.Name)).ToHashSet();
        foreach (var w in DataFiles.WeaponClassFiles().SelectMany(f => DataFiles.Load(f, Ctx.WeaponClass).Weapons))
        {
            if (w.Shelling is not null) Assert.Contains(w.Shelling, info.Shells.Select(t => t.Name));
            foreach (var l in w.Levels)
            {
                if (l.ShellLv is { } lv) Assert.InRange(lv, 1, info.WyvernsFire.Levels.Count);
                Assert.All(l.Bow?.Shots ?? [], s => Assert.Contains(s, shots));
                if (l.Gun is not { } gun) continue;
                Assert.Contains(gun.Recoil, info.Recoil.Select(r => r.Name));
                Assert.Contains(gun.Reload, info.Reload.Select(r => r.Name));
                Assert.All(gun.Ammo.Select(a => a.Name).Concat(gun.Internal.Select(a => a.Ammo)), a => Assert.Contains(a, ammo));
            }
        }
    }

    [Theory]
    [InlineData("Flaming S", 0, "Fire — ATP × 0.45")]
    [InlineData("Crag S", 0, "Fire 30 · Stun 25 · Exhaust 10 · Dmg 25")]
    [InlineData("Clust S", 2, "Fire 2 · Dmg 25×5")]
    [InlineData("Poison S", 1, "Poison 50")]
    [InlineData("Normal S", 0, "")]
    public void Ammo_effects_read_as_in_the_MHFU_LookUp(string name, int level, string expected)
    {
        var info = DataFiles.Load("weapon-info.json", Ctx.WeaponInfo);
        Assert.Equal(expected, info.Ammo.Single(a => a.Name == name).Levels[level].EffectText);
    }

    [Fact]
    public void Awards_read_and_their_links_resolve()
    {
        var awards = DataFiles.Load("awards.json", Ctx.ListAward);
        Assert.Equal(Enumerable.Range(0, 132), awards.Select(a => a.Id));

        var quests = DataFiles.Load("quests.json", Ctx.ListQuest).ToDictionary(q => q.Id, q => q.Title);
        var pages = DataFiles.Load("monsters.json", Ctx.MonsterData).Monsters.Select(m => $"monsters/{m.Id}")
            .Concat(DataFiles.Load("gathering.json", Ctx.ListGatherMap).Select(m => $"gathering/{m.Map}"))
            .Concat(Grouping.ArtGroups(DataFiles.Load("arts.json", Ctx.ListHunterArt)).Select(g => $"arts/{g.Key}"))
            .Concat(awards.Select(a => $"awards/{a.Id}"))
            .Concat(["canteen", "combos", "petcostumes"]).ToHashSet();
        var icons = Path.Combine(DataFiles.Folder, "..", "icons", "award");
        Assert.All(awards, a =>
        {
            Assert.NotEmpty(a.Name);
            Assert.NotEmpty(a.Category);
            Assert.NotEmpty(a.How);
            Assert.True(File.Exists(Path.Combine(icons, $"{a.Id}.png")), a.Name);
            Assert.All(a.How, h => Assert.True(h.Text is not null || h.Quest is not null, a.Name));
            Assert.All(a.How.Concat(a.Monsters ?? []).Where(h => h.To is not null), h => Assert.Contains(h.To!, pages));
            Assert.All(a.How.Where(h => h.Quest is not null), h => Assert.Equal(quests[h.Quest!.Value], h.Title));
            Assert.All(a.Quests ?? [], q => Assert.Equal(quests[q.Quest], q.Title));
        });
    }

    [Fact]
    public void Pet_costumes_read_and_their_links_resolve()
    {
        var costumes = DataFiles.Load("pet-costumes.json", Ctx.ListPetCostume);
        Assert.Equal(Enumerable.Range(0, 40), costumes.Select(c => c.Id));
        Assert.Equal(6, costumes.Count(c => c.Pet == "Moofy"));

        var quests = DataFiles.Load("quests.json", Ctx.ListQuest).ToDictionary(q => q.Id, q => q.Title);
        var pages = DataFiles.Load("items.json", Ctx.ListItem).Select(i => $"items/{i.Id}").Append("canteen").ToHashSet();
        var parts = costumes.SelectMany(c => c.How).ToList();
        Assert.All(parts, h => Assert.True(h.Text is not null || h.Quest is not null));
        Assert.All(parts.Where(h => h.To is not null), h => Assert.Contains(h.To!, pages));
        Assert.All(parts.Where(h => h.Quest is not null), h => Assert.Equal(quests[h.Quest!.Value], h.Title));
        Assert.Equal("Clear Hunt-a-thon: Gendrome, then talk to the Caravaneer.", costumes.Single(c => c.Name == "Mejor Hamigo").SearchText);
    }

    [Fact]
    public void Item_uses_read_and_name_real_items_and_quests()
    {
        var uses = DataFiles.Load("item-uses.json", Ctx.DictionaryStringItemUseData);
        var items = DataFiles.Load("items.json", Ctx.ListItem).ToDictionary(i => i.Id.ToString(), i => i.Name);
        var quests = DataFiles.Load("quests.json", Ctx.ListQuest).ToDictionary(q => q.Id, q => q.Title);
        var ingredients = DataFiles.Load("canteen.json", Ctx.Canteen).Ingredients;
        Assert.All(uses, u =>
        {
            Assert.Contains(u.Key, items.Keys);
            Assert.All(u.Value.Quests ?? [], q => Assert.Equal(quests[q.Quest], q.Title));
            Assert.All(u.Value.Requests ?? [], r => Assert.Equal(r.IngredientName, r.Ingredient is { } i ? ingredients[i] : null));
        });

        // Every Material Type a cost asks for has an item that pays it, and every material has a Value.
        var all = DataFiles.Load("items.json", Ctx.ListItem);
        Assert.All(all, i => Assert.Equal(i.Types is null, i.Value is null));
        var kinds = all.SelectMany(i => i.Types ?? []).ToHashSet();
        var costs = DataFiles.Load("armor.json", Ctx.ListArmorSet).SelectMany(s => s.Upgrades.Concat(s.Pieces.Select(p => p.Create ?? [])))
            .SelectMany(m => m).Where(m => m.IsPoints);
        Assert.All(costs, m => Assert.Contains(m.Name, kinds));

        var palico = DataFiles.Load("palico.json", Ctx.Palico);
        Assert.Equal(["F Korok Branch"], palico.Weapons.Where(w => w.Materials.Any(m => m.Name == "Zelda Ticket P")).Select(w => w.Name));
    }

    [Fact]
    public void Items_come_section_by_section_and_part_by_part()
    {
        var items = DataFiles.Load("items.json", Ctx.ListItem);
        Assert.Equal(["General", "Ammo and Coatings", "Kinsect Care", "Alchemy", "Fishing Supplies", "Plants and Shrooms", "Ores and Stones",
            "Fish", "Insects", "Bones", "General Monster Materials", "General Hyper Materials", "Monster Specific Materials",
            "Special Crafting Mats", "Tickets", "Account Items", "Coins", "Scraps", "Pilfer Items"], items.Select(i => i.Section).Distinct());

        // Each heading shows once: no section or part is split in two.
        var entries = items.Select(i => new ListEntry(i.Id.ToString(), i.Name, Group: i.Section, Part: i.Part)).ToList();
        var headings = ListView.Rows(entries).Where(r => r.Heading is not null).Select(r => (r.Entry.Group, r.IsPart ? r.Heading : null)).ToList();
        Assert.Equal(headings.Count, headings.Distinct().Count());

        (string, string?) Under(string name) => items.Where(i => i.Name == name).Select(i => (i.Section, i.Part)).Single();
        Assert.Equal(("Ammo and Coatings", "Ammo"), Under("Huskberry"));
        Assert.Equal(("Ammo and Coatings", "Ammo"), Under("Scatternut"));
        Assert.Equal(("General", "Supply Items"), Under("Map"));
        Assert.Equal(("Plants and Shrooms", "Herbs"), Under("Felvine"));
        Assert.Equal(("General", null), Under("Fusion Material - Head"));
        Assert.Equal(("Monster Specific Materials", "Redhelm Arzuros"), Under("Redhelm Pelt"));
        Assert.Equal(("Monster Specific Materials", "Seltas"), Under("Seltas Carapace"));
        Assert.Equal(("Special Crafting Mats", "Event Items"), Under("Zelda Ticket"));
    }

    [Fact]
    public void Weapon_costs_have_their_zenny()
    {
        var weapons = DataFiles.WeaponClassFiles().ToDictionary(f => f, f => DataFiles.Load(f, Ctx.WeaponClass).Weapons);
        foreach (var w in weapons.Values.SelectMany(c => c))
        {
            Assert.All(w.Create ?? [], c => Assert.True(c.Zenny > 0, w.Name));
            Assert.All(w.Levels.Where(l => l.Lv > 1 || w.From is not null), l => Assert.True(l.Zenny > 0, w.Name));
        }

        Weapon Find(string name) => weapons.Values.SelectMany(c => c).Single(w => w.Name == name);
        // Base price 12,000: 1.5 times that to forge, the price itself to upgrade into it, twice the level's to forge it later.
        var carapace = Find("Carapace Sword");
        Assert.Equal([18000, 72000], carapace.Create!.Select(c => c.Zenny));
        Assert.Equal([12000, 24000, 36000, 51600, 67200, 82800], carapace.Levels.Select(l => l.Zenny!.Value));
        // Base price 850, with the raised rate from level 6 and the last three levels at three times the price.
        Assert.Equal([1700, 2550, 3400, 4250, 12750, 13600, 14450, 17000, 19550, 22100],
            Find("Petrified Blade").Levels.Skip(1).Select(l => l.Zenny!.Value));
    }

    [Fact]
    public void Gun_and_bow_rows_read_positionally()
    {
        var lbg = DataFiles.Load("weapons/w06.json", Ctx.WeaponClass);
        var gun = lbg.Weapons.SelectMany(w => w.Levels).First(l => l.Gun?.Rapid is { Count: > 0 }).Gun!;
        Assert.NotEmpty(gun.Ammo);
        Assert.All(gun.Rapid!, r => Assert.InRange(r.Shots, 1, 9));

        var bow = DataFiles.Load("weapons/w10.json", Ctx.WeaponClass);
        Assert.Contains(bow.Weapons.SelectMany(w => w.Levels), l => l.Bow is { Shots.Count: > 0 });
    }

    [Fact]
    public void Material_point_costs_are_told_apart_from_item_costs()
    {
        var armor = DataFiles.Load("armor.json", Ctx.ListArmorSet);
        var upgrades = armor.SelectMany(a => a.Upgrades).SelectMany(u => u).ToList();
        Assert.Contains(upgrades, m => m.IsPoints);
        Assert.Contains(upgrades, m => !m.IsPoints);
        Assert.Equal(1250, armor.Count);
    }

    [Fact]
    public void Hunter_art_unlocks_read_every_kind()
    {
        var arts = DataFiles.Load("arts.json", Ctx.ListHunterArt);
        var kinds = arts.SelectMany(a => a.Unlock).Select(u => u.GetType()).ToHashSet();
        Assert.Contains(typeof(StartUnlock), kinds);
        Assert.Contains(typeof(QuestUnlock), kinds);
        Assert.Contains(typeof(HuntUnlock), kinds);
        Assert.All(arts.SelectMany(a => a.Unlock).OfType<QuestUnlock>(), q => Assert.NotEmpty(q.Title));
    }

    [Fact]
    public void Canteen_unlocks_dishes_and_menus_read()
    {
        var c = DataFiles.Load("canteen.json", Ctx.Canteen);
        Assert.Equal(c.Ingredients.Count, c.Unlocks.Count);
        Assert.All(c.Dishes, d => Assert.True(c.Menus.ContainsKey(d.Menu.ToString())));
        Assert.All(c.Menus.Values.SelectMany(m => m), s => Assert.NotEmpty(s.Name));
        Assert.Contains(c.Unlocks.SelectMany(u => u), u => u is RequestIngredient { Items.Count: > 0 });
    }

    [Fact]
    public void Monsters_hit_zones_and_rewards_read()
    {
        var m = DataFiles.Load("monsters.json", Ctx.MonsterData);
        var rathian = m.Monsters.Single(x => x.Id == "em001_00");
        Assert.Equal("Rathian", rathian.Name);
        Assert.Equal(90, rathian.Hz!.Zones[0].Row["cut"]);
        Assert.NotEmpty(rathian.Rewards!["Low Rank"].Carve![0].Rows);
        Assert.Contains(rathian.Quests, q => q.Name == "G");
    }

    [Fact]
    public void Monsters_enrage_ailments_and_traps_read()
    {
        var all = DataFiles.Load("monsters.json", Ctx.MonsterData).Monsters;
        var m = all.ToDictionary(x => x.Id);
        Assert.All(all, x => Assert.Equal(x.Small, x.Ailments is null));
        Assert.Equal(new Rage(1.26, 1.1), m["em002_00"].Rage);
        Assert.Null(m["em007_04"].Rage);                                           // Bloodbath Diablos's own table changes nothing
        Assert.Contains(new Ailment("Poison", 180, 100, 580, 60, 150, (5, 10)), m["em002_00"].Ailments!);
        Assert.Contains(new Ailment("Blast", 70, 30, 670, null, 100, null), m["em002_00"].Ailments!);
        Assert.Equal([new Trap("Pitfall Trap", new(12, 12, 25)), new Trap("Shock Trap", new(8, 8, 15))], m["em002_00"].Traps!);
        Assert.All(m["em013_00"].Traps!, t => Assert.Null(t.Seconds));             // Fatalis has times but is immune
        Assert.Equal("Pitfall Trap", Assert.Single(m["em057_00"].Traps!).Item);    // Zinogre's shock trap has not been read
    }

    [Fact]
    public void Armor_skills_add_up_as_the_game_adds_them()
    {
        var sets = DataFiles.Load("armor.json", Ctx.ListArmorSet);
        var data = DataFiles.Load("skills.json", Ctx.SkillData);
        var (trees, skills) = (data.Trees.ToDictionary(t => t.Name), data.Skills.ToDictionary(k => k.Id));
        // Every skill on armor has a tree but Torso Up, which two of Black Belt X's pieces have: its chest counts three times.
        Assert.All(sets.SelectMany(s => s.Pieces).SelectMany(p => p.Skills), k => Assert.True(k.Name == "Torso Up" || trees.ContainsKey(k.Name)));
        var belt = ArmorSets.SkillRows(sets.Single(s => s is { Name: "Black Belt X", Class: "Blademaster" }));
        Assert.Equal((17, 14), (belt.Single(r => r.Name == "Gloves Off").Total, belt.Single(r => r.Name == "Critical Up").Total));
        Assert.Equal([null, 12, null, 2, null], belt.Single(r => r.Name == "Critical Up").Points);

        var mosswine = ArmorSets.Activated(sets.Single(s => s.Name == "Mosswine"), trees, skills);
        Assert.Equal(skills[trees["Gluttony"].Ladder.Last(s => s.Points <= 16).Skill].Name, mosswine.Single().Name);
        Assert.Contains(sets, s => ArmorSets.Activated(s, trees, skills).Any(a => a.Bad));
    }

    [Fact]
    public void Skill_trees_have_Athenas_labels()
    {
        var data = DataFiles.Load("skills.json", Ctx.SkillData);
        Assert.Equal(["Offensive", "Defensive", "Blademaster", "Bow/Gunner", "Farming", "Resistance"], data.Labels);
        Assert.Equal([58, 44, 22, 35, 19, 41], data.Labels.Select(l => data.Trees.Count(t => t.Labels.Contains(l))));
        Assert.Equal(28, data.Trees.Count(t => t.Labels.Count == 0));
        Assert.Equal(["Defensive", "Resistance"], data.Trees.Single(t => t.Name == "Hearing").Labels);
    }

    [Fact]
    public void Every_decoration_can_be_named_by_its_skill()
    {
        var decos = DataFiles.Load("decorations.json", Ctx.ListDecoration);
        Assert.All(decos, d => Assert.Single(d.Skills, s => s.Qty > 0));
        Assert.All(decos, d => Assert.EndsWith($"Jwl {d.Slots}", d.Name));        // the game's own way to end them
        Assert.Equal("Poison Jwl 1", decos.Single(d => d.Name == "Antidote Jwl 1").SkillName);
    }

    [Fact]
    public void The_Veggie_Elder_is_on_the_maps_with_his_trades()
    {
        var elder = DataFiles.Load("veggie-elder.json", Ctx.VeggieElder);
        var items = DataFiles.Load("items.json", Ctx.ListItem).ToDictionary(i => i.Id, i => i.Name);
        var areas = DataFiles.Load("map-areas.json", Ctx.ListLocaleAreas).ToDictionary(l => l.Map, l => l.Areas);
        Assert.Equal(15, elder.Maps.Count);
        Assert.All(elder.Trades.Concat(elder.Maps.SelectMany(m => m.Trades)), t => Assert.Equal(1, t.Qty));     // so the tab shows none
        Assert.All(elder.Maps, m =>
        {
            Assert.Equal(6, m.Trades.Count);
            Assert.Equal(100, m.Gifts.Sum(g => g.Percent));
            Assert.All(m.Gifts, g => Assert.Contains(g.Item, items.Keys));
            Assert.All(m.Spots, s => Assert.NotNull(areas[m.Map].Single(a => a.Area == s.Area).Shape));
            Assert.All(m.Spots, s => Assert.NotNull(s.At.WholeX));
        });
        // V. Hills and A. Ridge: somewhere else at night
        Assert.Equal([2, 3], elder.Maps.Where(m => m.Places.Count > 1).Select(m => m.Map));

        var rows = ElderTrades.Rows(elder.Trades, items);
        Assert.Equal("Psychoserum", items[rows.Single(r => r.Name == "Redhelm Hunter I-XV").Item]);
        Assert.Equal("Voucher", items[rows.Single(r => r.Name == "Pub Ticket").Item]);
        Assert.Single(rows, r => r.Name == "Commendation");             // not one series with Commendation XX
        Assert.Single(rows, r => r.Name == "Commendation XX");
        Assert.Equal(7 + 12, rows.Count(r => r.Name.Contains('-') && r.Name.Contains(" I-")));     // Hyper Hunter and the 18 Deviants
    }

    [Fact]
    public void The_Palico_Ranch_is_complete()
    {
        var ranch = DataFiles.Load("ranch.json", Ctx.Ranch);
        var items = DataFiles.Load("items.json", Ctx.ListItem).ToDictionary(i => i.Id, i => i.Name);
        var monsters = DataFiles.Load("monsters.json", Ctx.MonsterData).Monsters.Select(m => m.Id).ToHashSet();
        var biases = DataFiles.Load("palico.json", Ctx.Palico).Biases.Select(b => b.Name);
        var h = ranch.Hunters;
        Assert.Equal(biases.Order(), h.Colors.Select(c => c.Bias).Order());                 // each Support Bias has one color
        Assert.Equal(6, h.Locales.Count);
        foreach (var r in h.Locales.SelectMany(l => l.Ranks))
        {
            Assert.NotEmpty(r.Opens);
            Assert.Contains(r.Secret, items.Keys);
            Assert.All(r.Circles, c => Assert.Contains(c.Kind, h.Colors[c.Color].Kinds));
            Assert.All(r.Circles.SelectMany(c => c.Items).Concat(r.Each.SelectMany(e => e)), i => Assert.Contains(i.Item, items.Keys));
            Assert.All(r.Each, e => Assert.Equal((100, 100), (e.Sum(i => i.Percent), e.Sum(i => i.RarePercent))));
            Assert.All(r.Targets, t => Assert.Contains(t.Monster, monsters));
            Assert.All(r.Targets, t => Assert.InRange(t.Items.Sum(i => i.Percent), 99, 101));     // rounded
        }
        var t = ranch.Trader;
        Assert.Equal([20, 7, 17, 9], t.Contacts.Select(c => c.Orders.Count));
        Assert.Equal(3, t.Carts.Count);
        Assert.Equal(1000, t.Special.Single(s => items[s.Item] == "Kokoto Ticket").Points);
        Assert.All(ranch.Dojo.Exp, e => Assert.Equal(1 + ranch.Dojo.Training.Count, e.Count));
    }

    [Fact]
    public void Combinations_say_how_many_they_make()
    {
        var combos = DataFiles.Load("combos.json", Ctx.ListCombo);
        Assert.Equal(183, combos.Count);
        Assert.All(combos, c => Assert.InRange(c.Qty[0], 1, c.Qty[1]));
        string Amount(string result) => combos.First(c => c.Result == result).Amount;
        Assert.Equal(("1", "2-4", "5", "28-30"), (Amount("Potion"), Amount("Normal S Lv2"), Amount("Iron Ore"), Amount("Alchemy Bullet")));
    }

    [Fact]
    public void Armor_sets_switch_to_their_other_versions()
    {
        var sets = DataFiles.Load("armor.json", Ctx.ListArmorSet);
        string? Version(string name, string cls, string gender, string toCls, string toGender) =>
            ArmorSets.Version(sets, sets.Single(s => s.Name == name && s.Class == cls && s.Gender == gender), toCls, toGender)?.Name;
        Assert.Equal("Chaos", Version("Chaoshroom", "Blademaster", "Both", "Gunner", "Female"));
        Assert.Equal("Storge", Version("Arc", "Blademaster", "Male", "Gunner", "Female"));
        Assert.Equal("Gammoth", Version("Gammoth", "Gunner", "Female", "Blademaster", "Male"));
        Assert.Equal("Mosswine", Version("Mosswine", "Both", "Both", "Gunner", "Female"));
        Assert.Null(Version("Guild Bard", "Blademaster", "Male", "Blademaster", "Female"));

        // Switching there and back returns to the same set, and a class version always exists.
        Assert.All(sets, s =>
        {
            var (cls, gender) = (s.Class == "Gunner" ? "Blademaster" : "Gunner", s.Gender == "Male" ? "Female" : "Male");
            var other = ArmorSets.Version(sets, s, cls, s.Gender);
            Assert.NotNull(other);
            Assert.True(ArmorSets.Fits(other, cls, s.Gender == "Both" ? "Male" : s.Gender) && Math.Abs(other.Sort - s.Sort) <= 2);
            Assert.Same(s, ArmorSets.Version(sets, other, s.Class, s.Gender));
            if (ArmorSets.Version(sets, s, s.Class, gender) is { } pair) Assert.Same(s, ArmorSets.Version(sets, pair, s.Class, s.Gender));
        });
    }

    [Fact]
    public void Songs_say_how_long_they_last()
    {
        var songs = DataFiles.Load("horn-songs.json", Ctx.HornSongs).Songs.GroupBy(s => s.Name).ToDictionary(g => g.Key, g => g.First());
        (string?, string?, string?) Of(string name) => (songs[name].Duration, songs[name].EncoreDuration, songs[name].MaestroDuration);
        Assert.Equal(("3'", "+1'30\"", "4', +2'"), Of("Self-Improvement"));
        Assert.Equal(("45\"", "+45\"", "1', +1'"), Of("Negate Knockback"));
        Assert.Equal(("+30\"", "+30\"", "+40\", +40\""), Of("Finale"));             // extends the others
        Assert.Equal((null, null, null), Of("Sonic Waves"));                         // works at once
        Assert.Equal(("2'", "+1'30\"", "2'30\", +2'"), Of("Att. & Def. Boost (S)"));
        Assert.Equal(("3'", "+3' / +2'", "3'30\" / 4', +3'30\" / +3'"), Of("Hearing (S) + Wind Res."));   // two effects
        Assert.DoesNotContain(songs.Values, s => s.Effect.StartsWith("Test"));
    }

    [Fact]
    public void Every_guns_ammo_and_ratings_have_a_place()
    {
        foreach (var file in new[] { "weapons/w04.json", "weapons/w06.json" })
        foreach (var gun in DataFiles.Load(file, Ctx.WeaponClass).Weapons.SelectMany(w => w.Levels).Select(l => l.Gun!))
        {
            var shown = AmmoTable.Groups(gun.Ammo).SelectMany(g => g.Rows).SelectMany(r => r.Cells).Count(c => int.TryParse(c, out _));
            Assert.Equal(gun.Ammo.Count, shown);
            Assert.NotNull(GameColors.RecoilColor(gun.Recoil));
            Assert.NotNull(GameColors.ReloadColor(gun.Reload));
        }
    }

    [Fact]
    public void Ammo_is_listed_by_level_and_group()
    {
        var groups = AmmoTable.Groups([new("Normal S Lv1", 7), new("Normal S Lv3", 11), new("Para S Lv1", 3), new("Paint S", 2)]);
        Assert.Equal(["Main Ammo", "Status", "Misc"], groups.Select(g => g.Title));
        Assert.Equal(["7", "—", "11"], groups[0].Rows.Single().Cells);
        Assert.Equal(["3", "—", ""], groups[1].Rows.Single().Cells);
        Assert.Equal(["2", "", ""], groups[2].Rows.Single().Cells);
    }

    [Fact]
    public void Every_weapon_material_links_to_an_item()
    {
        var items = DataFiles.Load("items.json", Ctx.ListItem).ToDictionary(i => i.Name, i => i.Id);   // names are unique
        var index = DataFiles.Load("weapons.json", Ctx.WeaponIndex);
        var mats = index.Classes.SelectMany(c => DataFiles.Load($"weapons/{c.Id}.json", Ctx.WeaponClass).Weapons)
            .SelectMany(w => w.Levels.SelectMany(l => l.Cost ?? []).Concat((w.Create ?? []).SelectMany(c => c.Mats)));
        Assert.All(mats.Where(m => !m.IsPoints).Select(m => m.Name).Distinct(), n => Assert.Contains(n, items));
    }

    [Fact]
    public void Each_quests_monster_sizes_are_a_range()
    {
        var stats = DataFiles.Load("quests.json", Ctx.ListQuest).SelectMany(q => q.Monsters).Select(m => m.Stats).OfType<QuestStats>().ToList();
        Assert.NotEmpty(stats);
        Assert.All(stats, s => Assert.True(s.Size is [var min, var max] && min > 0 && min <= max));
    }

    [Fact]
    public void A_monsters_drops_are_listed_a_level_at_a_time()
    {
        var all = DataFiles.Load("monsters.json", Ctx.MonsterData).Monsters;
        var m = all.ToDictionary(x => x.Id);
        IReadOnlyList<DropLevel> Of(string id) => MonsterDrops.Levels(m[id].Rewards);

        Assert.Equal(["Low Rank", "High Rank", "G Rank"], Of("em002_00").Select(l => l.Title));
        var rathalos = Of("em002_00")[1].Sections;
        Assert.Equal(["Carve", "Tail Carve", "Shiny Drop", "Capture", "Break"], rathalos.Select(s => s.Title));
        Assert.Equal(["Head", "Left Wing / Right Wing", "Back / Belly"], rathalos[^1].Parts.Select(p => p.Name));

        // A Deviant goes by Special Permit levels; its Low Rank carve, which no quest reaches, is left out.
        Assert.Equal(["I–IV", "V–VIII", "IX–X", "G1–G2", "G3–G5", "EX"], Of("em002_04").Select(l => l.Title));
        Assert.Equal(["I–III", "IV–V", "VI–VIII", "IX–X", "G1–G2", "G3–G5", "EX"],
            MonsterDrops.Levels(all.Single(x => x.Name == "Dreadqueen Rathian").Rewards).Select(l => l.Title));
        Assert.All(Of("em002_04"), l => Assert.Equal(5, l.Sections.Count));

        // Its three Gather lists have no levels to tell them apart, so they are left out.
        var thunderlord = MonsterDrops.Levels(all.Single(x => x.Name == "Thunderlord Zinogre").Rewards);
        Assert.All(thunderlord, l => Assert.DoesNotContain("Gather", l.Sections.Select(s => s.Title)));

        // Deadeye Yian Garuga's head breaks twice, with its own list each time.
        Assert.All(Of("em018_04"), l => Assert.Equal(2, l.Sections.Single(s => s.Title == "Break").Parts.Count(p => p.Name == "Head")));
        Assert.Empty(MonsterDrops.Levels(null));
    }

    [Theory]
    [InlineData("High Rank", "High Rank", "Low Rank", "High Rank")]
    [InlineData("G Rank", "High Rank", "Low Rank", "High Rank")]      // no G Rank: the closest lower one
    [InlineData(null, "Low Rank", "Low Rank", "High Rank")]
    [InlineData("IV–V", "I–IV", "I–IV", "V–VIII")]                    // Deviants split their levels in two ways
    [InlineData("I–III", "I–IV", "I–IV", "V–VIII")]
    public void A_monster_without_the_wanted_level_shows_its_closest(string? wanted, string shown, params string[] has) =>
        Assert.Equal(shown, MonsterDrops.Closest([.. has.Select(t => new DropLevel(t, []))], wanted).Title);

    [Fact]
    public void Each_monsters_equipment_reads_and_names_real_pieces()
    {
        var equipment = DataFiles.Load("equipment.json", Ctx.DictionaryStringMonsterEquipment);
        var monsters = DataFiles.Load("monsters.json", Ctx.MonsterData).Monsters.Select(m => m.Id).ToHashSet();
        var armor = DataFiles.Load("armor.json", Ctx.ListArmorSet).ToDictionary(s => s.Id);
        var weapons = DataFiles.WeaponClassFiles().Select(f => DataFiles.Load(f, Ctx.WeaponClass))
            .SelectMany(c => c.Weapons.Select(w => (c.Id, w.Row, w.Name))).ToHashSet();
        Assert.All(equipment, e =>
        {
            Assert.Contains(e.Key, monsters);
            Assert.All(e.Value.Armor, a => Assert.Equal(armor[a.Id].Name, a.Name));
            Assert.All(e.Value.Weapons, w => Assert.Contains((w.Cls, w.Row, w.Name), weapons));
        });

        var rathian = equipment["em001_00"];
        Assert.Contains(rathian.Armor, a => a.Name == "Rathian GX");        // its key material is an Accolade, not hers
        Assert.DoesNotContain(rathian.Armor, a => a.Name is "Dreadqueen" or "Golden" or "Cheerful");
        Assert.Contains(rathian.Weapons, w => w.Name == "Valkyrie Blade");
        Assert.Contains(equipment["em001_02"].Armor, a => a.Name == "Golden");
        Assert.Contains(equipment["em001_04"].Weapons, w => w.Name == "Royal Blade");
    }

    [Fact]
    public void Every_monsters_armor_pairs_each_Blademaster_set_with_its_Gunner_version()
    {
        var equipment = DataFiles.Load("equipment.json", Ctx.DictionaryStringMonsterEquipment);
        Assert.All(equipment.Values, e =>
        {
            var rows = Grouping.ArmorRows(e.Armor);
            Assert.Equal(e.Armor.Count, rows.Sum(r => (r.Blademaster is null ? 0 : 1) + (r.Gunner is null ? 0 : 1)));
            Assert.All(rows, r => Assert.True(r.Gunner is not null && r.Blademaster is not null || r.Blademaster?.Class == "Both"));
        });
        var shagaru = Grouping.ArmorRows(equipment["em072_00"].Armor);     // the men's and women's versions alternate
        Assert.Equal(("Arc", "Arc"), (shagaru[0].Blademaster!.Name, shagaru[0].Gunner!.Name));
        Assert.Equal(("Storge", "Storge"), (shagaru[1].Blademaster!.Name, shagaru[1].Gunner!.Name));
        Assert.Contains(Grouping.ArmorRows(equipment["em058_00"].Armor), r => r is { Blademaster.Name: "Tempest", Gunner.Name: "Welkin" });
    }

    [Fact]
    public void A_monsters_weapons_start_each_types_row_with_its_first_version()
    {
        var velociprey = Grouping.WeaponRows(DataFiles.Load("equipment.json", Ctx.DictionaryStringMonsterEquipment)["ems009_00"].Weapons);
        string Row(string cls) => string.Join(" | ", velociprey.Single(r => r[0][0].Cls == cls).Select(v => string.Join(", ", v.Select(w => w.Name))));
        Assert.Equal("Velocidrome Bite, Serpent Bite | Drome Rush Dagger", Row("w01"));
        Assert.Equal("Velociprey Balloon | Velocidrome Balloon", Row("w12"));
        Assert.Equal("Squire Spear", Row("w03"));                           // Rarity 4, with nothing before it
    }

    [Fact]
    public void A_small_monster_has_the_weapons_made_with_its_own_materials()
    {
        var genprey = DataFiles.Load("equipment.json", Ctx.DictionaryStringMonsterEquipment)["ems010_00"].Weapons;
        Assert.Contains(genprey, w => w.Name == "Vicello Nulo (G)");        // Genprey Fang, but a Bnahabra Scrap back
        Assert.Contains(genprey, w => w.Name == "Viper Bite");
        Assert.DoesNotContain(genprey, w => w.Name == "Devil Masher");      // the Gendrome's head
    }

    [Fact]
    public void Armor_recipes_leave_out_the_scraps_forging_gives_back()
    {
        var sets = DataFiles.Load("armor.json", Ctx.ListArmorSet);
        Assert.DoesNotContain(sets.SelectMany(s => s.Pieces).SelectMany(p => p.Create ?? []), m => m.Name.Split(' ').Any(w => w.TrimEnd('+') == "Scrap"));
        Assert.Contains(sets.SelectMany(s => s.Pieces).SelectMany(p => p.Create ?? []), m => m.IsPoints);
    }

    [Fact]
    public void Quests_read_with_each_bosss_stats()
    {
        var quests = DataFiles.Load("quests.json", Ctx.ListQuest);
        Assert.Equal(1468, quests.Count);
        var stats = quests.SelectMany(q => q.Monsters).First(m => m.Stats is not null).Stats!;
        Assert.True(stats.HpMin <= stats.Hp && stats.Hp <= stats.HpMax);
        Assert.Contains(stats.Status, s => s.Step % 1 != 0);   // steps such as 28.5 keep their fraction
        Assert.Contains(quests, q => q.Target?.Item is not null);
        Assert.Contains(quests, q => q.Target?.Monster is not null);
    }

    [Fact]
    public void Quest_rewards_read_with_every_list_that_always_applies()
    {
        var quests = DataFiles.Load("quests.json", Ctx.ListQuest).ToDictionary(q => q.Id);
        Assert.All(quests.Values, q => Assert.Contains(q.Rewards!, r => r.Slot == "A" && r.PlainLists.Count == 1));
        QuestReward Table(int quest, string slot) => quests[quest].Rewards!.Single(r => r.Slot == slot);

        Assert.Equal(new Amount("Sushifish", 1), Table(310, "A").Guaranteed);
        Assert.Equal(new ChanceItem("Pin Tuna", 2, 22), Table(310, "A").PlainLists[0][3]);
        Assert.Equal([1, 2, 3, 1], Table(40111, "C").PlainLists.Select(l => l.Count));   // four rewards, each its own list
        Assert.Single(Table(633, "A").PlainLists);                                       // the alternate list is left out
        Assert.Empty(Table(407, "C").PlainLists);                                        // each list has a condition
    }

    [Fact]
    public void Item_sources_read_with_and_without_a_chance()
    {
        var sources = DataFiles.Load("sources.json", Ctx.DictionaryStringListItemSource);
        var all = sources.Values.SelectMany(s => s).ToList();
        Assert.Contains(all, s => s.Percent is null);
        Assert.Contains(all, s => s.Percent is not null);
    }

    [Fact]
    public void The_maps_and_the_item_sources_agree_on_what_can_be_gathered()
    {
        var names = DataFiles.Load("items.json", Ctx.ListItem).ToDictionary(i => i.Id.ToString(), i => i.Name);
        var sources = DataFiles.Load("sources.json", Ctx.DictionaryStringListItemSource)
            .Where(s => s.Value.Any(v => v.Kind is "Gathering" or "Fishing")).Select(s => names[s.Key]);
        var gathered = DataFiles.Load("gathering.json", Ctx.ListGatherMap).SelectMany(m => m.ItemNames).Distinct();
        Assert.Equal(sources.Order(StringComparer.Ordinal), gathered.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_gathering_point_but_one_fishing_spot_is_on_the_maps()
    {
        var points = DataFiles.Load("gathering.json", Ctx.ListGatherMap)
            .SelectMany(m => m.Ranks.SelectMany(r => r.Areas.SelectMany(a => a.Points.Select(p => (m.Name, Area: a.Name, Point: p))))).ToList();
        // V. Hollow has fish but the game's files place no fishing spot there
        Assert.All(points.Where(p => p.Point.At is null), p => Assert.Equal(("V. Hollow", "Area 2", "Fishing"), (p.Name, p.Area, p.Point.Kind)));
        Assert.All(points.Where(p => p.Point is { Random: false, Kind: not "Fishing" }), p => Assert.Single(p.Point.At!));
        Assert.All(points.SelectMany(p => p.Point.At ?? []), at =>
        {
            Assert.InRange(at.AreaX, 0, GatherPlace.MapSize);
            Assert.InRange(at.AreaY, 0, GatherPlace.MapSize);
            Assert.InRange(at.WholeX ?? 0, 0, GatherPlace.MapSize);
            Assert.InRange(at.WholeY ?? 0, 0, GatherPlace.MapSize);
        });
    }

    [Fact]
    public void Every_area_but_four_hidden_ones_is_on_the_whole_map()
    {
        var locales = DataFiles.Load("map-areas.json", Ctx.ListLocaleAreas);
        var gathering = DataFiles.Load("gathering.json", Ctx.ListGatherMap);
        Assert.Equal(gathering.Select(m => m.Map), locales.Select(l => l.Map));
        foreach (var (l, m) in locales.Zip(gathering))
        {
            Assert.Equal("Base Camp", l.Areas[0].Name);
            Assert.All(m.Ranks.SelectMany(r => r.Areas), a => Assert.Equal(a.Name, l.Areas.Single(x => x.Area == a.Area).Name));
            Assert.All(l.Areas.SelectMany(a => a.Exits), e => Assert.Contains(l.Areas, a => a.Area == e.Area));
        }
        // The game's whole maps leave these out, and no exit is marked with their number: they open from the dropdown only
        var hidden = locales.Zip(gathering).SelectMany(p => p.First.Areas.Where(a => a.Shape is null || a.Label is null).Select(a => (p.Second.Name, a.Name)));
        Assert.Equal([("A. Ridge", "Area 9"), ("Marshlands", "Area 10"), ("Volcano", "Area 11"), ("Desert", "Area 11")], hidden);
    }

    [Fact]
    public void Secret_areas_are_an_area_of_their_own_or_three_points_of_an_ordinary_one()
    {
        var gathering = DataFiles.Load("gathering.json", Ctx.ListGatherMap);
        var names = gathering.ToDictionary(m => m.Map, m => m.Name);
        var own = DataFiles.Load("map-areas.json", Ctx.ListLocaleAreas)
            .SelectMany(l => l.Areas.Where(a => a.Secret).Select(a => (names[l.Map], a.Title)));
        Assert.Equal(
        [
            ("A. Ridge", "Area 9 (Secret Area)"), ("Marshlands", "Area 10 (Secret Area)"),
            ("Volcano", "Area 11 (Secret Area)"), ("Desert", "Area 11 (Secret Area)"),
        ], own);

        var ledges = gathering.SelectMany(m => m.Ranks.SelectMany(r => r.Areas
            .Select(a => (m.Name, Area: a.Name, Points: a.Points.Count(p => p.Secret))).Where(a => a.Points > 0))).ToList();
        Assert.All(ledges, a => Assert.Equal(3, a.Points));
        Assert.Equal(
        [
            ("J. Frontier", "Area 8"), ("M. Peaks", "Area 3"), ("Dunes", "Area 11"), ("D. Island", "Area 7"), ("A. Steppe", "Area 10"),
            ("V. Hollow", "Area 9"), ("Primal Forest", "Area 5"), ("F. Seaway", "Area 1"), ("Ruined Pinnacle", "Area 7"),
        ], ledges.Select(a => (a.Name, a.Area)).Distinct());
    }

    [Fact]
    public void The_remaining_files_read()
    {
        Assert.Equal(6, DataFiles.Load("styles.json", Ctx.ListStyle).Count);
        Assert.Equal(242, DataFiles.Load("decorations.json", Ctx.ListDecoration).Count);
        Assert.Equal(2624, DataFiles.Load("items.json", Ctx.ListItem).Count);
        Assert.Equal(183, DataFiles.Load("combos.json", Ctx.ListCombo).Count);
        Assert.Equal(26, DataFiles.Load("gathering.json", Ctx.ListGatherMap).Count);
        Assert.NotEmpty(DataFiles.Load("horn-songs.json", Ctx.HornSongs).Songs);
        Assert.NotEmpty(DataFiles.Load("item-icons.json", Ctx.ItemIconMap).ById);
        Assert.NotEmpty(DataFiles.Load("monster-icons.json", Ctx.DictionaryStringString));
        Assert.Equal(5, DataFiles.Load("equip-icons.json", Ctx.EquipIconMap).Armor.Count);

        var palico = DataFiles.Load("palico.json", Ctx.Palico);
        Assert.Equal("RARE 3", palico.Rare(3));
        Assert.Equal(5, palico.Labels.Res.Count);
        Assert.NotEmpty(palico.Weapons[0].Materials);
    }
}
