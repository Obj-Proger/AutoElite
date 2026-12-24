using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page with the booked lessons that cannot take place as planned, because the car is in repair or the
/// instructor is away. For each one the page looks for a free car or instructor at the same time; the office gives it to
/// the lesson, moves the lesson itself, or asks the student to choose another time. The hours do not burn.
/// </summary>
public sealed class LessonsToMoveViewModel : ViewModel
{
    // How many lessons are looked for a replacement at the same time.
    private const int SearchesAtOnce = 4;

    private readonly LessonReplacements _replacements;
    private readonly UserSession _session;
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<LessonToMoveEntry> _read = [];
    private Cause _cause;

    /// <summary>Initializes a new instance of the <see cref="LessonsToMoveViewModel"/> class.</summary>
    /// <param name="replacements">The lessons to move and what suits them.</param>
    /// <param name="session">The session of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public LessonsToMoveViewModel(LessonReplacements replacements, UserSession session, TimeProvider timeProvider)
    {
        _replacements = replacements;
        _session = session;
        _timeProvider = timeProvider;
        Choices =
        [
            Choice(AppTexts.Get("ToMove.All"), Cause.All),
            Choice(AppTexts.Get("ToMove.Vehicle"), Cause.Vehicle),
            Choice(AppTexts.Get("ToMove.Instructor"), Cause.Instructor)
        ];
        Choices[0].IsChosen = true;
    }

    // What a lesson lacks.
    private enum Cause
    {
        All,
        Vehicle,
        Instructor
    }

    /// <summary>Gets the choice of the lessons by what they lack.</summary>
    public IReadOnlyList<ChoiceEntry> Choices { get; }

