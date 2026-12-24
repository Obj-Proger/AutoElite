using System.Windows.Input;
using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>A task of the staff on the page of tasks.</summary>
public sealed class TaskEntry
{
    /// <summary>Gets the title of the task.</summary>
    public required string Title { get; init; }

    /// <summary>Gets what the task is about, who does it and how many comments it has, or <see langword="null"/>.</summary>
    public string? Details { get; init; }

    /// <summary>Gets a value indicating whether there are details to show.</summary>
    public bool HasDetails => !string.IsNullOrEmpty(Details);

    /// <summary>Gets the time or the day the task is due.</summary>
    public required string Due { get; init; }

    /// <summary>Gets the tone of <see cref="Due"/>.</summary>
    public StatusTone DueTone { get; init; }

    /// <summary>Gets a value indicating whether the task is urgent.</summary>
    public bool IsUrgent { get; init; }

    /// <summary>Gets a value indicating whether the task is more important than others, but not urgent.</summary>
    public bool IsImportant { get; init; }

    /// <summary>Gets a value indicating whether a line stands above, between it and the task before.</summary>
    public bool HasLine { get; init; }

    /// <summary>Gets the command that marks the task done from the list, or <see langword="null"/> when the user cannot.</summary>
    public ICommand? CompleteCommand { get; init; }

    /// <summary>Gets a value indicating whether the task can be marked done from the list.</summary>
    public bool CanComplete => CompleteCommand is not null;

    /// <summary>Gets the command that opens the task.</summary>
    public required ICommand OpenCommand { get; init; }
}

/// <summary>The tasks due in the same time.</summary>
/// <param name="Title">The time, or <see langword="null"/> for the tasks done, which are not grouped.</param>
/// <param name="Tone">The tone of the title.</param>
/// <param name="Items">The tasks.</param>
public sealed record TaskGroup(string? Title, StatusTone Tone, IReadOnlyList<TaskEntry> Items);
