namespace MhguLookup.Core.Models;

/// <summary>A Guild Card Award and how it is earned.</summary>
/// <param name="Category">The game's own group for it: Wycademy, a village, or the Soaratorium.</param>
/// <param name="How">The condition, as text with links in it.</param>
/// <param name="Quests">The quests the condition lists.</param>
/// <param name="Monsters">The monsters the condition counts over.</param>
public sealed record Award(int Id, string Name, string Desc, string Category, IReadOnlyList<AwardText> How,
    IReadOnlyList<QuestRef>? Quests, IReadOnlyList<AwardText>? Monsters)
{
    public string Icon => $"icons/award/{Id}.png";

    /// <summary>The condition as plain text, with everything it lists, for searching.</summary>
    public string SearchText => string.Join(" ",
        new[] { Desc, string.Concat(How.Select(h => h.Text ?? h.Title)) }
            .Concat((Quests ?? []).Select(q => q.Title))
            .Concat((Monsters ?? []).Select(m => m.Text)));
}

/// <summary>A piece of an award's or a pet costume's condition: plain text, text that links to a page (<see cref="To"/>), or a quest.</summary>
public sealed record AwardText(string? Text, string? To, int? Quest, string? Title, string? Category, string? Stars);
