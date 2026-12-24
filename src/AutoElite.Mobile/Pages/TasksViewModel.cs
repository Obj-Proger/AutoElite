using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The tasks of the user: those given to them, those they gave and those they watch, by when they are due, and the ones
/// done; from the API or, without a network, from the device. A task is marked done right in the list, without a network
/// too, and opens with its description and comments.
/// </summary>
public sealed class TasksViewModel : ViewModel
{
    private readonly StaffTasks _tasks;
    private readonly OfflineQueue _queue;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly TimeProvider _timeProvider;

    // The tasks shown: a view of the open ones, or nothing for those done.
    private StaffTaskView? _view = StaffTaskView.Mine;

    /// <summary>Initializes a new instance of the <see cref="TasksViewModel"/> class.</summary>
    /// <param name="tasks">The tasks of the staff.</param>
    /// <param name="queue">The actions that wait to be sent.</param>
    /// <param name="synchronizer">Sends the actions.</param>
    /// <param name="timeProvider">The clock.</param>
    public TasksViewModel(StaffTasks tasks, OfflineQueue queue, OfflineSynchronizer synchronizer, TimeProvider timeProvider)
    {
        _tasks = tasks;
        _queue = queue;
        _synchronizer = synchronizer;
        _timeProvider = timeProvider;
        Choices =
        [
            Choice(AppTexts.Get("Tasks.Mine"), StaffTaskView.Mine),
            Choice(AppTexts.Get("Tasks.SetByMe"), StaffTaskView.SetByMe),
            Choice(AppTexts.Get("Tasks.Watched"), StaffTaskView.Watched),
            Choice(AppTexts.Get("Tasks.Done"), null)
        ];
        Choices[0].IsChosen = true;
        NewCommand = new Command(async () => await Routes.OpenAsync(Routes.NewTask));
    }

    /// <summary>Gets the choice of the tasks shown.</summary>
    public IReadOnlyList<ChoiceEntry> Choices { get; }

    /// <summary>Gets the tasks shown, by when they are due.</summary>
    public IReadOnlyList<TaskGroup> Groups
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets what the page says when it has nothing to show, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the tasks are from the device, or why they could not be read.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what became of the task just marked done, or <see langword="null"/>.</summary>
    public string? Done
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens a new task.</summary>
    public Command NewCommand { get; }

