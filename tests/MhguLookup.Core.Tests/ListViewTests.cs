using MhguLookup.Core.Lists;

namespace MhguLookup.Core.Tests;

public class ListViewTests
{
    // A small upgrade tree, in tree order:
    //   Root
    //   ├ A
    //   │ └ A1
    //   └ B
    //     ├ B1
    //     └ B2
    private static readonly ListEntry[] Tree =
    [
        new("root", "Root", Tree: true),
        new("a", "A", Tree: true, Indent: 1),
        new("a1", "A1", Tree: true, Indent: 2, Search: "alias"),
        new("b", "B", Tree: true, Indent: 1),
        new("b1", "B1", Tree: true, Indent: 2),
        new("b2", "B2", Tree: true, Indent: 2),
    ];

    private static readonly HashSet<string> None = [];

    [Fact]
    public void Without_search_or_collapse_every_entry_shows()
    {
        Assert.Same(Tree, ListView.Filter(Tree, "", None));
    }

    [Fact]
    public void Search_matches_label_and_extra_search_text_case_insensitively()
    {
        Assert.Equal(["a1"], ListView.Filter(Tree, "  ALIAS ", None).Select(e => e.Key));
        Assert.Equal(["b", "b1", "b2"], ListView.Filter(Tree, "b", None).Select(e => e.Key));
    }

    [Fact]
    public void Collapsing_a_branch_hides_everything_below_it_until_the_branch_ends()
    {
        var shown = ListView.Filter(Tree, null, new HashSet<string> { "a" });
        Assert.Equal(["root", "a", "b", "b1", "b2"], shown.Select(e => e.Key));

        shown = ListView.Filter(Tree, null, new HashSet<string> { "root" });
        Assert.Equal(["root"], shown.Select(e => e.Key));
    }

    [Fact]
    public void Search_ignores_collapsed_branches()
    {
        Assert.Equal(["a1"], ListView.Filter(Tree, "A1", new HashSet<string> { "a" }).Select(e => e.Key));
    }

    private static readonly ListEntry[] Grouped =
    [
        new("1", "One", Group: "A"),
        new("2", "Two", Group: "A", Part: "X"),
        new("3", "Three", Group: "A", Part: "Y"),
        new("4", "Four", Group: "B", Part: "Y"),
    ];

    private static string[] Text(IEnumerable<ListRow> rows) => rows.Select(r => r.Heading ?? r.Entry.Key).ToArray();

    [Fact]
    public void Headings_that_do_not_fold_show_everything()
    {
        var rows = ListView.Rows(Grouped);
        Assert.Equal(["A", "1", "X", "2", "Y", "3", "B", "Y", "4"], Text(rows));
        Assert.All(rows, r => Assert.Null(r.Fold));
    }

    [Fact]
    public void Only_what_is_under_an_open_heading_shows()
    {
        Assert.Equal(["A", "B"], Text(ListView.Rows(Grouped, None)));

        var (group, part) = ListView.Folds(Grouped[2]);
        Assert.Equal(["A", "1", "X", "Y", "B"], Text(ListView.Rows(Grouped, new HashSet<string> { group })));
        Assert.Equal(["A", "1", "X", "Y", "3", "B"], Text(ListView.Rows(Grouped, new HashSet<string> { group, part! })));

        // One group listed on its own, without its heading.
        var alone = Grouped[..3].Select(e => e with { Group = null }).ToList();
        Assert.Equal(["1", "X", "Y"], Text(ListView.Rows(alone, None)));
        Assert.Equal(["1", "X", "Y", "3"], Text(ListView.Rows(alone, new HashSet<string> { ListView.Folds(alone[2]).Part! })));
    }

    [Fact]
    public void Opening_a_heading_closes_the_others()
    {
        IReadOnlySet<string> open = None;
        string[] Click(string heading, int nth = 0)
        {
            open = ListView.Toggle(open, ListView.Rows(Grouped, open).Where(r => r.Heading == heading).ElementAt(nth));
            return Text(ListView.Rows(Grouped, open));
        }

        Assert.Equal(["A", "1", "X", "Y", "B"], Click("A"));
        Assert.Equal(["A", "1", "X", "2", "Y", "B"], Click("X"));
        Assert.Equal(["A", "1", "X", "Y", "3", "B"], Click("Y"));
        Assert.Equal(["A", "1", "X", "Y", "B"], Click("Y"));
        Assert.Equal(["A", "B", "Y"], Click("B"));
        Assert.Equal(["A", "B"], Click("B"));
    }

    [Fact]
    public void Tree_lines_draw_tees_corners_and_continuing_branches()
    {
        var lines = ListView.BuildTreeLines(Tree);

        Assert.Empty(lines.For("root"));
        Assert.Equal([Guide.Tee], lines.For("a"));                    // ├ A
        Assert.Equal([Guide.Through, Guide.Corner], lines.For("a1")); // │ └ A1
        Assert.Equal([Guide.Corner], lines.For("b"));                 // └ B
        Assert.Equal([Guide.None, Guide.Tee], lines.For("b1"));       //   ├ B1
        Assert.Equal([Guide.None, Guide.Corner], lines.For("b2"));    //   └ B2
    }

    [Fact]
    public void Only_entries_with_children_get_a_collapse_toggle()
    {
        var lines = ListView.BuildTreeLines(Tree);
        Assert.Equal(new HashSet<string> { "root", "a", "b" }, lines.HasChildren);
    }

    [Fact]
    public void Entries_that_are_not_tree_entries_get_no_lines()
    {
        var lines = ListView.BuildTreeLines([new ListEntry("x", "X"), new ListEntry("y", "Y", Indent: 1)]);
        Assert.Empty(lines.Cells);
    }
}
