namespace AutoElite.Application.DrivingPractice;

/// <summary>A person of the school in a list.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The full name.</param>
/// <param name="PhotoDocumentId">The profile photo, if any.</param>
public sealed record PersonItem(Guid Id, string Name, Guid? PhotoDocumentId);

/// <summary>A driving instructor a student can learn with.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The full name.</param>
/// <param name="PhotoDocumentId">The profile photo, if any.</param>
/// <param name="Vehicle">The vehicle they drive with this licence category and gearbox, if known.</param>
/// <param name="AverageRating">The average rating of their lessons by students, if any.</param>
/// <param name="RatingCount">How many lessons were rated.</param>
/// <param name="FreeWindows">The free windows the student could book now.</param>
/// <param name="NextFreeStartUtc">When the earliest of them starts, if there is any.</param>
public sealed record InstructorOption(
    Guid Id,
    string Name,
    Guid? PhotoDocumentId,
    string? Vehicle,
    decimal? AverageRating,
    int RatingCount,
    int FreeWindows,
    DateTime? NextFreeStartUtc);

/// <summary>A student in the list of a driving instructor.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="ContractNumber">The contract number.</param>
/// <param name="StudentId">The student.</param>
/// <param name="StudentName">The full name of the student.</param>
/// <param name="StudentPhotoDocumentId">The profile photo of the student, if any.</param>
/// <param name="Category">The licence category.</param>
/// <param name="Transmission">The gearbox.</param>
/// <param name="PlannedHours">The driving hours of the contract, bought ones included.</param>
/// <param name="DrivenHours">The hours driven.</param>
/// <param name="LastLessonUtc">When the last given lesson started, if there was any.</param>
/// <param name="NextLessonUtc">When the next booked lesson starts, if there is any.</param>
public sealed record PracticeStudentItem(
    Guid ContractId,
    string ContractNumber,
    Guid StudentId,
    string StudentName,
    Guid? StudentPhotoDocumentId,
    LicenseCategory Category,
    Transmission Transmission,
    decimal PlannedHours,
    decimal DrivenHours,
    DateTime? LastLessonUtc,
    DateTime? NextLessonUtc);

/// <summary>The people and the vehicles the office schedule shows as columns.</summary>
/// <param name="Instructors">The active instructors of driving and theory, by name.</param>
/// <param name="Vehicles">The vehicles in use, by plate.</param>
public sealed record ScheduleColumns(IReadOnlyList<ScheduleInstructor> Instructors, IReadOnlyList<ScheduleVehicle> Vehicles);

/// <summary>An instructor in the office schedule.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The full name.</param>
/// <param name="PhotoDocumentId">The profile photo, if any.</param>
/// <param name="BranchId">The branch, or <see langword="null"/> for the whole school.</param>
/// <param name="TeachesDriving">Whether they give driving lessons.</param>
/// <param name="TeachesTheory">Whether they teach theory.</param>
/// <param name="VehicleId">The vehicle they usually drive, if known.</param>
/// <param name="Vehicle">The name of that vehicle.</param>
/// <param name="Transmission">The gearbox of that vehicle.</param>
public sealed record ScheduleInstructor(
    Guid Id,
    string Name,
    Guid? PhotoDocumentId,
    Guid? BranchId,
    bool TeachesDriving,
    bool TeachesTheory,
    Guid? VehicleId,
    string? Vehicle,
    Transmission? Transmission);

/// <summary>A vehicle in the office schedule.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Plate">The licence plate.</param>
/// <param name="Name">The make and model.</param>
/// <param name="Category">The licence category.</param>
/// <param name="Transmission">The gearbox.</param>
/// <param name="BranchId">The branch, or <see langword="null"/> if the vehicle is shared.</param>
public sealed record ScheduleVehicle(
    Guid Id, string Plate, string Name, LicenseCategory Category, Transmission Transmission, Guid? BranchId);

