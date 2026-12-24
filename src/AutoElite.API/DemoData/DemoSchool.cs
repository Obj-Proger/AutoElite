namespace AutoElite.API.DemoData;

/// <summary>
/// The demo school while it is created: its time, the people acting in it and the records the later steps refer to,
/// such as the contract of a student or the group they train in.
/// </summary>
/// <param name="zone">The time zone of the school.</param>
/// <param name="today">The day the demo is created on, in the time zone of the school.</param>
/// <param name="start">The first day of the groups.</param>
/// <param name="now">The moment the demo is created, in UTC.</param>
internal sealed class DemoSchool(TimeZoneInfo zone, DateOnly today, DateOnly start, DateTime now)
{
    /// <summary>Gets the time zone of the school.</summary>
    public TimeZoneInfo Zone { get; } = zone;

    /// <summary>Gets the day the demo is created on.</summary>
    public DateOnly Today { get; } = today;

    /// <summary>Gets the first day of the groups.</summary>
    public DateOnly Start { get; } = start;

    /// <summary>Gets the moment the demo is created, in UTC.</summary>
    public DateTime Now { get; } = now;

    /// <summary>Gets what the cheat sheet of the demo tells about this run.</summary>
    public DemoFacts Facts { get; } = new();

    /// <summary>Gets or sets the administrator.</summary>
    public DemoCaller Administrator { get; set; } = null!;

    /// <summary>Gets or sets the manager of the central branch.</summary>
    public DemoCaller Manager { get; set; } = null!;

    /// <summary>Gets or sets the manager of the northern branch, acting as a manager.</summary>
    public DemoCaller NorthManager { get; set; } = null!;

    /// <summary>Gets or sets the theory instructor of the central branch.</summary>
    public DemoCaller Theory { get; set; } = null!;

    /// <summary>Gets or sets the theory instructor of the northern branch.</summary>
    public DemoCaller NorthTheory { get; set; } = null!;

    /// <summary>Gets or sets the driving instructor of the manual car of the central branch.</summary>
    public DemoCaller Driving { get; set; } = null!;

    /// <summary>Gets or sets the driving instructor of the automatic car of the central branch.</summary>
    public DemoCaller SecondDriving { get; set; } = null!;

    /// <summary>Gets or sets the driving instructor of the northern branch.</summary>
    public DemoCaller NorthDriving { get; set; } = null!;

    /// <summary>Gets the students acting as students by login, the manager of the northern branch among them.</summary>
    public Dictionary<string, DemoCaller> Students { get; } = [];

    /// <summary>Gets the contracts by the login of their student.</summary>
    public Dictionary<string, Guid> Contracts { get; } = [];

    /// <summary>Gets the vehicles by their plate.</summary>
    public Dictionary<string, Guid> Vehicles { get; } = [];

    /// <summary>Gets the topics of the course of category B, in the order of <see cref="DemoQuestions.Topics"/>.</summary>
    public List<Guid> TopicIds { get; } = [];

    /// <summary>Gets or sets the central branch.</summary>
    public Guid CentralId { get; set; }

    /// <summary>Gets or sets the northern branch.</summary>
    public Guid NorthId { get; set; }

    /// <summary>Gets or sets the place of the central branch.</summary>
    public Guid CentralPlaceId { get; set; }

    /// <summary>Gets or sets the place of the northern branch.</summary>
    public Guid NorthPlaceId { get; set; }

    /// <summary>Gets or sets the course of category B.</summary>
    public Guid CourseB { get; set; }

    /// <summary>Gets or sets the template of the mock exam.</summary>
    public Guid ExamTemplateId { get; set; }

    /// <summary>Gets or sets the meeting point of the central branch at the underground.</summary>
    public Guid MeetingPlaceId { get; set; }

    /// <summary>Gets or sets the family discount of the catalog.</summary>
    public Guid FamilyDiscountId { get; set; }

    /// <summary>Gets or sets the additional hour of driving of the catalog.</summary>
    public Guid ExtraHourId { get; set; }

    /// <summary>Gets or sets the car hired for the state exam, from the catalog.</summary>
    public Guid ExamCarId { get; set; }

    /// <summary>Gets or sets the group B-1 of the central branch.</summary>
    public Guid CentralGroupId { get; set; }

    /// <summary>Gets or sets the group B-2 of the northern branch.</summary>
    public Guid NorthGroupId { get; set; }

    /// <summary>Gets or sets the classroom of the central branch.</summary>
    public Guid CentralClassroomId { get; set; }

    /// <summary>Gets or sets the classroom of the northern branch.</summary>
    public Guid NorthClassroomId { get; set; }

    /// <summary>Gets the manual car of the central branch.</summary>
    public Guid Vesta => Vehicles[DemoCatalog.Vehicles[0].Plate];

    /// <summary>Gets the automatic car of the central branch.</summary>
    public Guid Rio => Vehicles[DemoCatalog.Vehicles[1].Plate];

    /// <summary>Gets the second manual car of the central branch, which stands in a repair.</summary>
    public Guid Granta => Vehicles[DemoCatalog.Vehicles[2].Plate];

    /// <summary>Gets the automatic car of the northern branch.</summary>
    public Guid Solaris => Vehicles[DemoCatalog.Vehicles[3].Plate];

    /// <summary>Converts a local time of the school on a day to UTC.</summary>
    /// <param name="day">The day.</param>
    /// <param name="hour">The hour.</param>
    /// <param name="minute">The minute.</param>
    /// <returns>The moment in UTC.</returns>
    public DateTime UtcOf(DateOnly day, int hour, int minute) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(hour, minute)), Zone);

    /// <summary>Gets a moment in UTC as the local time of the school.</summary>
    /// <param name="utc">The moment in UTC.</param>
    /// <returns>The local time.</returns>
    public DateTime LocalOf(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone);

    /// <summary>Gets the caller of a person of the catalog in their own role.</summary>
    /// <param name="person">The person.</param>
    /// <returns>The caller.</returns>
    public DemoCaller CallerOf(DemoPerson person) => person.Login switch
    {
        "admin" => Administrator,
        "manager" => Manager,
        "manager2" => NorthManager,
        "theory" => Theory,
        "theory2" => NorthTheory,
        "driving" => Driving,
        "driving2" => SecondDriving,
        "driving3" => NorthDriving,
        _ => Students[person.Login]
    };
}

/// <summary>
/// What the cheat sheet of the demo tells about one run beyond the catalog: the moments that depend on the day the
/// demo was created, such as the exam ahead or the lessons of today, in the local time of the school.
/// </summary>
internal sealed class DemoFacts
{
    /// <summary>Gets or sets the local time of the school the demo was created at.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Gets or sets a value indicating whether the administrator and the managers sign in with a code.</summary>
    public bool SignInWithCode { get; set; }

    /// <summary>Gets the lines of the cheat sheet about each person, by login.</summary>
    public Dictionary<string, List<string>> ByLogin { get; } = [];

    /// <summary>Adds a line about a person.</summary>
    /// <param name="login">The login of the person.</param>
    /// <param name="line">The line, in Russian.</param>
    public void Add(string login, string line)
    {
        if (!ByLogin.TryGetValue(login, out var lines))
            ByLogin[login] = lines = [];

        lines.Add(line);
    }
}
