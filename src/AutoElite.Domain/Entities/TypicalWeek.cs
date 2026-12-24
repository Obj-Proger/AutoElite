using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The typical week of a driving instructor: how long their lessons are, on which vehicle, from where, and at what times
/// on each day of the week. Free windows are opened by it for as far ahead as booking is open.
/// </summary>
/// <remarks>
/// A change concerns only the windows opened after it; those already open stay. There is at most one per instructor,
/// which a unique index keeps.
/// </remarks>
public sealed class TypicalWeek : AuditableEntity
{
    /// <summary>The shortest lesson, in minutes.</summary>
    public const int MinLessonMinutes = 30;

    /// <summary>The most windows on one day.</summary>
    public const int MaxWindowsPerDay = 16;

    private readonly List<WeeklyWindow> _windows = [];

    /// <summary>Gets the identifier of the driving instructor.</summary>
    public Guid InstructorId { get; private set; }

    /// <summary>Gets the length of a lesson, in minutes.</summary>
    public int LessonMinutes { get; private set; }

    /// <summary>Gets the identifier of the vehicle.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>Gets the place of the catalogue the lessons start at, if chosen.</summary>
    public Guid? PlaceId { get; private set; }

    /// <summary>Gets the place in the instructor's own words, if it is not in the catalogue.</summary>
    public string? PlaceText { get; private set; }

    /// <summary>Gets a value indicating whether the windows are opened every night without being asked.</summary>
    public bool OpensAutomatically { get; private set; }

    /// <summary>Gets the windows, by day from Monday and by time.</summary>
    public IReadOnlyList<WeeklyWindow> Windows => _windows.AsReadOnly();

    /// <summary>Gets where the lessons start.</summary>
    public LessonPlace Place => new(PlaceId, PlaceText);

    private TypicalWeek(Guid id, Guid instructorId) : base(id)
    {
        InstructorId = instructorId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private TypicalWeek()
    {
    }

    /// <summary>Sets up the typical week of an instructor.</summary>
    /// <param name="instructorId">The driving instructor; checking the role is up to the caller.</param>
    /// <param name="lessonMinutes">The length of a lesson, from <see cref="MinLessonMinutes"/> to the longest slot.</param>
    /// <param name="vehicle">The vehicle; it must be active.</param>
    /// <param name="place">Where the lessons start.</param>
    /// <param name="windows">The windows; those of one day must not overlap.</param>
    /// <param name="opensAutomatically">Whether to open the windows every night.</param>
    /// <returns>The week, or the first validation failure.</returns>
    public static Result<TypicalWeek> Create(
        Guid instructorId,
        int lessonMinutes,
        Vehicle vehicle,
        LessonPlace place,
        IReadOnlyCollection<WeeklyWindow> windows,
        bool opensAutomatically)
    {
        if (instructorId == Guid.Empty)
            return Result.Failure<TypicalWeek>(DomainErrors.DrivingSlot.InstructorIdEmpty);

        var week = new TypicalWeek(Guid.CreateVersion7(), instructorId);
        var result = week.Update(lessonMinutes, vehicle, place, windows, opensAutomatically);

        return result.IsSuccess ? week : Result.Failure<TypicalWeek>(result.Error);
    }

    /// <summary>Changes the week. The rules are the same as in <see cref="Create"/>.</summary>
    /// <param name="lessonMinutes">The length of a lesson.</param>
    /// <param name="vehicle">The vehicle; it must be active.</param>
    /// <param name="place">Where the lessons start.</param>
    /// <param name="windows">The windows; those of one day must not overlap.</param>
    /// <param name="opensAutomatically">Whether to open the windows every night.</param>
    /// <returns>A failure if a value is not valid.</returns>
    public Result Update(
        int lessonMinutes,
        Vehicle vehicle,
        LessonPlace place,
        IReadOnlyCollection<WeeklyWindow> windows,
        bool opensAutomatically)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(windows);

        if (lessonMinutes < MinLessonMinutes || lessonMinutes > DrivingSlot.MaxDuration.TotalMinutes)
            return Result.Failure(DomainErrors.TypicalWeek.LessonMinutesOutOfRange);

        if (!vehicle.IsActive)
            return Result.Failure(DomainErrors.DrivingSlot.VehicleInactive);

        var windowsResult = Validate(windows, lessonMinutes);
        if (windowsResult.IsFailure)
            return windowsResult;

        LessonMinutes = lessonMinutes;
        VehicleId = vehicle.Id;
        PlaceId = place.PlaceId;
        PlaceText = place.Text;
        OpensAutomatically = opensAutomatically;

        // The list is kept as one stored value, so its content is replaced rather than the list itself.
        _windows.Clear();
        _windows.AddRange(windows.OrderBy(window => ((int)window.Day + 6) % 7).ThenBy(window => window.Start));

        return Result.Success();
    }

    /// <summary>Stops opening the windows without being asked, for example when the vehicle is out of service.</summary>
    public void StopOpening() => OpensAutomatically = false;

    private static Result Validate(IReadOnlyCollection<WeeklyWindow> windows, int lessonMinutes)
    {
        foreach (var day in windows.GroupBy(window => window.Day))
        {
            if (!Enum.IsDefined(day.Key))
                return Result.Failure(DomainErrors.TypicalWeek.DayNotDefined);

            var starts = day.Select(window => (int)window.Start.ToTimeSpan().TotalMinutes).Order().ToList();
            if (starts.Count > MaxWindowsPerDay)
                return Result.Failure(DomainErrors.TypicalWeek.TooManyWindows);

            if (starts[^1] + lessonMinutes > (int)TimeSpan.FromDays(1).TotalMinutes)
                return Result.Failure(DomainErrors.TypicalWeek.WindowAfterMidnight);

            if (starts.Zip(starts.Skip(1)).Any(pair => pair.Second - pair.First < lessonMinutes))
                return Result.Failure(DomainErrors.TypicalWeek.WindowsOverlap);
        }

        return Result.Success();
    }
}