/// <summary>What the hours of a contract went to.</summary>
/// <param name="Planned">The hours of the course with the hours bought on top.</param>
/// <param name="Driven">The hours driven.</param>
/// <param name="Booked">The hours of booked lessons.</param>
/// <param name="Burned">The hours written off for missed lessons.</param>
/// <param name="Left">The hours that can still be booked.</param>
public sealed record PracticeHoursItem(decimal Planned, decimal Driven, decimal Booked, decimal Burned, decimal Left)
{
    /// <summary>Reads the hours.</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The item.</returns>
    public static PracticeHoursItem From(PracticeHours hours)
    {
        ArgumentNullException.ThrowIfNull(hours);

        return new(hours.Planned, hours.Driven, hours.Booked, hours.Burned, hours.Left);
    }
}

/// <summary>A change of the own instructor.</summary>
/// <param name="ChangedAtUtc">When it changed.</param>
/// <param name="InstructorName">The new instructor, or <see langword="null"/> if the student was left without one.</param>
/// <param name="ChangedByName">Who changed it.</param>
/// <param name="Reason">Why, if given.</param>
public sealed record InstructorChangeItem(DateTime ChangedAtUtc, string? InstructorName, string? ChangedByName, string? Reason);

/// <summary>The driving practice of a contract: the hours, the limits, the own instructor and the waiting list.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="ContractNumber">The contract number.</param>
/// <param name="StudentId">The student.</param>
/// <param name="StudentName">The full name of the student.</param>
/// <param name="Category">The licence category.</param>
/// <param name="Transmission">The gearbox.</param>
/// <param name="Hours">What the hours went to.</param>
/// <param name="ActiveBookings">The booked lessons ahead.</param>
/// <param name="MaxActiveBookings">How many the school lets a student have at once.</param>
/// <param name="HoursThisWeek">The hours of this week, given and booked.</param>
/// <param name="MaxHoursPerDay">The most hours a student books for a day.</param>
/// <param name="MaxHoursPerWeek">The most hours a student books for a week.</param>
/// <param name="BookUntil">The last day open for booking.</param>
/// <param name="BookingProblem">Why the student cannot book now, in the reader's language; <see langword="null"/> if they can.</param>
/// <param name="BookingProblemCode">The code of that problem.</param>
/// <param name="FreeCancellationHours">How many hours before a lesson the student may still cancel it without a consequence.</param>
/// <param name="MissedLesson">What follows a later cancellation or a no-show.</param>
/// <param name="MissedLessonService">The service charged then, if the school charges one.</param>
/// <param name="MissedLessonPrice">Its price.</param>
/// <param name="Currency">The currency of the price.</param>
/// <param name="InstructorChoice">Whom the student may book besides the own instructor.</param>
/// <param name="StudentChangesInstructor">Whether the student may change the own instructor.</param>
/// <param name="OwnInstructor">The own instructor, if chosen.</param>
/// <param name="OwnInstructorHasWindows">Whether the own instructor has a free window in the next 7 days.</param>
/// <param name="InstructorChanges">The changes of the own instructor, the latest first; empty for the student.</param>
/// <param name="OpenSkillIds">The skills whose grades the student sees.</param>
/// <param name="WaitingListEnabled">Whether the school keeps the waiting list.</param>
/// <param name="HoldMinutes">How long a window from the waiting list is held.</param>
/// <param name="Waiting">The student's place in the waiting list, if they wait.</param>
public sealed record ContractPractice(
    Guid ContractId,
    string ContractNumber,
    Guid StudentId,
    string StudentName,
    LicenseCategory Category,
    Transmission Transmission,
    PracticeHoursItem Hours,
    int ActiveBookings,
    int MaxActiveBookings,
    decimal HoursThisWeek,
    int MaxHoursPerDay,
    int MaxHoursPerWeek,
    DateOnly BookUntil,
    string? BookingProblem,
    string? BookingProblemCode,
    int FreeCancellationHours,
    MissedLessonConsequence MissedLesson,
    string? MissedLessonService,
    decimal? MissedLessonPrice,
    string? Currency,
    InstructorChoice InstructorChoice,
    bool StudentChangesInstructor,
    PersonItem? OwnInstructor,
    bool OwnInstructorHasWindows,
    IReadOnlyList<InstructorChangeItem> InstructorChanges,
    IReadOnlyList<Guid> OpenSkillIds,
    bool WaitingListEnabled,
    int HoldMinutes,
    WaitingListItem? Waiting);

