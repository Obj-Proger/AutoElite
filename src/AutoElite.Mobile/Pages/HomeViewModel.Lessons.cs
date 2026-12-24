using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The lessons on the page of today, those of a student, of a driving instructor or of a theory instructor, read for
/// the next weeks; <see cref="LessonEntries"/> makes them with what the user can do with them, and
/// <see cref="TodayCards"/> the highlighted card of the next one and the rows of the following ones. A student also
/// sees the window held for them, their practice, the skills opened for them, the theory and the debt of their active
/// contract.
/// </summary>
public sealed partial class HomeViewModel
{
    // The lessons after the next one that the page shows; the schedule has the rest.
    private const int RowCount = 5;

    // The free slots of an instructor are counted for this many days ahead.
    private static readonly TimeSpan _week = TimeSpan.FromDays(7);

    // The next lesson in its card, the following ones as rows, without the free windows, which are only counted, and the
    // figures of the day of an instructor.
    private void ShowLessons()
    {
        var now = _timeProvider.GetUtcNow();
        var next = TodayCards.NextOf(Lessons, now);
        Next = next is null ? null : TodayCards.CardOf(next, now);
        Rows =
        [
            .. Lessons.Where(lesson => lesson != next && lesson.End > now && lesson.Category != ScheduleCategory.Free)
                .Take(RowCount)
                .Select(lesson => TodayCards.RowOf(lesson, now))
        ];

        var culture = CultureInfo.CurrentCulture;
        var today = now.ToLocalTime().Date;
        var ofDay = Lessons
            .Where(lesson => lesson.Start.ToLocalTime().Date == today
                && lesson.Category is ScheduleCategory.Driving or ScheduleCategory.Theory or ScheduleCategory.Inactive)
            .ToList();
        var held = ofDay.Count(lesson => lesson.IsDone || (lesson.Category == ScheduleCategory.Theory && lesson.End <= now));
        LessonsHeld = held.ToString(culture);
        LessonsOfDay = ofDay.Count == 0 ? AppTexts.Get("Today.NoLessons") : AppTexts.Format("Today.OfHeld", ofDay.Count);
        DayProgress = ofDay.Count > 0 ? (double)held / ofDay.Count : 0;
        FreeSlots = Lessons
            .Count(lesson => lesson.Category == ScheduleCategory.Free && lesson.Start > now && lesson.Start - now < _week)
            .ToString(culture);
    }

    // The next driving lesson with its place, unless the highlighted card shows it already, as the card of the practice.
    private void ShowDriving()
    {
        var now = _timeProvider.GetUtcNow();
        var next = TodayCards.NextOf(Lessons, now);
        var driving = Lessons.FirstOrDefault(lesson => lesson.Category == ScheduleCategory.Driving && lesson.Start > now && !lesson.IsDone);
        _driving = driving;
        HasDriving = driving is not null && driving != next;
        DrivingWhen = driving?.Start.ToLocalTime().ToString("ddd d MMMM, HH:mm", CultureInfo.CurrentCulture) ?? string.Empty;
        DrivingWith = LessonTexts.DetailsOf(driving?.Title, driving?.Details);
        DrivingPlace = driving?.Address;
    }

    // The window held for the student, the hours of their practice and the grades of the skills opened for them.
    private async Task ShowPracticeAsync(Guid contractId)
    {
        try
        {
            var practice = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value;
            Offered = OfferedWindow.Of(practice, _practice, _timeProvider.GetUtcNow(), LoadAsync);
            var (planned, driven) = (practice.Hours?.Planned ?? 0, practice.Hours?.Driven ?? 0);
            DrivenHours = AppTexts.Format("Practice.DrivenOf", PracticeTexts.Number(driven), PracticeTexts.Number(planned));
            DrivingProgress = planned > 0 ? Math.Clamp(driven / planned, 0, 1) : 0;
            BurnedHours = practice.Hours?.Burned is > 0 and var burned
                ? AppTexts.Format("Missed.Burned", PracticeTexts.Number(burned))
                : null;
            Skills = SkillEntry.GradedOf((await _practice.ReadSkillsAsync(contractId, CancellationToken.None)).Value);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The practice is shown once it can be read.
        }
    }

    // The hours driven, the theory attended and the debt of the active contract of a student; without a network the
    // last figures stay.
    private async Task ShowContractAsync()
    {
        try
        {
            var contracts = (await _contracts.ReadContractsAsync(CancellationToken.None)).Value;
            if (contracts.FirstOrDefault(contract => contract.Status == ContractStatus.Active) is not { Id: { } contractId })
            {
                HasContract = false;
                HasDebt = false;
                Offered = null;
                Skills = [];

                return;
            }

            var contract = (await _contracts.ReadDetailsAsync(contractId, CancellationToken.None)).Value;
            var culture = CultureInfo.CurrentCulture;
            TheoryAttended = (contract.AttendedTheoryLessons ?? 0).ToString(culture);
            TheoryUnit = AppTexts.Get("Today.Attended");
            TheoryProgress = 0;
            TheoryDebt = [];
            HasContract = true;
            await ShowPracticeAsync(contractId);
            await ShowTheoryAsync(contractId);

            var debt = contract.DebtAmount ?? 0;
            Debt = AppTexts.Format("Today.Debt", ContractsViewModel.MoneyOf(debt, contract.Currency));
            DebtContract = AppTexts.Format("Today.Contract", contract.Number);
            HasDebt = debt > 0;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The figures are shown once the contract can be read.
        }
    }

