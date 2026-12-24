using AutoElite.Client.Api.Models;

namespace AutoElite.Mobile.Pages;

/// <summary>A task as the list shows it, for its page to open without a network.</summary>
/// <param name="Item">What the list knows of the task.</param>
/// <param name="MayWork">Whether the user can mark it done.</param>
public sealed record ListedTask(StaffTaskListItem Item, bool MayWork)
{
    /// <summary>Makes the task the page shows, without what only the task itself tells.</summary>
    /// <returns>The task.</returns>
    public StaffTaskDetails ToDetails() => new()
    {
        Id = Item.Id,
        Title = Item.Title,
        AssigneeName = Item.AssigneeName,
        SubjectName = Item.SubjectName,
        DueAtUtc = Item.DueAtUtc,
        Status = Item.Status,
        Priority = Item.Priority,
        Recurrence = Item.Recurrence,
        NeedsReview = Item.NeedsReview,
        Rights = new StaffTaskRights { MayWork = MayWork }
    };
}
