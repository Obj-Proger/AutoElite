using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Theory;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Schedule;

/// <summary>How the schedule names its entries and their states, and turns what the API reads into entries of the week.</summary>
internal static class ScheduleTexts
{
    // An exam has a start but no end; the week shows it as an hour, which is about as long as one lasts.
    private static readonly TimeSpan _examLength = TimeSpan.FromHours(1);

    /// <summary>Gives a driving slot as an entry: the student who booked it, or that it is free.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The slot with the booking that holds it.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <param name="now">The current moment.</param>
    /// <returns>
    /// The entry, or <see langword="null"/> if the slot has no times, was withdrawn, or passed with nobody booked, which is
    /// nothing to look at.
    /// </returns>
    public static ScheduleEvent? FromDriving(IStringLocalizer<WebTexts> L, DrivingScheduleItem item, TimeZoneInfo zone, DateTimeOffset now)
    {
        if (item.Slot is not { Id: { } id, StartUtc: { } start, EndUtc: { } end } slot || slot.Status == DrivingSlotStatus.Withdrawn)
            return null;

        if (slot.Status == DrivingSlotStatus.Available && start <= now)
            return null;

        var booking = item.Booking;
        var (state, detail) = (slot.Status, booking?.Status) switch
        {
            (_, DrivingBookingStatus.NoShow) => (ScheduleState.Off, L["Schedule.WasMissed"].Value),
            (DrivingSlotStatus.Completed, _) => (ScheduleState.Done, DoneText(L, booking?.ActualHours)),
            (DrivingSlotStatus.Booked, _) when end <= now => (ScheduleState.Awaiting, L["Schedule.ToRecord"].Value),
            (DrivingSlotStatus.Booked, _) => (ScheduleState.Planned, slot.PlaceName),
            _ when slot.HeldForStudentId is not null && slot.HeldUntilUtc > now => (ScheduleState.Free, L["Schedule.HeldForQueue"].Value),
            _ => (ScheduleState.Free, slot.PlaceName)
        };
        var free = L["Schedule.Free"].Value;
        var title = state == ScheduleState.Free ? free : booking?.StudentName ?? string.Empty;
        var person = ShortName(slot.InstructorName);

        return new ScheduleEvent(ScheduleKind.Driving, id, Local(start, zone), Local(end, zone), title,
            Join(person, slot.VehiclePlate, detail), state, slot.InstructorId, slot.BranchId)
        {
            Heading = state == ScheduleState.Free ? free : FirstTwo(title),
            Brief = state == ScheduleState.Free ? free.ToLower(CultureInfo.CurrentCulture) : LastName(title),
            Detail = detail,
            Person = person,
            VehicleId = slot.VehicleId
        };
    }

    /// <summary>Gives a theory lesson as an entry: its topic, its group and who gives it.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The lesson.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <param name="now">The current moment.</param>
    /// <returns>The entry, or <see langword="null"/> if the lesson has no times.</returns>
    public static ScheduleEvent? FromTheory(IStringLocalizer<WebTexts> L, TheoryLessonItem item, TimeZoneInfo zone, DateTimeOffset now)
    {
        if (item is not { Id: { } id, StartUtc: { } start, EndUtc: { } end })
            return null;

        var where = item.Format == LessonFormat.Online ? L.FormatName(LessonFormat.Online) : item.ClassroomName;
        var (state, detail) = item.Status switch
        {
            TheoryLessonStatus.Completed => (ScheduleState.Done, L["Schedule.WasHeld"].Value),
            TheoryLessonStatus.Cancelled => (ScheduleState.Off, L["Schedule.WasCancelled"].Value),
            _ when end <= now => (ScheduleState.Awaiting, L["Schedule.ToMark"].Value),
            _ => (ScheduleState.Planned, where)
        };
        var person = ShortName(item.InstructorName);
        var topic = item.TopicTitle ?? string.Empty;

        return new ScheduleEvent(ScheduleKind.Theory, id, Local(start, zone), Local(end, zone), topic,
            Join(item.GroupName, person), state, item.InstructorId, item.BranchId)
        {
            Heading = Join(item.GroupName, topic),
            Brief = string.IsNullOrWhiteSpace(item.GroupName) ? topic : item.GroupName,
            Detail = detail,
            Person = person,
            Classroom = item.Format == LessonFormat.Online ? null : item.ClassroomName,
            AcademicHours = item.AcademicHours ?? 0
        };
    }

    /// <summary>Gives an exam as an entry: its kind and its group; an exam with results counts as held.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The exam.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The entry, or <see langword="null"/> if the exam has no time.</returns>
    public static ScheduleEvent? FromExam(IStringLocalizer<WebTexts> L, ExamItem item, TimeZoneInfo zone)
    {
        if (item is not { Id: { } id, ScheduledAtUtc: { } start })
            return null;

        var state = item.Status == ExamStatus.Cancelled ? ScheduleState.Off
            : item.ResultCount is > 0 ? ScheduleState.Done
            : ScheduleState.Planned;
        var local = Local(start, zone);

        return new ScheduleEvent(ScheduleKind.Exam, id, local, local + (item.DurationMinutes is > 0 and var minutes ? TimeSpan.FromMinutes(minutes) : _examLength), L.ExamName(item.Kind),
            Join(item.GroupName, item.TestTemplateName), state, item.ResponsibleInstructorId, item.BranchId)
        {
            Brief = string.Format(CultureInfo.CurrentCulture, L["Schedule.ExamOf"], item.GroupName),
            IsDrivingExam = item.Kind == ExamKind.Practice,
            Detail = state == ScheduleState.Off ? L["Schedule.WasCancelled"].Value : item.GroupName
        };
    }