    // The academic hours of theory that count and the topics missed, when the course plans its theory in topics.
    private async Task ShowTheoryAsync(Guid contractId)
    {
        try
        {
            var theory = (await _theory.ReadAsync(contractId, CancellationToken.None)).Value;
            if (theory.Topics is not { Count: > 0 } topics)
                return;

            var planned = theory.PlannedHours ?? 0;
            var counted = theory.CountedHours ?? 0;
            TheoryAttended = counted.ToString(CultureInfo.CurrentCulture);
            TheoryUnit = AppTexts.Format("MyTheory.OfHours", TheoryTexts.Hours(planned));
            TheoryProgress = planned == 0 ? 0 : Math.Clamp((double)counted / planned, 0, 1);
            TheoryDebt =
            [
                .. topics.Where(topic => topic is { State: TopicState.Missed, TopicId: not null }).Select(topic => new TopicEntry
                {
                    Icon = "circle-x",
                    Tone = Controls.StatusTone.Danger,
                    Title = topic.Title ?? string.Empty,
                    Caption = AppTexts.Format("MyTheory.MissedNotCounted", TheoryTexts.Hours(topic.MissedHours)),
                    Open = new Command(async () => await Routes.OpenAsync(
                        Routes.TheoryTopic,
                        new Dictionary<string, object>
                        {
                            [TopicViewModel.TopicParameter] = new TopicRequest(contractId, topic.TopicId!.Value, topic.Title ?? string.Empty)
                        }))
                })
            ];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the programme the tile counts the lessons attended.
        }
    }

    // Adds the lessons of the student and gives when they were read, if they come from the device.
    private async Task<DateTimeOffset?> LoadStudentLessonsAsync(List<ScheduleEntry> entries, HashSet<Guid> waitingSlots)
    {
        StudentLessons lessons;
        try
        {
            lessons = await _schedule.ReadAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Never read on this device and no network: the page shows these lessons once it can read them.
            return null;
        }

        entries.AddRange(lessons.Driving.Value.Select(lesson => _entries.StudentDriving(lesson, waitingSlots)).OfType<ScheduleEntry>());
        entries.AddRange(lessons.Theory.Value.Select(LessonEntries.StudentTheory).OfType<ScheduleEntry>());

        return Earliest(
            lessons.Driving.IsFromCache ? lessons.Driving.SavedAt : null,
            lessons.Theory.IsFromCache ? lessons.Theory.SavedAt : null);
    }

    // Adds the slots of the driving instructor and gives when they were read, if they come from the device.
    private async Task<DateTimeOffset?> LoadInstructorLessonsAsync(List<ScheduleEntry> entries, HashSet<Guid> waitingSlots)
    {
        Cached<IReadOnlyList<DrivingScheduleItem>> slots;
        try
        {
            slots = await _instructorSchedule.ReadDrivingAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }

        entries.AddRange(slots.Value.Select(slot => _entries.DrivingSlot(slot, waitingSlots)).OfType<ScheduleEntry>());
        if (!slots.IsFromCache)
            _toPrepare = ContractsToRecord(slots.Value);

        return slots.IsFromCache ? slots.SavedAt : null;
    }

    // The contracts whose lessons the instructor records today and tomorrow, whose skills and notes the device keeps, so
    // that a lesson is completed without a network too.
    private List<Guid> ContractsToRecord(IReadOnlyList<DrivingScheduleItem> slots)
    {
        var until = _timeProvider.GetUtcNow().AddDays(2);

        return
        [
            .. slots.Where(item => item.Slot?.StartUtc < until && item.Booking?.Status == DrivingBookingStatus.Active)
                .Select(item => item.Booking?.ContractId)
                .OfType<Guid>()
                .Distinct()
        ];
    }

    // Adds the theory lessons of the theory instructor and gives when they were read, if they come from the device.
    private async Task<DateTimeOffset?> LoadTheoryInstructorLessonsAsync(List<ScheduleEntry> entries, HashSet<Guid> waiting)
    {
        Cached<IReadOnlyList<TheoryLessonItem>> lessons;
        try
        {
            lessons = await _instructorSchedule.ReadTheoryAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }

        entries.AddRange(lessons.Value.Select(lesson => _entries.TheoryLesson(lesson, waiting)).OfType<ScheduleEntry>());

        return lessons.IsFromCache ? lessons.SavedAt : null;
    }
}
