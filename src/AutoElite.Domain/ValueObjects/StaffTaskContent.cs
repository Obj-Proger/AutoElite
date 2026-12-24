using AutoElite.Domain.Enums;

namespace AutoElite.Domain.ValueObjects;

/// <summary>What a staff task says and how it is watched over; everything about it but the assignee.</summary>
/// <param name="Title">The title. Required.</param>
/// <param name="Description">The description, if any.</param>
/// <param name="DueAtUtc">The deadline in UTC.</param>
/// <param name="Subject">The object the task is about, if any.</param>
/// <param name="Recurrence">How often the task repeats.</param>
/// <param name="Priority">How much the task matters.</param>
/// <param name="NeedsReview">Whether whoever set the task checks the work before the task is closed.</param>
/// <param name="WatcherIds">The staff members who follow the task; <see langword="null"/> for none.</param>
public sealed record StaffTaskContent(
    string? Title,
    string? Description,
    DateTime DueAtUtc,
    EntityReference? Subject = null,
    TaskRecurrence Recurrence = TaskRecurrence.None,
    TaskPriority Priority = TaskPriority.Normal,
    bool NeedsReview = false,
    IReadOnlyCollection<Guid>? WatcherIds = null);
