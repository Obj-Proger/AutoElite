using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Makes the cards of the lessons, with what the user can do with them, for the home page and the schedule: the lessons
/// of a student, whose driving booking can be cancelled before the lesson and rated after it, and the free slots they
/// can book; the practice slots of a driving instructor, who books a student on a free one, cancels a booking before
/// the lesson and completes it or records that the student did not come once it has started, and withdraws a slot that
/// has not started; the theory lessons of a theory instructor, who moves or cancels a lesson before it starts and marks the attendance once it has
/// started; and the slots and theory lessons of every instructor for a manager, who books a student on a free slot and
/// cancels a booking before the lesson. Recording a lesson and rating it go through the offline queue; booking,
/// cancelling, withdrawing and moving need the network, since others may take the time meanwhile; a lesson with a change that waits to be sent shows it and offers
/// nothing more until it is sent. After a change, <see cref="Changed"/> reads the page again.
/// </summary>
/// <param name="synchronizer">Sends the actions, at once or once the API can be reached.</param>
/// <param name="offers">Withdraws the slots of a driving instructor.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class LessonEntries(
    OfflineSynchronizer synchronizer, SlotOffers offers, TimeProvider timeProvider)
{
    private const int MaxNoteLength = 2000;

    /// <summary>Gets or sets what reads the page again after a change.</summary>
    public Func<Task>? Changed { get; set; }

    /// <summary>Gives the slot or the theory lesson a waiting action is about, so that its lesson shows the change waiting.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The slot or the lesson, or <see langword="null"/> for an action about neither.</returns>
    public static Guid? SubjectOf(OfflineAction action) =>
        action switch
        {
            BookDrivingSlot booking => booking.SlotId,
            CancelDrivingBooking cancellation => cancellation.SlotId,
            MarkDrivingNoShow noShow => noShow.SlotId,
            CompleteDrivingLesson completion => completion.SlotId,
            MarkTheoryAttendance attendance => attendance.LessonId,
            RateDrivingLesson rating => rating.SlotId,
            _ => null
        };

    /// <summary>Makes the card of a theory lesson of a student.</summary>
    /// <param name="item">The lesson with the attendance of the student.</param>
    /// <returns>The card, or <see langword="null"/> for a lesson without its times.</returns>
    public static ScheduleEntry? StudentTheory(StudentTheoryLessonItem item)
    {
        if (item is not { Lesson: { StartUtc: { } start, EndUtc: { } end } lesson })
            return null;

        // An online lesson the student may join opens its link from the card; the link comes once the school lets them in.
        var actions = new List<EntryAction>();
        if (lesson.Status != TheoryLessonStatus.Cancelled && item.IsPresent is null
            && Uri.TryCreate(item.JoinUrl, UriKind.Absolute, out var link))
        {
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Join"),
                new Command(async () => await Browser.Default.OpenAsync(link, BrowserLaunchMode.External)),
                IsMain: true));
        }

        return new ScheduleEntry
        {
            Kind = lesson.Format == LessonFormat.Online ? AppTexts.Get("Lesson.TheoryOnline") : AppTexts.Get("Lesson.Theory"),
            Category = lesson.Status == TheoryLessonStatus.Cancelled ? ScheduleCategory.Inactive : ScheduleCategory.Theory,
            Title = TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle),
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(
                lesson.InstructorName,
                item.IsGuest == true ? AppTexts.Format("MyTheory.AsGuest", lesson.GroupName) : lesson.GroupName,
                lesson.Format == LessonFormat.Online ? null : lesson.ClassroomName),
            Actions = actions,
            Status = (lesson.Status, item.IsPresent) switch
            {
                (TheoryLessonStatus.Cancelled, _) => AppTexts.Get("Lesson.Cancelled"),
                (_, true) => AppTexts.Get("Lesson.Attended"),
                (_, false) => AppTexts.Get("Lesson.Absent"),
                (TheoryLessonStatus.Completed, _) => AppTexts.Get("Lesson.Completed"),
                _ => null
            },
            Start = start,
            End = end
        };
    }

    /// <summary>
    /// Makes the card of an exam of a student, an hour long on the schedule, with their result; a theory exam is taken
    /// on the page of the tests.
    /// </summary>
    /// <param name="item">The exam with the result of the student.</param>
    /// <returns>The card, or <see langword="null"/> for an exam without its time.</returns>
    public static ScheduleEntry? StudentExam(StudentExamItem item)
    {
        if (item is not { Exam: { ScheduledAtUtc: { } start } exam })
            return null;

        List<EntryAction> actions = [];
        if (exam.Kind == ExamKind.Theory && exam.Status != ExamStatus.Cancelled)
            actions.Add(new EntryAction(
                AppTexts.Get("Exam.OpenTests"), new Command(async () => await Routes.OpenAsync(Routes.Tests)), IsMain: true));

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Exam.Kind"),
            Category = exam.Status == ExamStatus.Cancelled ? ScheduleCategory.Inactive : ScheduleCategory.Exam,
            Title = ExamTexts.TitleOf(exam),
            Time = LessonTexts.TimeOf(start, start + ExamTexts.LengthOf(exam)),
            Details = exam.GroupName ?? string.Empty,
            Status = exam.Status == ExamStatus.Cancelled
                ? LessonTexts.DetailsOf(AppTexts.Get("Lesson.Cancelled"), exam.CancellationReason)
                : item.Result is { } result ? ExamTexts.ResultOf(result) : null,
            Actions = actions,
            Start = start,
            End = start + ExamTexts.LengthOf(exam)
        };
    }

    /// <summary>Makes the card of an exam an instructor sees, which opens the exam with its members and results.</summary>
    /// <param name="exam">The exam.</param>
    /// <returns>The card, or <see langword="null"/> for an exam without its time.</returns>
    public static ScheduleEntry? Exam(ExamItem exam)
    {
        if (exam is not { Id: { } examId, ScheduledAtUtc: { } start })
            return null;

        var isCancelled = exam.Status == ExamStatus.Cancelled;

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Exam.Kind"),
            Category = isCancelled ? ScheduleCategory.Inactive : ScheduleCategory.Exam,
            Title = ExamTexts.TitleOf(exam),
            Time = LessonTexts.TimeOf(start, start + ExamTexts.LengthOf(exam)),
            Details = LessonTexts.DetailsOf(
                exam.GroupName, exam.ExaminerName is { } examiner ? PracticeTexts.ShortName(examiner) : null),
            Status = isCancelled
                ? LessonTexts.DetailsOf(AppTexts.Get("Lesson.Cancelled"), exam.CancellationReason)
                : AppTexts.Format("Exam.ResultCount", exam.ResultCount ?? 0),
            Actions =
            [
                new EntryAction(
                    AppTexts.Get("Exam.Open"),
                    new Command(async () => await Routes.OpenAsync(
                        Routes.Exam, new Dictionary<string, object> { [ExamViewModel.ExamParameter] = examId })))
            ],
            Start = start,
            End = start + ExamTexts.LengthOf(exam)
        };
    }

    /// <summary>Makes the card of a driving lesson of a student.</summary>
    /// <param name="lesson">The lesson with its booking.</param>
    /// <param name="waiting">The slots and lessons with a change that waits to be sent.</param>
    /// <returns>The card, or <see langword="null"/> for a cancelled booking or a lesson without its times.</returns>
    public ScheduleEntry? StudentDriving(StudentDrivingLessonItem lesson, ISet<Guid> waiting)
    {
        ArgumentNullException.ThrowIfNull(waiting);
        if (lesson is not { Slot: { Id: { } slotId, StartUtc: { } start, EndUtc: { } end } slot, Booking.Status: { } status }
            || status == DrivingBookingStatus.Cancelled)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var isWaiting = waiting.Contains(slotId);
        var actions = new List<EntryAction>();
        var rating = lesson.Booking?.StudentRating;

        // A late cancellation costs what the rules of the school say, which the page of the cancellation tells first.
        if (status == DrivingBookingStatus.Active && start > now && !isWaiting)
        {
            var request = new CancelLessonRequest(slotId, start, end, slot.InstructorName, lesson.Booking?.ContractId, Student: null);
            actions.Add(new EntryAction(AppTexts.Get("Lesson.Cancel"), CancelBookingCommand(request)));
        }

        if (status == DrivingBookingStatus.Completed && rating is null && !isWaiting)
            actions.Add(new EntryAction(AppTexts.Get("Lesson.Rate"), new Command(async () => await RateAsync(slotId)), IsMain: true));

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Lesson.Driving"),
            Category = status == DrivingBookingStatus.NoShow ? ScheduleCategory.Inactive : ScheduleCategory.Driving,
            Title = slot.VehicleName ?? string.Empty,
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(slot.InstructorName, slot.VehiclePlate, slot.PlaceName),
            Address = AddressOf(slot),
            MapLink = slot.PlaceMapLink,
            Line = LessonTexts.DetailsOf(PracticeTexts.ShortName(slot.InstructorName), slot.PlaceName),
            IsDone = status is DrivingBookingStatus.Completed or DrivingBookingStatus.NoShow,
            Status = status switch
            {
                _ when isWaiting => AppTexts.Get("Lesson.Waiting"),
                DrivingBookingStatus.Completed when rating is { } given => AppTexts.Format("Lesson.CompletedRated", given),
                DrivingBookingStatus.Completed => AppTexts.Get("Lesson.Completed"),
                DrivingBookingStatus.NoShow =>
                    LessonTexts.DetailsOf(AppTexts.Get("Lesson.NoShow"), PracticeTexts.ConsequenceOf(lesson.Booking!)),
                _ => null
            },
            Actions = actions,
            Start = start,
            End = end
        };
    }

    /// <summary>
    /// Makes the card of a free slot a student can book, with the contracts that can book it; a student with more than
    /// one chooses the contract first. The slot opens on the page of booking, with until when it is cancelled for free.
    /// </summary>
    /// <param name="slot">The slot.</param>
    /// <param name="contracts">The active contracts that can book the slot.</param>
    /// <param name="waiting">The slots and lessons with a change that waits to be sent.</param>
    /// <returns>The card, or <see langword="null"/> for a slot without its times.</returns>
    public static ScheduleEntry? FreeSlot(DrivingSlotItem slot, IReadOnlyList<ContractListItem> contracts, ISet<Guid> waiting)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(waiting);
        if (slot is not { Id: { } slotId, StartUtc: { } start, EndUtc: { } end })
            return null;

        var isWaiting = waiting.Contains(slotId);
        var actions = new List<EntryAction>();
        if (!isWaiting && contracts.Count > 0)
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Book"), new Command(async () => await OpenBookingAsync(slotId, contracts)), IsMain: true));

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Lesson.FreeSlot"),
            Category = ScheduleCategory.Free,
            Title = slot.VehicleName ?? AppTexts.Get("Lesson.FreeSlot"),
            Heading = AppTexts.Get("Lesson.Free"),
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(slot.InstructorName, slot.VehiclePlate, slot.PlaceName),
            Address = AddressOf(slot),
            MapLink = slot.PlaceMapLink,
            Line = LessonTexts.DetailsOf(PracticeTexts.ShortName(slot.InstructorName), slot.PlaceName),
            Status = isWaiting ? AppTexts.Get("Lesson.Waiting") : null,
            Actions = actions,
            Start = start,
            End = end
        };
    }

    /// <summary>Makes the card of a practice slot of a driving instructor.</summary>
    /// <param name="item">The slot with its booking.</param>
    /// <param name="waiting">The slots and lessons with a change that waits to be sent.</param>
    /// <returns>The card, or <see langword="null"/> for a withdrawn slot or one without its times.</returns>
    public ScheduleEntry? DrivingSlot(DrivingScheduleItem item, ISet<Guid> waiting)
    {
        ArgumentNullException.ThrowIfNull(waiting);
        if (item is not { Slot: { Id: { } slotId, StartUtc: { } start, EndUtc: { } end, Status: { } slotStatus } slot }
            || slotStatus == DrivingSlotStatus.Withdrawn)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var booking = item.Booking;
        var student = booking?.StudentName ?? string.Empty;
        var isWaiting = waiting.Contains(slotId);
        var actions = new List<EntryAction>();
        if (booking?.Status == DrivingBookingStatus.Active && !isWaiting)
        {
            if (start <= now)
            {
                actions.Add(new EntryAction(
                    AppTexts.Get("Lesson.Complete"),
                    new Command(async () => await CompleteAsync(slot, booking)),
                    IsMain: true));
                actions.Add(new EntryAction(
                    AppTexts.Get("Lesson.MarkNoShow"), new Command(async () => await MarkNoShowAsync(slotId))));
            }
            else
            {
                actions.Add(new EntryAction(
                    AppTexts.Get("Lesson.Cancel"),
                    CancelBookingCommand(new CancelLessonRequest(slotId, start, end, slot.InstructorName, booking.ContractId, student))));
            }
        }

        var isBooked = booking is { Status: not DrivingBookingStatus.Cancelled };
        if (!isBooked && slotStatus == DrivingSlotStatus.Available && start > now && !isWaiting)
            actions.Add(BookStudentAction(slot, isOwn: true));

        if (booking is { StudentId: { } studentId, Status: not DrivingBookingStatus.Cancelled })
        {
            var request = new StudentRequest(studentId, student);
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Student"),
                new Command(async () => await Routes.OpenAsync(
                    Routes.Student, new Dictionary<string, object> { [StudentViewModel.StudentParameter] = request }))));
        }

        if (start > now && !isWaiting && slotStatus is DrivingSlotStatus.Available or DrivingSlotStatus.Booked)
        {
            var isBookedNow = booking?.Status == DrivingBookingStatus.Active;
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Withdraw"), new Command(async () => await WithdrawAsync(slotId, isBookedNow))));
        }

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Lesson.Driving"),
            Category = booking?.Status switch
            {
                DrivingBookingStatus.NoShow => ScheduleCategory.Inactive,
                _ when isBooked => ScheduleCategory.Driving,
                _ => ScheduleCategory.Free
            },
            Title = isBooked ? student : AppTexts.Get("Lesson.Free"),
            Heading = isBooked ? student : AppTexts.Get("Lesson.Free"),
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(slot.VehicleName, slot.VehiclePlate, slot.PlaceName, booking?.BookingComment),
            Address = AddressOf(slot),
            MapLink = slot.PlaceMapLink,
            Line = slot.PlaceName ?? string.Empty,
            IsDone = isBooked && booking!.Status != DrivingBookingStatus.Active,
            AwaitsRecord = booking?.Status == DrivingBookingStatus.Active && start <= now && !isWaiting,
            Status = StatusOf(slot, booking, now, isWaiting),
            Actions = actions,
            Start = start,
            End = end
        };
    }

    /// <summary>
    /// Makes the card of a practice slot for a manager or an administrator, who sees the slots of every instructor: a
    /// free slot that has not started books a student, a booking cancels before the lesson, and a booked slot opens the
    /// card of its student.
    /// </summary>
    /// <param name="item">The slot with its booking.</param>
    /// <param name="waiting">The slots and lessons with a change that waits to be sent.</param>
    /// <param name="canBook">Whether the school allows the user to book students and cancel their bookings.</param>
    /// <returns>The card, or <see langword="null"/> for a withdrawn slot or one without its times.</returns>
    public ScheduleEntry? ManagedDrivingSlot(DrivingScheduleItem item, ISet<Guid> waiting, bool canBook)
    {
        ArgumentNullException.ThrowIfNull(waiting);
        if (item is not { Slot: { Id: { } slotId, StartUtc: { } start, EndUtc: { } end, Status: { } slotStatus } slot }
            || slotStatus == DrivingSlotStatus.Withdrawn)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var booking = item.Booking;
        var isBooked = booking is { Status: not DrivingBookingStatus.Cancelled };
        var isWaiting = waiting.Contains(slotId);
        var time = LessonTexts.TimeOf(start, end);
        var actions = new List<EntryAction>();
        if (canBook && !isBooked && slotStatus == DrivingSlotStatus.Available && start > now && !isWaiting)
            actions.Add(BookStudentAction(slot, isOwn: false));

        if (canBook && booking is { Status: DrivingBookingStatus.Active } && start > now && !isWaiting)
        {
            var request = new CancelLessonRequest(
                slotId, start, end, slot.InstructorName, booking.ContractId, booking.StudentName ?? string.Empty);
            actions.Add(new EntryAction(AppTexts.Get("Lesson.Cancel"), CancelBookingCommand(request)));
        }

        if (isBooked && booking!.StudentId is { } studentId)
        {
            var request = new StudentRequest(studentId, booking.StudentName ?? string.Empty);
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Student"),
                new Command(async () => await Routes.OpenAsync(
                    Routes.ManagedStudent, new Dictionary<string, object> { [ManagedStudentViewModel.StudentParameter] = request }))));
        }

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Lesson.Driving"),
            Category = booking?.Status switch
            {
                DrivingBookingStatus.NoShow => ScheduleCategory.Inactive,
                _ when isBooked => ScheduleCategory.Driving,
                _ => ScheduleCategory.Free
            },
            Title = isBooked ? booking!.StudentName ?? string.Empty : AppTexts.Get("Lesson.Free"),
            Heading = isBooked ? booking!.StudentName : AppTexts.Get("Lesson.Free"),
            Time = time,
            Details = LessonTexts.DetailsOf(slot.InstructorName, slot.VehicleName, slot.VehiclePlate, slot.PlaceName),
            Address = AddressOf(slot),
            MapLink = slot.PlaceMapLink,
            Line = LessonTexts.DetailsOf(PracticeTexts.ShortName(slot.InstructorName), slot.PlaceName),
            IsDone = isBooked && booking!.Status != DrivingBookingStatus.Active,
            AwaitsRecord = booking?.Status == DrivingBookingStatus.Active && start <= now && !isWaiting,
            Status = StatusOf(slot, booking, now, isWaiting),
            Actions = actions,
            Start = start,
            End = end,
            Instructor = slot.InstructorId is { } instructorId ? (instructorId, slot.InstructorName ?? string.Empty) : null
        };
    }

    /// <summary>
    /// Makes the card of a theory lesson for a manager or an administrator, who sees the lessons of every group and may
    /// cancel one still ahead; the rest of what is done with a lesson is its instructor's.
    /// </summary>
    /// <param name="lesson">The lesson.</param>
    /// <returns>The card, or <see langword="null"/> for a lesson without its times.</returns>
    public static ScheduleEntry? ManagedTheoryLesson(TheoryLessonItem lesson)
    {
        if (lesson is not { StartUtc: { } start, EndUtc: { } end, Status: { } status })
            return null;

        // The office cancels a lesson still ahead, with the topics after it shifted; the rest is the instructor's.
        List<EntryAction> actions = status == TheoryLessonStatus.Scheduled && start > DateTimeOffset.UtcNow && lesson.Id is { } lessonId
            ? [new EntryAction(
                AppTexts.Get("Lesson.CancelLesson"),
                CancelCommand(new TheoryLessonRequest(
                    start.ToLocalTime(), end.ToLocalTime(), lessonId, LessonTexts.DetailsOf(TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle), lesson.GroupName))))]
            : [];

        return new ScheduleEntry
        {
            Actions = actions,
            Kind = AppTexts.Get("Lesson.Theory"),
            Category = status == TheoryLessonStatus.Cancelled ? ScheduleCategory.Inactive : ScheduleCategory.Theory,
            Title = TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle),
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(lesson.GroupName, lesson.InstructorName),
            Status = status switch
            {
                TheoryLessonStatus.Cancelled => AppTexts.Get("Lesson.Cancelled"),
                TheoryLessonStatus.Completed => AppTexts.Get("Lesson.Completed"),
                _ => null
            },
            Start = start,
            End = end,
            Instructor = lesson.InstructorId is { } instructorId ? (instructorId, lesson.InstructorName ?? string.Empty) : null
        };
    }

    /// <summary>Makes the card of a theory lesson of a theory instructor.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="waiting">The slots and lessons with a change that waits to be sent.</param>
    /// <returns>The card, or <see langword="null"/> for a lesson without its times.</returns>
    public ScheduleEntry? TheoryLesson(TheoryLessonItem lesson, ISet<Guid> waiting)
    {
        ArgumentNullException.ThrowIfNull(waiting);
        if (lesson is not { Id: { } lessonId, StartUtc: { } start, EndUtc: { } end, Status: { } status })
            return null;

        var now = timeProvider.GetUtcNow();
        var isWaiting = waiting.Contains(lessonId);
        var actions = new List<EntryAction>();
        if (status != TheoryLessonStatus.Cancelled && start <= now && !isWaiting)
        {
            var route = string.Create(
                CultureInfo.InvariantCulture, $"{Routes.Attendance}?{AttendanceViewModel.LessonParameter}={lessonId:D}");
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.MarkAttendance"), new Command(async () => await Routes.OpenAsync(route)), IsMain: true));
        }

        if (status == TheoryLessonStatus.Scheduled && start > now && !isWaiting)
        {
            var title = LessonTexts.DetailsOf(TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle), lesson.GroupName);
            var request = new TheoryLessonRequest(start.ToLocalTime(), end.ToLocalTime(), lessonId, title);

            // Before the lesson its attendance cannot be marked, and moving it is what the instructor does with it, so the
            // card offers it at once, beside cancelling, rather than both behind a lone «More».
            actions.Add(new EntryAction(
                AppTexts.Get("Lesson.Move"),
                new Command(async () => await Routes.OpenAsync(
                    Routes.PlanTheory, new Dictionary<string, object> { [PlanTheoryViewModel.LessonParameter] = request })),
                IsMain: true));
            actions.Add(new EntryAction(AppTexts.Get("Lesson.CancelLesson"), CancelCommand(request)));
        }

        return new ScheduleEntry
        {
            Kind = AppTexts.Get("Lesson.Theory"),
            Category = status == TheoryLessonStatus.Cancelled ? ScheduleCategory.Inactive : ScheduleCategory.Theory,
            Title = TheoryTexts.Topics(lesson.TopicTitles, lesson.TopicTitle),
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(lesson.GroupName, lesson.InstructorName),
            Status = status switch
            {
                _ when isWaiting => AppTexts.Get("Lesson.Waiting"),
                TheoryLessonStatus.Cancelled => AppTexts.Get("Lesson.Cancelled"),
                TheoryLessonStatus.Completed => AppTexts.Get("Lesson.Completed"),
                _ => null
            },
            Actions = actions,
            Start = start,
            End = end
        };
    }

    // The place as the maps find it: its address, else its name, which may be typed as an address.
    private static string? AddressOf(DrivingSlotItem slot) =>
        string.IsNullOrWhiteSpace(slot.PlaceAddress) ? slot.PlaceName : slot.PlaceAddress;

    // The state of a slot as the instructor and the office see it: what the lesson came to, or that it is to be recorded.
    private static string? StatusOf(DrivingSlotItem slot, DrivingBookingItem? booking, DateTimeOffset now, bool isWaiting) => booking?.Status switch
    {
        _ when isWaiting => AppTexts.Get("Lesson.Waiting"),
        DrivingBookingStatus.Completed => AppTexts.Format("Lesson.CompletedHours", PracticeTexts.Number(booking.ActualHours)),
        DrivingBookingStatus.NoShow => LessonTexts.DetailsOf(AppTexts.Get("Lesson.StudentNoShow"), PracticeTexts.ConsequenceOf(booking)),
        DrivingBookingStatus.Active when slot.StartUtc <= now => AppTexts.Get("Lesson.ToRecord"),
        DrivingBookingStatus.Active => null,
        _ => slot.HeldForStudentId is not null && slot.HeldUntilUtc > now ? AppTexts.Get("Lesson.Held") : null
    };

    // Books a student on a free slot: the office any, an instructor one of theirs or without an instructor.
    private static EntryAction BookStudentAction(DrivingSlotItem slot, bool isOwn) =>
        new(
            AppTexts.Get("Lesson.BookStudent"),
            new Command(async () => await Routes.OpenAsync(
                Routes.BookStudent,
                new Dictionary<string, object> { [BookStudentViewModel.SlotParameter] = new BookStudentRequest(slot, isOwn) })),
            IsMain: true);

    // The page of the cancellation tells what it costs, asks for the reason and cancels.
    private static Command CancelBookingCommand(CancelLessonRequest request) =>
        new(async () => await Routes.OpenAsync(
            Routes.CancelLesson, new Dictionary<string, object> { [CancelLessonViewModel.LessonParameter] = request }));

    // The completion page asks for the hours, the grades and the notes, and sends the completion through the queue.
    private static Task CompleteAsync(DrivingSlotItem slot, DrivingBookingItem booking)
    {
        var (start, end) = (slot.StartUtc!.Value, slot.EndUtc!.Value);

        return Routes.OpenAsync(
            Routes.Completion,
            new Dictionary<string, object>
            {
                [CompletionViewModel.RequestParameter] = new CompletionRequest(
                    slot.Id!.Value,
                    booking.Id,
                    booking.ContractId,
                    Math.Round((decimal)(end - start).TotalHours, 2),
                    booking.StudentName ?? string.Empty,
                    booking.StudentPhotoDocumentId,
                    LessonTexts.TimeOf(start, end))
            });
    }

    // A student with more than one contract that can book the slot chooses the one the lesson is taken under.
    private static async Task OpenBookingAsync(Guid slotId, IReadOnlyList<ContractListItem> contracts)
    {
        var contract = contracts[0];
        if (contracts.Count > 1)
        {
            string[] names = [.. contracts.Select(option => LessonTexts.DetailsOf(option.CourseName, option.Number))];
            var choice = await Shell.Current.DisplayActionSheetAsync(
                AppTexts.Get("Lesson.ChooseContract"), AppTexts.Get("Common.Cancel"), null, names);
            var index = Array.IndexOf(names, choice);
            if (index < 0)
                return;

            contract = contracts[index];
        }

        if (contract.Id is { } contractId)
            await Routes.OpenAsync(
                Routes.Booking,
                new Dictionary<string, object> { [BookingViewModel.RequestParameter] = new BookingRequest(contractId, slotId) });
    }

    // The instructor gives the reason, which a booked student reads; the slot is gone from the schedule once withdrawn.
    private async Task WithdrawAsync(Guid slotId, bool isBooked)
    {
        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Lesson.WithdrawTitle"),
            isBooked ? AppTexts.Get("Lesson.WithdrawBookedReason") : AppTexts.Get("Lesson.WithdrawReason"),
            AppTexts.Get("Lesson.Withdraw"),
            AppTexts.Get("Lesson.Keep"),
            maxLength: MaxNoteLength);
        if (string.IsNullOrWhiteSpace(reason))
            return;

        try
        {
            await offers.WithdrawAsync(slotId, reason.Trim(), CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Lesson.WithdrawTitle"), ProblemTexts.Of(exception), AppTexts.Get("Common.Ok"));

            return;
        }

        if (Changed is { } changed)
            await changed();
    }

    // Opens the cancelling of a theory lesson, which shows what it does to the lessons after it before it is done.
    private static Command CancelCommand(TheoryLessonRequest request) =>
        new(async () => await Routes.OpenAsync(
            Routes.CancelTheoryLesson, new Dictionary<string, object> { [CancelTheoryLessonViewModel.LessonParameter] = request }));

    // The student chooses from 5 down to 1 and may add a comment; a low rating reaches the managers of the school.
    private async Task RateAsync(Guid slotId)
    {
        string[] choices =
        [
            AppTexts.Get("Rating.Five"),
            AppTexts.Get("Rating.Four"),
            AppTexts.Get("Rating.Three"),
            AppTexts.Get("Rating.Two"),
            AppTexts.Get("Rating.One")
        ];
        var choice = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("Lesson.RateTitle"), AppTexts.Get("Common.Cancel"), null, choices);
        var index = Array.IndexOf(choices, choice);
        if (index < 0)
            return;

        var comment = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Lesson.RateTitle"),
            AppTexts.Get("Lesson.RateComment"),
            AppTexts.Get("Lesson.RateSend"),
            AppTexts.Get("Lesson.NoComment"),
            maxLength: MaxNoteLength);
        await SubmitAsync(new RateDrivingLesson(slotId, 5 - index, string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()));
    }

    private async Task MarkNoShowAsync(Guid slotId)
    {
        if (await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("Lesson.NoShowTitle"),
            AppTexts.Get("Lesson.NoShowMessage"),
            AppTexts.Get("Lesson.MarkNoShow"),
            AppTexts.Get("Common.Cancel")))
        {
            await SubmitAsync(new MarkDrivingNoShow(slotId));
        }
    }

    // Sent at once when the API can be reached, later otherwise; the lesson shows the change waiting until then.
    private async Task SubmitAsync(OfflineAction action)
    {
        await synchronizer.SubmitAsync(action, CancellationToken.None);
        if (Changed is { } changed)
            await changed();
    }
}
