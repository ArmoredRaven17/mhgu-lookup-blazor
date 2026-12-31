namespace MhguLookup.Core.Models;

/// <summary>A costume for one of the village pets and how it is obtained.</summary>
/// <param name="Pet">Moofy or Poogie.</param>
/// <param name="How">How it is obtained, as text with links in it.</param>
public sealed record PetCostume(int Id, string Name, string Pet, IReadOnlyList<AwardText> How)
{
    /// <summary>How it is obtained as plain text, for searching.</summary>
    public string SearchText => string.Concat(How.Select(h => h.Text ?? h.Title));
}
