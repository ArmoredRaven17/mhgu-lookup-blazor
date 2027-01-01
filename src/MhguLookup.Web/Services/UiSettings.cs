using System.Globalization;
using MhguLookup.Core;
using MhguLookup.Core.Theme;
using Microsoft.JSInterop;

namespace MhguLookup.Web.Services;

/// <summary>
/// The persisted UI settings: colours, app icon, text size, scroll bar size, and the list panel's width and collapsed state.
/// The list panel state is global, not per tab, so collapsing it on one tab keeps it collapsed everywhere.
/// </summary>
public sealed class UiSettings(LocalStore store, Icons icons, IJSRuntime js)
{
    private const string SurfaceKey = "surface";
    private const string AccentKey = "accent";
    private const string AppIconKey = "app-icon";
    private const string TextScaleKey = "text-scale";
    private const string ScrollbarScaleKey = "scrollbar-scale";
    private const string CollapsedKey = "section-collapsed";
    private const string PanelClosedKey = "panel-closed-";
    private const string OpenPanelKey = "open-panel-";
    private const string WidthsKey = "section-widths";

    /// <summary>Raised when a setting that affects layout changes, so every open component can re-render.</summary>
    public event Action? Changed;

    private IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    public double TextScale => Scale(TextScaleKey);

    /// <summary>Scroll bar thickness, as a multiplier on the sizes in app.css.</summary>
    public double ScrollbarScale => Scale(ScrollbarScaleKey);

    private double Scale(string key) =>
        double.TryParse(store.Get(key), CultureInfo.InvariantCulture, out var s) && s > 0 ? s : 1;

    public bool ListCollapsed => store.Get(CollapsedKey) == "true";

    /// <summary>The surface theme's key (see <see cref="Appearance.Presets"/>).</summary>
    public string Surface => store.Get(SurfaceKey) ?? Appearance.DefaultSurface;

    /// <summary>The accent colour, as #RRGGBB.</summary>
    public string Accent => Appearance.ClampHex(store.Get(AccentKey) ?? Appearance.DefaultAccent);

    /// <summary>Valstrax, the game's flagship monster. index.html names its icon too.</summary>
    public const string DefaultAppIcon = "em086_00";

    /// <summary>The id of the monster whose icon the app wears.</summary>
    public string AppIcon => store.Get(AppIconKey) is { Length: > 0 } id ? id : DefaultAppIcon;

    /// <summary>The icon by the app's title and on the browser tab.</summary>
    public string AppIconSrc => icons.Monster(AppIcon) ?? $"icons/monster/{DefaultAppIcon}.png";

    /// <summary>The text size and scroll bar size choices.</summary>
    public static IReadOnlyList<(double Value, string Label)> Scales { get; } =
        [(0.75, "75%"), (1, "100% (default)"), (1.25, "125%"), (1.5, "150%"), (1.75, "175%"), (2, "200%")];

    /// <summary>Apply the saved colours, text size and scroll bar size. Called once, when the app starts.</summary>
    public void ApplySaved()
    {
        SetCssVariables(Appearance.SurfaceVariables(Surface));
        SetCssVariables(Appearance.AccentVariables(Accent));
        ApplyTextScale();
        ApplyScrollbarScale();
    }

    public void SetSurface(string key)
    {
        store.Set(SurfaceKey, key);
        SetCssVariables(Appearance.SurfaceVariables(key));
    }

    public void SetAccent(string hex)
    {
        var h = Appearance.ClampHex(hex);
        store.Set(AccentKey, h);
        SetCssVariables(Appearance.AccentVariables(h));
    }

    public void SetAppIcon(string monsterId)
    {
        store.Set(AppIconKey, monsterId);
        ApplyAppIcon();
        Changed?.Invoke();   // the title bar shows it too
    }

    /// <summary>Put the app's icon on the browser tab. At start, called once the icons are loaded.</summary>
    public void ApplyAppIcon() => Js.InvokeVoid("mhgu.setFavicon", AppIconSrc);

    public void SetTextScale(double scale)
    {
        store.Set(TextScaleKey, scale.ToString(CultureInfo.InvariantCulture));
        ApplyTextScale();
        Changed?.Invoke();   // the list panel's width follows the text size
    }

    public void SetScrollbarScale(double scale)
    {
        store.Set(ScrollbarScaleKey, scale.ToString(CultureInfo.InvariantCulture));
        ApplyScrollbarScale();
    }

    /// <summary>Back to the default colours, icon, text size and scroll bar size.</summary>
    public void Reset()
    {
        SetSurface(Appearance.DefaultSurface);
        SetAccent(Appearance.DefaultAccent);
        SetAppIcon(DefaultAppIcon);
        SetTextScale(1);
        SetScrollbarScale(1);
    }

    private void ApplyTextScale() =>
        SetCssVariables(new Dictionary<string, string> { ["--text-scale"] = TextScale.ToString(CultureInfo.InvariantCulture) });

    private void ApplyScrollbarScale() =>
        SetCssVariables(new Dictionary<string, string> { ["--scrollbar-scale"] = ScrollbarScale.ToString(CultureInfo.InvariantCulture) });

    public void ToggleListCollapsed()
    {
        store.Set(CollapsedKey, ListCollapsed ? "false" : "true");
        Changed?.Invoke();
    }

    /// <summary>Whether the user closed the detail panel with this title. Panels start open.</summary>
    public bool PanelClosed(string title) => store.Get(PanelClosedKey + title) == "true";

    public void TogglePanel(string title) => store.Set(PanelClosedKey + title, PanelClosed(title) ? "false" : "true");

    /// <summary>The open panel's title in a group where one is open at a time: "" when all are closed, null before a choice.</summary>
    public string? OpenPanel(string group) => store.Get(OpenPanelKey + group);

    public void SetOpenPanel(string group, string title) => store.Set(OpenPanelKey + group, title);

    /// <summary>
    /// A width the user dragged the list panel to. Widths are keyed by each page's base width,
    /// so pages that share a base width share a remembered size.
    /// </summary>
    public int? ListWidth(int baseWidth) =>
        Widths().TryGetValue(baseWidth.ToString(CultureInfo.InvariantCulture), out var w) ? w : null;

    public void SetListWidth(int baseWidth, int px)
    {
        var map = Widths();
        map[baseWidth.ToString(CultureInfo.InvariantCulture)] = px;
        store.SetJson(WidthsKey, map, LookupJsonContext.Default.DictionaryStringInt32);
        Changed?.Invoke();
    }

    private Dictionary<string, int> Widths() =>
        store.GetJson(WidthsKey, LookupJsonContext.Default.DictionaryStringInt32, []);

    private void SetCssVariables(IReadOnlyDictionary<string, string> vars)
    {
        foreach (var (name, value) in vars) Js.InvokeVoid("mhgu.setCssVar", name, value);
    }
}