/// <summary>A student's place in the waiting list.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="InstructorId">The instructor the student waits for; <see langword="null"/> for any suitable one.</param>
/// <param name="InstructorName">The name of that instructor.</param>
/// <param name="Days">The days that suit, from Monday.</param>
/// <param name="FromTime">The earliest local time a lesson may start.</param>
/// <param name="ToTime">The latest local time a lesson may end.</param>
/// <param name="UntilDate">The last day to wait for.</param>
/// <param name="JoinedAtUtc">When the student joined.</param>
/// <param name="Offer">The window held for the student now, if any.</param>
/// <param name="OfferExpiresAtUtc">Until when it is held.</param>
public sealed record WaitingListItem(
    Guid Id,
    Guid? InstructorId,
    string? InstructorName,
    IReadOnlyList<DayOfWeek> Days,
    TimeOnly FromTime,
    TimeOnly ToTime,
    DateOnly UntilDate,
    DateTime JoinedAtUtc,
    DrivingSlots.DrivingSlotItem? Offer,
    DateTime? OfferExpiresAtUtc);

/// <summary>How a student's grades of a skill changed.</summary>
/// <param name="SkillId">The skill.</param>
/// <param name="Name">The name of the skill in the reader's language.</param>
/// <param name="IsOpen">Whether the student sees the grades.</param>
/// <param name="Grades">The latest grades, at most five, the earliest first.</param>
public sealed record SkillProgressItem(Guid SkillId, string Name, bool IsOpen, IReadOnlyList<SkillProgressGrade> Grades);

/// <summary>A grade of a skill at a lesson.</summary>
/// <param name="LessonStartUtc">When the lesson started.</param>
/// <param name="Grade">The grade, from 1 to 5.</param>
public sealed record SkillProgressGrade(DateTime LessonStartUtc, int Grade);

/// <summary>The typical week of an instructor.</summary>
/// <param name="InstructorId">The instructor.</param>
/// <param name="LessonMinutes">The length of a lesson, in minutes.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="PlaceId">The place of the catalogue where lessons start, if any.</param>
/// <param name="PlaceText">The place typed by hand, if any.</param>
/// <param name="OpensAutomatically">Whether the windows open every night.</param>
/// <param name="Windows">The windows of the week.</param>
public sealed record TypicalWeekDetails(
    Guid InstructorId,
    int LessonMinutes,
    Guid VehicleId,
    Guid? PlaceId,
    string? PlaceText,
    bool OpensAutomatically,
    IReadOnlyList<WeeklyWindowItem> Windows);

/// <summary>A window of a typical week.</summary>
/// <param name="Day">The day of the week.</param>
/// <param name="Start">The local start time.</param>
public sealed record WeeklyWindowItem(DayOfWeek Day, TimeOnly Start);

/// <summary>What opening the windows of a typical week gives.</summary>
/// <param name="FirstDay">The first day looked at.</param>
/// <param name="LastDay">The last day looked at.</param>
/// <param name="ToOpen">How many windows open.</param>
/// <param name="AlreadyOpen">How many are open already.</param>
/// <param name="Skipped">The windows that stay closed and why.</param>
public sealed record TypicalWeekPreview(
    DateOnly FirstDay, DateOnly LastDay, int ToOpen, int AlreadyOpen, IReadOnlyList<SkippedWindowItem> Skipped);

/// <summary>A window of a typical week that stays closed.</summary>
/// <param name="StartUtc">The start.</param>
/// <param name="EndUtc">The end.</param>
/// <param name="Reason">Why it stays closed.</param>
public sealed record SkippedWindowItem(DateTime StartUtc, DateTime EndUtc, WindowSkipReason Reason);