    /// <summary>Reads the tasks shown, each time the page appears.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        var view = _view;
        try
        {
            var tasks = view is { } open
                ? await _tasks.ReadOpenAsync(open, CancellationToken.None)
                : await _tasks.ReadDoneAsync(CancellationToken.None);
            var waiting = (await _queue.ListAsync(CancellationToken.None))
                .Where(action => !action.IsRejected)
                .Select(action => action.Action)
                .OfType<CompleteStaffTask>()
                .Select(action => action.TaskId)
                .ToHashSet();
            if (view != _view)
                return;

            Show([.. tasks.Value.Where(task => task.Id is { } id && (view is null || !waiting.Contains(id)))]);
            Notice = tasks.IsFromCache
                ? AppTexts.Format("Tasks.Offline", tasks.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            await CountAsync(waiting.Count);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private ChoiceEntry Choice(string name, StaffTaskView? view) =>
        new() { Name = name, ChooseCommand = new Command(async () => await ShowAsync(view)) };

    private async Task ShowAsync(StaffTaskView? view)
    {
        _view = view;
        for (var index = 0; index < Choices.Count; index++)
            Choices[index].IsChosen = index == IndexOf(view);
        Groups = [];
        (EmptyText, Done) = (null, null);
        await LoadAsync();
    }

    private static int IndexOf(StaffTaskView? view) => view switch
    {
        StaffTaskView.Mine => 0,
        StaffTaskView.SetByMe => 1,
        StaffTaskView.Watched => 2,
        _ => 3
    };

    // The numbers of the choices, without the tasks marked done that wait to be sent.
    private async Task CountAsync(int waiting)
    {
        var counts = (await _tasks.ReadCountsAsync(CancellationToken.None)).Value;
        Choices[0].Count = Math.Max(0, (counts.Mine ?? 0) - waiting).ToString(CultureInfo.CurrentCulture);
        Choices[1].Count = (counts.SetByMe ?? 0).ToString(CultureInfo.CurrentCulture);
        Choices[2].Count = (counts.Watched ?? 0).ToString(CultureInfo.CurrentCulture);
    }

    private void Show(List<StaffTaskListItem> tasks)
    {
        var now = _timeProvider.GetLocalNow();
        Groups = _view is null
            ? tasks.Count == 0 ? [] : [GroupOf(null, tasks, now)]
            :
            [
                .. tasks.GroupBy(task => TaskTexts.TermOf(task.DueAtUtc, now))
                    .OrderBy(group => group.Key)
                    .Select(group => GroupOf(group.Key, [.. group.OrderBy(task => task.DueAtUtc)], now))
            ];
        EmptyText = tasks.Count > 0 ? null : _view switch
        {
            StaffTaskView.Mine => AppTexts.Get("Tasks.NoneOpen"),
            StaffTaskView.SetByMe => AppTexts.Get("Tasks.NoneSet"),
            StaffTaskView.Watched => AppTexts.Get("Tasks.NoneWatched"),
            _ => AppTexts.Get("Tasks.NoneDone")
        };
    }

    private TaskGroup GroupOf(TaskTerm? term, List<StaffTaskListItem> tasks, DateTimeOffset now) => new(
        term is { } value ? TaskTexts.TermName(value) : null,
        term == TaskTerm.Overdue ? StatusTone.Danger : StatusTone.Neutral,
        [.. tasks.Select((task, index) => EntryOf(task, term, index > 0, now))]);

    private TaskEntry EntryOf(StaffTaskListItem task, TaskTerm? term, bool hasLine, DateTimeOffset now)
    {
        var taskId = task.Id!.Value;
        var title = task.Title ?? string.Empty;
        var canComplete = _view == StaffTaskView.Mine && task.Status is StaffTaskStatus.New or StaffTaskStatus.InProgress;

        return new TaskEntry
        {
            Title = title,
            Details = LessonTexts.DetailsOf(
                _view is StaffTaskView.SetByMe or StaffTaskView.Watched ? PracticeTexts.ShortName(task.AssigneeName) : null,
                task.SubjectName,
                task.IsSetBySystem == true ? AppTexts.Get("Tasks.SetBySystem") : null,
                task.Status is StaffTaskStatus.InProgress or StaffTaskStatus.OnReview ? TaskTexts.StatusOf(task.Status).Text : null,
                task.CommentCount is > 0 and var comments ? AppCounts.Comments(comments) : null),
            Due = TaskTexts.ShortDueOf(task.DueAtUtc, now),
            DueTone = term == TaskTerm.Overdue ? StatusTone.Danger : StatusTone.Neutral,
            IsUrgent = task.Priority == TaskPriority.Urgent,
            IsImportant = task.Priority == TaskPriority.High,
            HasLine = hasLine,
            CompleteCommand = canComplete
                ? new Command(async () => await CompleteAsync(taskId, title, task.NeedsReview == true))
                : null,
            OpenCommand = new Command(async () => await Routes.OpenAsync(
                Routes.StaffTask,
                new Dictionary<string, object>
                {
                    [TaskViewModel.TaskParameter] = taskId,
                    [TaskViewModel.ListedParameter] = new ListedTask(task, canComplete)
                }))
        };
    }

    private async Task CompleteAsync(Guid taskId, string title, bool needsReview)
    {
        Done = null;
        var result = await _synchronizer.SubmitAsync(new CompleteStaffTask(taskId), CancellationToken.None);
        await LoadAsync();
        if (result.Rejected > 0)
            Notice = AppTexts.Get("Tasks.NotCompleted");
        else
            Done = needsReview ? AppTexts.Format("Tasks.SentToReview", title) : AppTexts.Format("Tasks.Completed", title);
    }
}
