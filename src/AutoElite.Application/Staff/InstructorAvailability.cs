using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Staff;

/// <summary>Why an instructor cannot give a lesson.</summary>
public enum InstructorObstacle
{
    /// <summary>They are away on the day.</summary>
    Away = 1,

    /// <summary>Their driving licence ends before the day, and the school opens no windows without one.</summary>
    LicenceExpired = 2
}

/// <summary>The days an instructor can give lessons on, in the time zone of their branch.</summary>
/// <param name="InstructorId">The instructor.</param>
/// <param name="BranchId">The branch of the instructor, if any.</param>
/// <param name="Name">The full name of the instructor.</param>
/// <param name="Absences">The absences that are not over.</param>
/// <param name="LicensedUntil">
/// The last day of the driving licence, or <see langword="null"/> if it does not limit the days: none is recorded, it has no
/// term, or the school opens windows without one.
/// </param>
/// <param name="TimeZone">The time zone the days are counted in.</param>
public sealed record InstructorCalendar(
    Guid InstructorId,
    Guid? BranchId,
    string Name,
    IReadOnlyList<StaffAbsence> Absences,
    DateOnly? LicensedUntil,
    TimeZoneInfo TimeZone)
{
    /// <summary>Works out why the instructor cannot give lessons on a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The reason, or <see langword="null"/> if they can.</returns>
    public InstructorObstacle? ObstacleOn(DateOnly day) =>
        AbsenceOn(day) is not null ? InstructorObstacle.Away
        : day > LicensedUntil ? InstructorObstacle.LicenceExpired
        : null;

    /// <summary>Works out why the instructor cannot give a lesson.</summary>
    /// <param name="startUtc">The start of the lesson, in UTC.</param>
    /// <returns>The reason, or <see langword="null"/> if they can.</returns>
    public InstructorObstacle? ObstacleAt(DateTime startUtc) => ObstacleOn(DayOf(startUtc));

    /// <summary>Gets the absence that covers a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The absence, or <see langword="null"/> if they are not away that day.</returns>
    public StaffAbsence? AbsenceOn(DateOnly day) => Absences.FirstOrDefault(absence => absence.IsAwayOn(day));

    /// <summary>Gets the day after the absence that covers a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The day they are back, or <see langword="null"/> if they are not away that day.</returns>
    public DateOnly? BackAfter(DateOnly day) => AbsenceOn(day)?.Until.AddDays(1);

    /// <summary>Gets when a local day starts.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The time in UTC.</returns>
    public DateTime StartOf(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), TimeZone);

    /// <summary>Gets the local day of a UTC time.</summary>
    /// <param name="utcTime">The time.</param>
    public DateOnly DayOf(DateTime utcTime) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc), TimeZone));
}

/// <summary>Knows on which days instructors can give lessons.</summary>
internal sealed class InstructorAvailability(
    IStaffAbsenceRepository absenceRepository,
    IStaffPaperRepository paperRepository,
    IUserRepository userRepository,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    /// <summary>Gets the days an instructor can give lessons on.</summary>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<InstructorCalendar> GetCalendarAsync(Guid instructorId, CancellationToken cancellationToken) =>
        await MakeAsync(
            instructorId,
            await AbsencesAsync(instructorId, cancellationToken),
            await LicencesAsync(instructorId, cancellationToken),
            cancellationToken);

    /// <summary>Gets the days an instructor can give lessons on after a change of an absence that is not saved yet.</summary>
    /// <param name="absence">The new or changed absence.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<InstructorCalendar> GetCalendarAsync(StaffAbsence absence, CancellationToken cancellationToken)
    {
        var saved = await AbsencesAsync(absence.UserId, cancellationToken);

        return await MakeAsync(
            absence.UserId,
            [.. saved.Where(other => other.Id != absence.Id), absence],
            await LicencesAsync(absence.UserId, cancellationToken),
            cancellationToken);
    }

    /// <summary>Gets the days an instructor can give lessons on after a change of a driving licence that is not saved yet.</summary>
    /// <param name="licence">The licence added, changed or removed.</param>
    /// <param name="isRemoved">Whether it was removed.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<InstructorCalendar> GetCalendarAsync(StaffPaper licence, bool isRemoved, CancellationToken cancellationToken)
    {
        var saved = (await LicencesAsync(licence.UserId, cancellationToken)).Where(other => other.Id != licence.Id);

        return await MakeAsync(
            licence.UserId,
            await AbsencesAsync(licence.UserId, cancellationToken),
            isRemoved ? saved : saved.Append(licence),
            cancellationToken);
    }

    // A day of slack covers the time zones of the branches.
    private Task<IReadOnlyList<StaffAbsence>> AbsencesAsync(Guid instructorId, CancellationToken cancellationToken) =>
        absenceRepository.GetOpenOfUserAsync(
            instructorId, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1), cancellationToken);

    private Task<IReadOnlyList<StaffPaper>> LicencesAsync(Guid instructorId, CancellationToken cancellationToken) =>
        paperRepository.GetOfKindAsync(instructorId, BuiltInListItems.DrivingLicence.Id, cancellationToken);

    private async Task<InstructorCalendar> MakeAsync(
        Guid instructorId,
        IReadOnlyList<StaffAbsence> absences,
        IEnumerable<StaffPaper> licences,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(instructorId, cancellationToken);
        var licenceCounts = (await settingsProvider.GetAsync(cancellationToken)).ExpiredLicenceClosesWindows;
        List<DateOnly?> terms = [.. licences.Where(_ => licenceCounts).Select(licence => licence.ValidUntil)];

        return new InstructorCalendar(
            instructorId,
            user?.BranchId,
            user?.FullName.ToString() ?? string.Empty,
            absences,
            terms.Contains(null) ? null : terms.Max(),
            await localTimes.GetTimeZoneAsync(user?.BranchId, cancellationToken));
    }
}
