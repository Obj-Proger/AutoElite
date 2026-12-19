namespace AutoElite.Application.Theory;

/// <summary>A part of a topic that a lesson covers.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Title">The title of the topic.</param>
/// <param name="FirstHour">The first academic hour of the topic covered.</param>
/// <param name="LastHour">The last academic hour of the topic covered.</param>
/// <param name="TopicHours">The academic hours of the whole topic; 0 while not planned.</param>
public sealed record LessonPartItem(Guid TopicId, string Title, int FirstHour, int LastHour, int TopicHours);

/// <summary>A theory lesson as a student or the office sees it in a programme.</summary>
/// <param name="LessonId">The lesson.</param>
/// <param name="GroupId">Its group.</param>
/// <param name="GroupName">The name of its group.</param>
/// <param name="StartUtc">When it starts.</param>
/// <param name="EndUtc">When it ends.</param>
/// <param name="Status">Its status.</param>
/// <param name="Format">Whether it is held in person or online.</param>
/// <param name="ClassroomName">The classroom of a lesson in person, if chosen.</param>
/// <param name="Parts">The parts of topics it covers.</param>
/// <param name="AcademicHours">Its academic hours.</param>
/// <param name="IsGuest">Whether the student comes to it as a guest.</param>
/// <param name="IsPresent">Whether the student was marked present; <see langword="null"/> if not marked.</param>
/// <param name="JoinUrl">The video link, once the lesson may be joined; otherwise <see langword="null"/>.</param>
/// <param name="JoinFromUtc">When an online lesson may be joined.</param>
public sealed record ProgrammeLessonItem(
    Guid LessonId,
    Guid GroupId,
    string GroupName,
    DateTime StartUtc,
    DateTime EndUtc,
    TheoryLessonStatus Status,
    LessonFormat Format,
    string? ClassroomName,
    IReadOnlyList<LessonPartItem> Parts,
    int AcademicHours,
    bool IsGuest,
    bool? IsPresent,
    string? JoinUrl,
    DateTime? JoinFromUtc);

/// <summary>Where a student stands on a topic, as a programme lists it.</summary>
/// <param name="TopicId">The topic.</param>
/// <param name="Position">The position in the curriculum.</param>
/// <param name="Title">The title.</param>
/// <param name="Hours">The planned academic hours.</param>
/// <param name="State">Where the student stands.</param>
/// <param name="AttendedHours">The hours attended.</param>
/// <param name="CoveredHours">The hours the student's groups went through while they were due.</param>
/// <param name="ScheduledHours">The hours still ahead in the schedule of the student's group.</param>
/// <param name="MissedHours">The hours missed and not counted another way.</param>
/// <param name="Credit">How the topic was counted another way, if it was.</param>
/// <param name="NextLessonUtc">When the next lesson on the topic starts, if scheduled.</param>
/// <param name="MaterialsOpen">Whether the student sees the materials.</param>
/// <param name="MaterialCount">How many materials the topic has.</param>
public sealed record ProgrammeTopicItem(
    Guid TopicId,
    int Position,
    string Title,
    int Hours,
    TopicState State,
    int AttendedHours,
    int CoveredHours,
    int ScheduledHours,
    int MissedHours,
    TopicCreditKind? Credit,
    DateTime? NextLessonUtc,
    bool MaterialsOpen,
    int MaterialCount);

/// <summary>The ways of making up a missed topic the school allows.</summary>
/// <param name="SelfStudy">By self-study and a test.</param>
/// <param name="PassPercent">The share of right answers that passes the test, in percent.</param>
/// <param name="Group">With another group, as a guest.</param>
/// <param name="Individual">Individually, counted by the instructor.</param>
public sealed record MakeUpWays(bool SelfStudy, int PassPercent, bool Group, bool Individual);

/// <summary>A topic counted to a student another way than by attendance.</summary>
/// <param name="Id">The credit.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="TopicTitle">The title of the topic.</param>
/// <param name="Kind">How it was counted.</param>
/// <param name="CreditedOn">The day it was counted.</param>
/// <param name="CreditedByName">Who counted it.</param>
/// <param name="Comment">The instructor's comment, if any.</param>
public sealed record TopicCreditItem(
    Guid Id, Guid TopicId, string TopicTitle, TopicCreditKind Kind, DateOnly CreditedOn, string? CreditedByName, string? Comment);

/// <summary>A group a student was or is a member of.</summary>
/// <param name="GroupId">The group.</param>
/// <param name="Name">Its name.</param>
/// <param name="Format">How it learns.</param>
/// <param name="EnrolledAtUtc">When the student joined it.</param>
/// <param name="WithdrawnAtUtc">When the student left it, if they did.</param>
/// <param name="TransferredFromGroupId">The group the student was transferred from, if they were.</param>
public sealed record ProgrammeGroupItem(
    Guid GroupId, string Name, GroupFormat Format, DateTime EnrolledAtUtc, DateTime? WithdrawnAtUtc, Guid? TransferredFromGroupId);

