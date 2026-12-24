using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Booking a student on a free practice slot. The office searches for any student and books their active contract for the
/// category and the gearbox of the vehicle; an instructor chooses among their own students and those without an
/// instructor whom the vehicle fits. A lesson over the limits of the school, which hold students back, can still be
/// booked after a warning. Booking needs the network.
/// </summary>
public sealed class BookStudentViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="BookStudentRequest"/>.</summary>
    public const string SlotParameter = "slot";

    private readonly StudentDirectory _directory;
    private readonly PracticeBook _practice;
    private BookStudentRequest? _request;
    private IReadOnlyList<LessonRow> _all = [];

    /// <summary>Initializes a new instance of the <see cref="BookStudentViewModel"/> class.</summary>
    /// <param name="directory">The students of the school.</param>
    /// <param name="search">The search of a student for the office.</param>
    /// <param name="practice">The students of an instructor, and the booking.</param>
    public BookStudentViewModel(StudentDirectory directory, StudentSearch search, PracticeBook practice)
    {
        ArgumentNullException.ThrowIfNull(search);
        _directory = directory;
        _practice = practice;
        Search = search;
        Search.Chosen = BookFoundAsync;
    }

    /// <summary>Gets the search of a student, for the office.</summary>
    public StudentSearch Search { get; }

    /// <summary>Gets a value indicating whether an instructor books one of their students, rather than the office any.</summary>
    public bool IsOwn
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsOffice));
        }
    }

    /// <summary>Gets a value indicating whether the office books, by searching among all the students.</summary>
    public bool IsOffice => !IsOwn;

    /// <summary>Gets when, with whom, on what and where the lesson is.</summary>
    public string Summary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the comment that the student sees.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the part of a name by which an instructor narrows the list.</summary>
    public string Filter
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                ShowStudents();
        }
    } = string.Empty;

    /// <summary>Gets the students an instructor can book, their own first.</summary>
    public IReadOnlyList<LessonRow> Students
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets that there is nobody to book, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the student could not be booked, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student is being booked.</summary>
    public bool IsBusy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(SlotParameter, out var value) || value is not BookStudentRequest { Slot: { } slot } request)
            return;

        _request = request;
        IsOwn = request.IsOwn;
        Summary = LessonTexts.DetailsOf(
            slot is { StartUtc: { } start, EndUtc: { } end } ? LessonTexts.TimeOf(start, end) : null,
            IsOwn ? null : slot.InstructorName,
            slot.VehicleName,
            slot.PlaceName);
        Message = null;
    }

    /// <summary>Reads the students to choose from.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        if (IsOffice)
        {
            await Search.SearchNowAsync();

            return;
        }

        try
        {
            var mine = (await _practice.ReadStudentsAsync(withoutInstructor: false, CancellationToken.None)).Value;
            var free = (await _practice.ReadStudentsAsync(withoutInstructor: true, CancellationToken.None)).Value;
            _all =
            [
                .. mine.Where(Fits).Select(student => RowOf(student, isMine: true)),
                .. free.Where(Fits).Select(student => RowOf(student, isMine: false))
            ];
            ShowStudents();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    // Whether the vehicle of the slot is what the student learns to drive.
    private bool Fits(PracticeStudentItem student) =>
        student.ContractId is not null
        && _request?.Slot is { } slot
        && (slot.Category is null || student.Category == slot.Category)
        && (slot.Transmission is null || student.Transmission == slot.Transmission);

    private LessonRow RowOf(PracticeStudentItem student, bool isMine) => new()
    {
        Icon = "user",
        Tone = isMine ? StatusTone.Accent : StatusTone.Neutral,
        Title = student.StudentName ?? string.Empty,
        Subtitle = LessonTexts.DetailsOf(
            AppTexts.Format("Practice.DrivenOf", PracticeTexts.Number(student.DrivenHours), PracticeTexts.Number(student.PlannedHours)),
            isMine ? null : AppTexts.Get("Practice.NoInstructor")),
        Time = string.Empty,
        Day = string.Empty,
        Command = new Command(async () => await RunAsync(() => BookAsync(student.ContractId!.Value, student.StudentName ?? string.Empty)))
    };

    private void ShowStudents()
    {
        var filter = Filter.Trim();
        Students = filter.Length == 0
            ? _all
            : [.. _all.Where(student => student.Title.Contains(filter, StringComparison.CurrentCultureIgnoreCase))];
        EmptyText = Students.Count > 0 ? null : AppTexts.Get("BookStudent.Nobody");
    }

    // The contract a booking is for: the only one that fits, or the one the office chooses.
    private static async Task<ContractDetails?> ChooseAsync(List<ContractDetails> contracts)
    {
        if (contracts.Count == 1)
            return contracts[0];

        string[] labels = [.. contracts.Select(contract => LessonTexts.DetailsOf(contract.Number, contract.CourseName))];
        var choice = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("BookStudent.ChooseContract"), AppTexts.Get("Common.Cancel"), null, labels);
        var index = Array.IndexOf(labels, choice);

        return index >= 0 ? contracts[index] : null;
    }

    private Task BookFoundAsync(Guid studentId, string name) => RunAsync(async () =>
    {
        var slot = _request!.Slot;
        var card = (await _directory.ReadCardAsync(studentId, CancellationToken.None)).Value;
        List<ContractDetails> fitting =
        [
            .. (card.Contracts ?? [])
                .Select(item => item?.Contract)
                .OfType<ContractDetails>()
                .Where(contract => contract.Id is not null
                    && contract.Status == ContractStatus.Active
                    && (slot.Category is null || contract.Category == slot.Category)
                    && (slot.Transmission is null || contract.Transmission == slot.Transmission))
        ];
        if (fitting.Count == 0)
        {
            Message = AppTexts.Format("BookStudent.NoContract", name);

            return;
        }

        if (await ChooseAsync(fitting) is { Id: { } contractId })
            await BookAsync(contractId, name);
    });

    // Asks once more, telling which limit of the school the lesson goes past, and books.
    private async Task BookAsync(Guid contractId, string name)
    {
        var slot = _request!.Slot;
        var question = AppTexts.Format("BookStudent.Confirm", name, Summary);
        if (await _practice.ReadBookingNoticeAsync(contractId, slot, CancellationToken.None) is { } notice)
            question = string.Join(Environment.NewLine + Environment.NewLine, question, notice, AppTexts.Get("BookStudent.OverLimit"));

        var isConfirmed = await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("BookStudent.ConfirmTitle"), question, AppTexts.Get("BookStudent.Book"), AppTexts.Get("Common.Cancel"));
        if (!isConfirmed)
            return;

        await _practice.BookAsync(
            slot.Id!.Value, contractId, string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(), CancellationToken.None);
        await Shell.Current.GoToAsync("..");
    }

    private async Task RunAsync(Func<Task> booking)
    {
        if (IsBusy || _request is null)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await booking();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
