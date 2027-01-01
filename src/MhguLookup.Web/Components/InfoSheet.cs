using Microsoft.AspNetCore.Components;
using MhguLookup.Core.Models;
using MhguLookup.Web.Services;

namespace MhguLookup.Web.Components;

/// <summary>A sheet of the Weapons tab, which shows numbers from weapon-info.json. <see cref="Info"/> is null while it loads.</summary>
public abstract class InfoSheet : ComponentBase
{
    [Inject] protected LookupData Data { get; set; } = null!;

    protected WeaponInfo? Info { get; private set; }

    protected override async Task OnInitializedAsync() => Info = await Data.WeaponInfo();
}