    /// <summary>Gets the lessons shown.</summary>
    public IReadOnlyList<LessonToMoveEntry> Items
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasItems));
        }
    } = [];

    /// <summary>Gets a value indicating whether there are lessons to show.</summary>
    public bool HasItems => Items.Count > 0;

    /// <summary>Gets that every lesson takes place as planned, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the lessons could not be read or changed, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what was just done, or <see langword="null"/>.</summary>
    public string? Done
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a change is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Reads the lessons and looks for what suits them.</summary>
    /// <returns>A task that completes when each lesson shows what was found.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var canManage = await _session.HoldsAsync(Permission.ManageDrivingBookings, CancellationToken.None);
            var lessons = await _replacements.ReadAsync(CancellationToken.None);
            var today = _timeProvider.Today();
            var entries = lessons.Value
                .Where(item => item.Lesson?.Slot is { Id: not null, StartUtc: not null })
                .OrderBy(item => item.Lesson!.Slot!.StartUtc)
                .Select(item => EntryOf(item, canManage, today))
                .ToList();
            _read = entries;
            Notice = lessons.IsFromCache
                ? AppTexts.Format("Fleet.Offline", lessons.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            Show();
            if (lessons.IsFromCache || !canManage)
                return;

            entries.ForEach(entry => entry.ShowSearch(AppTexts.Get("ToMove.Searching")));
            foreach (var part in entries.Chunk(SearchesAtOnce))
                await Task.WhenAll(part.Select(SearchAsync));
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private ChoiceEntry Choice(string name, Cause cause) => new()
    {
        Name = name,
        ChooseCommand = new Command(() =>
        {
            _cause = cause;
            for (var index = 0; index < Choices.Count; index++)
                Choices[index].IsChosen = index == (int)cause;
            Show();
        })
    };

    private static bool Belongs(LessonToMoveEntry entry, Cause cause) => cause switch
    {
        Cause.Vehicle => entry.Item.VehicleObstacle is not null,
        Cause.Instructor => entry.Item.InstructorObstacle is not null,
        _ => true
    };

    private void Show()
    {
        for (var index = 0; index < Choices.Count; index++)
            Choices[index].Count = _read.Count(entry => Belongs(entry, (Cause)index)).ToString(CultureInfo.CurrentCulture);
        Items = [.. _read.Where(entry => Belongs(entry, _cause))];
        EmptyText = Items.Count == 0 ? AppTexts.Get("ToMove.Empty") : null;
    }

    private LessonToMoveEntry EntryOf(LessonToMoveItem item, bool canManage, DateOnly today)
    {
        var slot = item.Lesson!.Slot!;
        var start = slot.StartUtc!.Value;
        var student = item.Lesson.Booking?.StudentName ?? string.Empty;
        var request = item.Lesson.Booking?.ContractId is { } contractId
            ? new MoveLessonRequest(
                slot.Id!.Value,
                contractId,
                student,
                LessonTexts.DetailsOf(LessonTexts.TimeOf(start, slot.EndUtc ?? start), slot.InstructorName, slot.VehicleName),
                slot.Category,
                slot.Transmission)
            : null;
        LessonToMoveEntry? entry = null;
        entry = new LessonToMoveEntry
        {
            Item = item,
            When = LessonTexts.StartOf(start),
            Details = LessonTexts.DetailsOf([PracticeTexts.ShortName(student), .. ObstaclesOf(item, today)]),
            Request = request,
            CanManage = canManage,
            ReplaceCommand = new Command(async () => await ReplaceAsync(entry!)),
            MoveCommand = new Command(async () => await OfferTimeAsync(entry!))
        };

        return entry;
    }

    private static IEnumerable<string> ObstaclesOf(LessonToMoveItem item, DateOnly today)
    {
        var car = item.Lesson?.Slot?.VehicleName ?? string.Empty;
        if (item.VehicleObstacle is { } vehicle)
        {
            yield return vehicle switch
            {
                VehicleObstacle.InRepair when item.VehicleBackOn is not null =>
                    AppTexts.Format("ToMove.InRepairUntil", car, DayTexts.Of(item.VehicleBackOn, today)),
                VehicleObstacle.InRepair => AppTexts.Format("ToMove.InRepair", car),
                VehicleObstacle.InsuranceExpired => AppTexts.Format("ToMove.NoInsurance", car),
                _ => AppTexts.Format("ToMove.OutOfService", car)
            };
        }

        if (item.InstructorObstacle is { } instructor)
        {
            var name = PracticeTexts.ShortName(item.Lesson?.Slot?.InstructorName);

            yield return instructor == InstructorObstacle.LicenceExpired ? AppTexts.Format("ToMove.NoLicence", name)
                : item.InstructorBackOn is null ? AppTexts.Format("ToMove.Away", name)
                : AppTexts.Format("ToMove.AwayUntil", name, DayTexts.Of(item.InstructorBackOn, today));
        }
    }

    // Finds a car, an instructor or both, by what the lesson lacks.
    private async Task SearchAsync(LessonToMoveEntry entry)
    {
        var slotId = entry.Item.Lesson!.Slot!.Id!.Value;
        VehicleItem? vehicle = null;
        ReplacementInstructorItem? instructor = null;
        try
        {
            if (entry.Item.VehicleObstacle is not null)
                vehicle = await _replacements.FindVehicleAsync(slotId, CancellationToken.None);
            if (entry.Item.InstructorObstacle is not null)
                instructor = await _replacements.FindInstructorAsync(slotId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The lesson is shown without a replacement; the office may still move it.
        }

        var isComplete = (entry.Item.VehicleObstacle is null || vehicle is not null)
            && (entry.Item.InstructorObstacle is null || instructor?.Instructor is not null);
        var fit = LessonTexts.DetailsOf(
            vehicle is null ? null : AppTexts.Format("ToMove.VehicleFree", FleetTexts.NameOf(vehicle), vehicle.Plate ?? string.Empty),
            instructor?.Instructor is not { } person ? null
                : instructor.IsStandIn == true ? AppTexts.Format("ToMove.StandInFree", PracticeTexts.ShortName(person.Name))
                : AppTexts.Format("ToMove.InstructorFree", PracticeTexts.ShortName(person.Name)));
        entry.ShowFit(vehicle, instructor?.Instructor, isComplete ? fit : AppTexts.Get("ToMove.NoneFits"), isComplete);
    }

    private async Task ReplaceAsync(LessonToMoveEntry entry)
    {
        var student = PracticeTexts.ShortName(entry.Item.Lesson?.Booking?.StudentName);
        await ChangeAsync(
            token => _replacements.ReplaceAsync(entry.Item.Lesson!.Slot!, entry.Vehicle?.Id, entry.Instructor?.Id, token),
            AppTexts.Format("ToMove.Replaced", student));
    }

    // Another time is chosen by the office, or by the student, who is asked to; either way the hours do not burn.
    private async Task OfferTimeAsync(LessonToMoveEntry entry)
    {
        if (IsBusy || entry.Request is not { } request)
            return;

        var choose = AppTexts.Get("ToMove.ChooseTime");
        var ask = AppTexts.Get("ToMove.AskStudent");
        var chosen = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("ToMove.OtherTime"), AppTexts.Get("Common.Cancel"), null, choose, ask);
        if (chosen == choose)
        {
            await Routes.OpenAsync(Routes.MoveLesson, new Dictionary<string, object> { [MoveLessonViewModel.LessonParameter] = request });
        }
        else if (chosen == ask)
        {
            var reason = await Shell.Current.DisplayPromptAsync(
                ask,
                AppTexts.Get("ToMove.AskText"),
                AppTexts.Get("ToMove.AskSubmit"),
                AppTexts.Get("Common.Cancel"),
                maxLength: 300,
                initialValue: AppTexts.Get("ToMove.DefaultReason"));
            if (!string.IsNullOrWhiteSpace(reason))
            {
                await ChangeAsync(
                    token => _replacements.ReleaseAsync(request.SlotId, reason.Trim(), token),
                    AppTexts.Format("ToMove.Asked", PracticeTexts.ShortName(request.StudentName)));
            }
        }
    }

    private async Task ChangeAsync(Func<CancellationToken, Task> change, string done)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        (Notice, Done) = (null, null);
        try
        {
            await change(CancellationToken.None);
            Done = done;
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
