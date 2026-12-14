using System.Globalization;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Schedule;

/// <summary>How the schedule names its entries and their states, and turns what the API reads into entries of the week.</summary>
internal static class ScheduleTexts
{
    // An exam has a start but no end; the week shows it as an hour, which is about as long as one lasts.
    private static readonly TimeSpan _examLength = TimeSpan.FromHours(1);

    /// <summary>Gives a driving slot as an entry: the student who booked it, or that it is free or withdrawn.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="item">The slot with the booking that holds it.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <param name="now">The current moment.</param>
    /// <returns>
    /// The entry, or <see langword="null"/> if the slot has no times or is a free slot that passed with nobody booked,
    /// which is nothing to look at.
    /// </returns>
    public static ScheduleEvent? FromDriving(IStringLocalizer<WebTexts> L, DrivingScheduleItem item, TimeZoneInfo zone, DateTimeOffset now)
    {
        if (item.Slot is not { Id: { } id, StartUtc: { } start, EndUtc: { } end } slot)
            return null;

        if (slot.Status == DrivingSlotStatus.Available && start <= now)
            return null;

        var booking = item.Booking;
        var (title, state) = (slot.Status, booking?.Status) switch
        {
            (DrivingSlotStatus.Withdrawn, _) => (L["Schedule.Withdrawn"].Value, ScheduleState.Off),
            (_, DrivingBookingStatus.NoShow) => (string.Format(CultureInfo.CurrentCulture, L["Schedule.NoShowOf"], booking.StudentName), ScheduleState.Off),
            (DrivingSlotStatus.Completed, _) => (booking?.StudentName ?? string.Empty, ScheduleState.Done),
            (DrivingSlotStatus.Booked, _) => (booking?.StudentName ?? string.Empty, ScheduleState.Planned),
            _ => (L["Schedule.Free"].Value, ScheduleState.Free)
        };
        var line = Join(ShortName(slot.InstructorName), slot.VehiclePlate);

        return new ScheduleEvent(ScheduleKind.Driving, id, Local(start, zone), Local(end, zone), title, line, state, slot.InstructorId, slot.BranchId);
    }

    /// <summary>Gives a theory lesson as an entry: its topic, its group and who gives it.</summary>
    /// <param name="item">The lesson.</param>
    /// <param name="zone">The time zone of the user.</param>
    /// <returns>The entry, or <see langword="null"/> if the lesson has no times.</returns>
    public static ScheduleEvent? FromTheory(TheoryLessonItem item, TimeZoneInfo zone)
    {
        if (item is not { Id: { } id, StartUtc: { } start, EndUtc: { } end })
            return null;

        var state = item.Status switch
        {
            TheoryLessonStatus.Completed => ScheduleState.Done,
            TheoryLessonStatus.Cancelled => ScheduleState.Off,
            _ => ScheduleState.Planned
        };

        return new ScheduleEvent(ScheduleKind.Theory, id, Local(start, zone), Local(end, zone), item.TopicTitle ?? string.Empty,
            Join(item.GroupName, ShortName(item.InstructorName)), state, item.InstructorId, item.BranchId);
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

        return new ScheduleEvent(ScheduleKind.Exam, id, local, local + _examLength, L.ExamName(item.Kind),
            Join(item.GroupName, item.TestTemplateName), state, item.ResponsibleInstructorId, item.BranchId);
    }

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

    /// <summary>Gives the name of a driving skill that an instructor grades after a lesson.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="skill">The skill.</param>
    /// <returns>The name.</returns>
    public static string SkillName(this IStringLocalizer<WebTexts> L, DrivingSkill? skill) => skill switch
    {
        DrivingSkill.VehicleControl => L["Skill.VehicleControl"],
        DrivingSkill.GearShifting => L["Skill.GearShifting"],
        DrivingSkill.Manoeuvring => L["Skill.Manoeuvring"],
        DrivingSkill.TrafficRules => L["Skill.TrafficRules"],
        DrivingSkill.Observation => L["Skill.Observation"],
        _ => L["Skill.CityDriving"]
    };

    /// <summary>Gives the tone of the badge of a state.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(ScheduleState state) => state switch
    {
        ScheduleState.Done => "success",
        ScheduleState.Off => "muted",
        ScheduleState.Free => "accent",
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

    private static DateTime Local(DateTimeOffset moment, TimeZoneInfo zone) => TimeZoneInfo.ConvertTime(moment, zone).DateTime;

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
}