/// <summary>Where a student stands on the theory of their course.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="CourseId">The course.</param>
/// <param name="CourseName">The name of the course.</param>
/// <param name="Group">The current group, if any.</param>
/// <param name="PlannedHours">The planned academic hours of the course.</param>
/// <param name="CountedHours">The hours that count for the student.</param>
/// <param name="MissedHours">The hours missed and not counted.</param>
/// <param name="AcademicHourMinutes">The length of an academic hour, in minutes.</param>
/// <param name="Topics">The topics, in order.</param>
/// <param name="Lessons">The lessons not cancelled still ahead for the student, in order.</param>
/// <param name="MakeUp">The ways of making up a missed topic.</param>
/// <param name="Credits">The topics counted another way.</param>
/// <param name="Groups">The groups the student was or is a member of, the latest first.</param>
public sealed record StudentTheoryDetails(
    Guid ContractId,
    Guid CourseId,
    string CourseName,
    ProgrammeGroupItem? Group,
    int PlannedHours,
    int CountedHours,
    int MissedHours,
    int AcademicHourMinutes,
    IReadOnlyList<ProgrammeTopicItem> Topics,
    IReadOnlyList<ProgrammeLessonItem> Lessons,
    MakeUpWays MakeUp,
    IReadOnlyList<TopicCreditItem> Credits,
    IReadOnlyList<ProgrammeGroupItem> Groups);

/// <summary>A material of a topic.</summary>
/// <param name="Id">The material.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Title">Its title.</param>
/// <param name="Url">The link of a link or a video.</param>
/// <param name="EmbedUrl">The address that plays a video of a known host in the page, if any.</param>
/// <param name="Body">The text of an article, in a subset of Markdown.</param>
/// <param name="DocumentId">The file of a file material.</param>
/// <param name="FileName">The name of the file.</param>
/// <param name="FileSizeBytes">The size of the file.</param>
/// <param name="Minutes">How long it takes to study, if given.</param>
/// <param name="Position">Its position among the materials of the topic.</param>
public sealed record TopicMaterialItem(
    Guid Id,
    Guid TopicId,
    MaterialKind Kind,
    string Title,
    string? Url,
    string? EmbedUrl,
    string? Body,
    Guid? DocumentId,
    string? FileName,
    long? FileSizeBytes,
    int? Minutes,
    int Position);

/// <summary>The latest self-study test of a student on a topic.</summary>
/// <param name="CheckId">The test.</param>
/// <param name="QuestionCount">How many questions it has.</param>
/// <param name="SubmittedAtUtc">When it was submitted, if it was.</param>
/// <param name="CorrectCount">How many answers were right, once submitted.</param>
/// <param name="Passed">Whether it was passed, once submitted.</param>
public sealed record TopicCheckSummary(Guid CheckId, int QuestionCount, DateTime? SubmittedAtUtc, int? CorrectCount, bool? Passed);

/// <summary>A lesson of another group that a student may come to as a guest to make up a topic.</summary>
/// <param name="Lesson">The lesson.</param>
/// <param name="FreeSeats">How many seats are free.</param>
/// <param name="Registered">Whether the student is already a guest of it.</param>
public sealed record GuestLessonOption(ProgrammeLessonItem Lesson, int FreeSeats, bool Registered);

/// <summary>A topic of a student's programme with its materials and the ways to make it up.</summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Topic">Where the student stands on it.</param>
/// <param name="Description">The description of the topic, if any.</param>
/// <param name="Materials">The materials, when open to the student; otherwise empty.</param>
/// <param name="Lessons">The student's lessons on the topic.</param>
/// <param name="MakeUp">The ways of making up a missed topic the school allows.</param>
/// <param name="CanSelfStudy">Whether the student may make the topic up by self-study now.</param>
/// <param name="QuestionCount">How many questions its test draws from, up to the size of a test.</param>
/// <param name="LastCheck">The student's latest test on it, if any.</param>
/// <param name="GuestLessons">The lessons of other groups the student may come to, when they may.</param>
public sealed record StudentTopicDetails(
    Guid ContractId,
    ProgrammeTopicItem Topic,
    string? Description,
    IReadOnlyList<TopicMaterialItem> Materials,
    IReadOnlyList<ProgrammeLessonItem> Lessons,
    MakeUpWays MakeUp,
    bool CanSelfStudy,
    int QuestionCount,
    TopicCheckSummary? LastCheck,
    IReadOnlyList<GuestLessonOption> GuestLessons);