    /// <summary>Gives a duration in words.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="minutes">The duration, in minutes.</param>
    /// <returns>The words, such as "1 h 30 min".</returns>
    public static string LengthOf(this IStringLocalizer<WebTexts> L, int? minutes)
    {
        ArgumentNullException.ThrowIfNull(L);

        var (hours, rest) = Math.DivRem(minutes ?? 0, 60);

        return (hours, rest) switch
        {
            (0, _) => string.Format(CultureInfo.CurrentCulture, L["Schedule.LengthMinutes"], rest),
            (_, 0) => string.Format(CultureInfo.CurrentCulture, L["Schedule.LengthHours"], hours),
            _ => string.Format(CultureInfo.CurrentCulture, L["Schedule.LengthBoth"], hours, rest)
        };
    }

    /// <summary>Gives the class that colours an entry by its kind.</summary>
    /// <param name="kind">The kind of the entry.</param>
    /// <returns>The class.</returns>
    public static string KindClass(ScheduleKind kind) => kind switch
    {
        ScheduleKind.Theory => "kind-theory",
        ScheduleKind.Exam => "kind-exam",
        _ => "kind-driving"
    };

    /// <summary>Gives the class that shows where an entry stands.</summary>
    /// <param name="state">The state of the entry.</param>
    /// <returns>The class.</returns>
    public static string StateClass(ScheduleState state) => state switch
    {
        ScheduleState.Free => "free",
        ScheduleState.Awaiting => "awaiting",
        ScheduleState.Done => "done",
        ScheduleState.Off => "off",
        _ => "planned"
    };

    /// <summary>Gives everything a block may have no room for: the times, the name and the lines under it.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The text.</returns>
    public static string Tooltip(ScheduleEvent entry) => Join(Hours(entry.Start, entry.End), entry.Title, entry.Line);

    /// <summary>Gives hours as a number, such as «1,5».</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The number.</returns>
    public static string Number(double? hours) => (hours ?? 0).ToString("0.##", CultureInfo.CurrentCulture);

    /// <summary>Names an exam by its kind.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The kind of the exam.</param>
    /// <returns>The name.</returns>
    public static string ExamName(this IStringLocalizer<WebTexts> L, ExamKind? kind) =>
        kind == ExamKind.Practice ? L["Schedule.ExamPractice"] : L["Schedule.ExamTheory"];

    /// <summary>Names the state of a driving slot.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status of the slot.</param>
    /// <returns>The name.</returns>
    public static string SlotStatusName(this IStringLocalizer<WebTexts> L, DrivingSlotStatus? status) => status switch
    {
        DrivingSlotStatus.Booked => L["DrivingSlotStatus.Booked"],
        DrivingSlotStatus.Completed => L["DrivingSlotStatus.Completed"],
        DrivingSlotStatus.Withdrawn => L["DrivingSlotStatus.Withdrawn"],
        _ => L["DrivingSlotStatus.Available"]
    };

    /// <summary>Names the state of a booking of a driving slot.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status of the booking.</param>
    /// <returns>The name.</returns>
    public static string BookingStatusName(this IStringLocalizer<WebTexts> L, DrivingBookingStatus? status) => status switch
    {
        DrivingBookingStatus.Cancelled => L["DrivingBookingStatus.Cancelled"],
        DrivingBookingStatus.Completed => L["DrivingBookingStatus.Completed"],
        DrivingBookingStatus.NoShow => L["DrivingBookingStatus.NoShow"],
        _ => L["DrivingBookingStatus.Active"]
    };

    /// <summary>Names the state of a theory lesson.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status of the lesson.</param>
    /// <returns>The name.</returns>
    public static string LessonStatusName(this IStringLocalizer<WebTexts> L, TheoryLessonStatus? status) => status switch
    {
        TheoryLessonStatus.Completed => L["TheoryLessonStatus.Completed"],
        TheoryLessonStatus.Cancelled => L["TheoryLessonStatus.Cancelled"],
        _ => L["TheoryLessonStatus.Scheduled"]
    };

    /// <summary>Gives the tone of the badge of a state.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(ScheduleState state) => state switch
    {
        ScheduleState.Done => "success",
        ScheduleState.Off => "muted",
        ScheduleState.Free => "accent",
        ScheduleState.Awaiting => "warning",
        _ => string.Empty
    };

    /// <summary>Shortens a full name to the last name and initials, such as «Кузнецов А. П.».</summary>
    /// <param name="fullName">The full name, last name first.</param>
    /// <returns>The short name.</returns>
    public static string ShortName(string? fullName)
    {
        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length == 0
            ? string.Empty
            : string.Join(' ', parts.Skip(1).Select(part => $"{part[0]}.").Prepend(parts[0]));
    }

    /// <summary>Gives the times of an entry, such as «9:00–10:30».</summary>
    /// <param name="start">The start, local time.</param>
    /// <param name="end">The end, local time.</param>
    /// <returns>The times.</returns>
    public static string Hours(DateTime start, DateTime end) =>
        $"{start.ToString("t", CultureInfo.CurrentCulture)}–{end.ToString("t", CultureInfo.CurrentCulture)}";

    private static string DoneText(IStringLocalizer<WebTexts> L, double? hours) => hours is null
        ? L["Schedule.WasHeld"]
        : string.Format(CultureInfo.CurrentCulture, L["Schedule.WasHeldFor"], Number(hours));

    // The last and the first name, which is enough to know a student by in a block.
    private static string FirstTwo(string fullName) =>
        string.Join(' ', fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2));

    private static string LastName(string fullName) => fullName.Split(' ', 2)[0];

    private static DateTime Local(DateTimeOffset moment, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(moment, zone).DateTime;

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
}
