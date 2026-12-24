using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A task of the staff: its description, term, what it is about and the comments. Who does it takes it into work and
/// marks it done, without a network too; who set it checks it when it asks for a check, sends it back or gives it to
/// somebody else; everyone who sees it writes comments.
/// </summary>
public sealed class TaskViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the identifier of the task.</summary>
    public const string TaskParameter = "task";

    /// <summary>The navigation parameter that carries the <see cref="ListedTask"/> the page opens from.</summary>
    public const string ListedParameter = "listed";

    private readonly StaffTasks _tasks;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly UserSession _session;
    private readonly TimeProvider _timeProvider;
    private Guid _taskId;
    private ListedTask? _listed;
    private StaffTaskDetails? _task;

    /// <summary>Initializes a new instance of the <see cref="TaskViewModel"/> class.</summary>
    /// <param name="tasks">The tasks of the staff.</param>
    /// <param name="synchronizer">Sends the mark that a task is done.</param>
    /// <param name="session">The session of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public TaskViewModel(StaffTasks tasks, OfflineSynchronizer synchronizer, UserSession session, TimeProvider timeProvider)
    {
        _tasks = tasks;
        _synchronizer = synchronizer;
        _session = session;
        _timeProvider = timeProvider;
        StartCommand = new Command(async () => await ChangeAsync(token => _tasks.StartAsync(_taskId, token)), () => !IsBusy);
        CompleteCommand = new Command(async () => await CompleteAsync(), () => !IsBusy);
        ReopenCommand = new Command(async () => await ChangeAsync(token => _tasks.ReopenAsync(_taskId, token)), () => !IsBusy);
        ReturnCommand = new Command(async () => await ReturnAsync(), () => !IsBusy);
        HandOverCommand = new Command(async () => await HandOverAsync(), () => !IsBusy);
        CommentCommand = new Command(async () => await CommentAsync(), () => !IsBusy);
        OpenSubjectCommand = new Command(async () => await OpenSubjectAsync());
    }

    /// <summary>Gets the title of the task.</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the description, or empty.</summary>
    public string Description
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasDescription));
        }
    } = string.Empty;

    /// <summary>Gets a value indicating whether the task has a description.</summary>
    public bool HasDescription => Description.Length > 0;

    /// <summary>Gets the term.</summary>
    public string Due
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the tone of <see cref="Due"/>.</summary>
    public StatusTone DueTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the status.</summary>
    public string? Status
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of <see cref="Status"/>.</summary>
    public StatusTone StatusTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how important the task is, or <see langword="null"/> when it is an ordinary one.</summary>
    public string? Priority
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the tone of <see cref="Priority"/>.</summary>
    public StatusTone PriorityTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets who does the task.</summary>
    public string Assignee
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the task is about, or <see langword="null"/>.</summary>
    public string? Subject
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasSubject));
        }
    }

    /// <summary>Gets a value indicating whether the task is about somebody or something.</summary>
    public bool HasSubject => !string.IsNullOrEmpty(Subject);

    /// <summary>Gets a value indicating whether what the task is about opens in the application.</summary>
    public bool OpensSubject
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(NamesSubject));
        }
    }

    /// <summary>Gets a value indicating whether what the task is about is only named.</summary>
    public bool NamesSubject => !OpensSubject;

    /// <summary>Gets who set the task and when, how often it comes back, who watches it and when it was done.</summary>
    public string Origin
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the comments, the first at the top.</summary>
    public IReadOnlyList<TaskComment> Comments
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasComments));
        }
    } = [];

    /// <summary>Gets a value indicating whether the task has comments.</summary>
    public bool HasComments => Comments.Count > 0;

    /// <summary>Gets or sets the comment being written.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the task has been read.</summary>
    public bool IsRead
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user can take the task into work.</summary>
    public bool CanStart
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user can mark the task done.</summary>
    public bool CanComplete
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what marking the task done does: closes it, sends it to a check or accepts it.</summary>
    public string CompleteText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the user can send the task back after a check.</summary>
    public bool CanReturn
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user can open the task again.</summary>
    public bool CanReopen
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user can give the task to somebody else.</summary>
    public bool CanHandOver
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the task is from the device, why a change failed, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a change is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            foreach (var command in new[] { StartCommand, CompleteCommand, ReopenCommand, ReturnCommand, HandOverCommand, CommentCommand })
                command.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that takes the task into work.</summary>
    public Command StartCommand { get; }

    /// <summary>Gets the command that marks the task done.</summary>
    public Command CompleteCommand { get; }

    /// <summary>Gets the command that opens the task again.</summary>
    public Command ReopenCommand { get; }

    /// <summary>Gets the command that sends the task back after a check.</summary>
    public Command ReturnCommand { get; }

    /// <summary>Gets the command that gives the task to somebody else.</summary>
    public Command HandOverCommand { get; }

    /// <summary>Gets the command that sends the comment.</summary>
    public Command CommentCommand { get; }

    /// <summary>Gets the command that opens what the task is about.</summary>
    public Command OpenSubjectCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(TaskParameter, out var value) && value is Guid taskId)
            _taskId = taskId;
        if (query.TryGetValue(ListedParameter, out var listed))
            _listed = listed as ListedTask;
    }

    /// <summary>Reads the task.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var task = await _tasks.ReadAsync(_taskId, CancellationToken.None);
            var profile = (await _session.GetProfileAsync(CancellationToken.None)).Value;
            Show(task.Value, profile.Roles?.Any(role => role is UserRole.Administrator or UserRole.Manager) == true);
            Message = task.IsFromCache
                ? AppTexts.Format("Tasks.Offline", task.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            IsRead = true;
        }
        catch (Exception exception) when (!IsRead && _listed is not null && exception is (HttpRequestException or TaskCanceledException))
        {
            // A task that was never opened with a network shows what the list says, enough to mark it done.
            Show(_listed!.ToDetails(), isOffice: false);
            Message = AppTexts.Get("Task.OnlyListed");
            IsRead = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private void Show(StaffTaskDetails task, bool isOffice)
    {
        _task = task;
        var culture = CultureInfo.CurrentCulture;
        var now = _timeProvider.GetLocalNow();
        var today = _timeProvider.Today();
        Title = task.Title ?? string.Empty;
        Description = task.Description ?? string.Empty;
        (Due, DueTone) = TaskTexts.DueOf(task.Status, task.DueAtUtc, now);
        (Status, StatusTone) = TaskTexts.StatusOf(task.Status);
        (Priority, PriorityTone) = task.Priority is TaskPriority.High or TaskPriority.Urgent
            ? TaskTexts.PriorityOf(task.Priority)
            : (null, StatusTone.Neutral);
        Assignee = task.AssigneeName ?? string.Empty;
        Subject = task.SubjectName;
        OpensSubject = task.Subject?.Kind switch
        {
            EntityKind.Vehicle => true,
            EntityKind.Lead => isOffice,
            _ => false
        };
        Origin = LessonTexts.DetailsOf(
            task.CreatedAtUtc is { } created
                ? AppTexts.Format(
                    "Task.Created", created.ToLocalTime().ToString("g", culture), task.CreatedByName ?? AppTexts.Get("Task.System"))
                : null,
            task.Recurrence is null or TaskRecurrence.None ? null : TaskTexts.RecurrenceOf(task.Recurrence),
            task.Watchers is { Count: > 0 } watchers
                ? AppTexts.Format("Task.Watchers", string.Join(", ", watchers.Select(watcher => PracticeTexts.ShortName(watcher.Name))))
                : null,
            task.CompletedAtUtc is { } completed
                ? AppTexts.Format("Task.Completed", completed.ToLocalTime().ToString("g", culture))
                : null);
        Comments =
        [
            .. (task.Comments ?? []).Select((comment, index) => new TaskComment(
                comment.AuthorName ?? string.Empty,
                comment.Text ?? string.Empty,
                LessonTexts.DetailsOf(PracticeTexts.ShortName(comment.AuthorName), WhenOf(comment.WrittenAtUtc, today)),
                index > 0))
        ];
        ShowRights(task, isOffice);
    }

    private void ShowRights(StaffTaskDetails task, bool isOffice)
    {
        var mayWork = task.Rights?.MayWork == true;
        var mayReview = task.Rights?.MayReview == true;
        var isOpen = task.Status is StaffTaskStatus.New or StaffTaskStatus.InProgress;
        var isChecked = task.Status == StaffTaskStatus.OnReview && mayReview;
        CanStart = mayWork && task.Status == StaffTaskStatus.New;
        CanComplete = (mayWork && isOpen) || isChecked;
        CompleteText = isChecked ? AppTexts.Get("Task.Accept")
            : task.NeedsReview == true && !mayReview ? AppTexts.Get("Task.ToReview")
            : AppTexts.Get("Task.Complete");
        CanReturn = isChecked;
        CanReopen = mayWork && task.Status == StaffTaskStatus.Done;
        CanHandOver = isOffice && task.Rights?.MayEdit == true && task.Status != StaffTaskStatus.Done;
    }

    private static string WhenOf(DateTimeOffset? writtenAt, DateOnly today)
    {
        if (writtenAt?.ToLocalTime().DateTime is not { } written)
            return string.Empty;

        var time = written.ToString("t", CultureInfo.CurrentCulture);
        var day = DateOnly.FromDateTime(written);

        return day == today ? time : $"{DayTexts.Of(day, today)}, {time}";
    }

    // A task is marked done through the queue; the page then closes, as there is nothing more to do with it.
    private async Task CompleteAsync()
    {
        IsBusy = true;
        Message = null;
        try
        {
            var result = await _synchronizer.SubmitAsync(new CompleteStaffTask(_taskId), CancellationToken.None);
            if (result.Rejected == 0)
            {
                await Shell.Current.GoToAsync("..");

                return;
            }

            await LoadAsync();
            Message = AppTexts.Get("Tasks.NotCompleted");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReturnAsync()
    {
        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Task.Return"),
            AppTexts.Get("Task.ReturnReason"),
            AppTexts.Get("Task.Return"),
            AppTexts.Get("Common.Cancel"),
            maxLength: 1000);
        if (reason is not null)
        {
            await ChangeAsync(token => _tasks.ReturnAsync(
                _taskId, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), token));
        }
    }

    private async Task HandOverAsync()
    {
        List<StaffItem> staff;
        try
        {
            staff =
            [
                .. (await _tasks.ReadStaffAsync(CancellationToken.None)).Value
                    .Where(person => person.Id is not null && person.Id != _task?.AssigneeId)
            ];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);

            return;
        }

        var chosen = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("Task.HandOverTo"), AppTexts.Get("Common.Cancel"), null, [.. staff.Select(person => person.Name ?? string.Empty)]);
        if (staff.Find(person => person.Name == chosen)?.Id is { } assigneeId)
            await ChangeAsync(token => _tasks.HandOverAsync(_taskId, assigneeId, token));
    }

    private async Task CommentAsync()
    {
        if (string.IsNullOrWhiteSpace(Comment))
            return;

        var text = Comment.Trim();
        if (await ChangeAsync(token => _tasks.CommentAsync(_taskId, text, token)))
            Comment = string.Empty;
    }

    private Task OpenSubjectAsync() => _task?.Subject switch
    {
        { Kind: EntityKind.Vehicle, Id: { } vehicleId } => Routes.OpenAsync(
            Routes.Vehicle, new Dictionary<string, object> { [VehicleViewModel.VehicleParameter] = vehicleId }),
        { Kind: EntityKind.Lead, Id: { } leadId } => Routes.OpenAsync(
            Routes.Lead, new Dictionary<string, object> { [LeadViewModel.LeadParameter] = leadId }),
        _ => Task.CompletedTask
    };

    private async Task<bool> ChangeAsync(Func<CancellationToken, Task> change)
    {
        IsBusy = true;
        Message = null;
        try
        {
            await change(CancellationToken.None);
            await LoadAsync();

            return true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);

            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
