namespace AutoElite.Application.Courses;

/// <summary>A course in the catalog list.</summary>
/// <param name="Id">The identifier of the course.</param>
/// <param name="Name">The name.</param>
/// <param name="Category">The licence category the course prepares for.</param>
/// <param name="PriceAmount">The price.</param>
/// <param name="PriceCurrency">The ISO 4217 code of the price currency.</param>
/// <param name="TheoryHours">The theory hours.</param>
/// <param name="PracticeHours">The practice hours.</param>
/// <param name="TopicCount">The number of topics in the curriculum.</param>
/// <param name="IsActive">Whether new contracts and groups may use the course.</param>
/// <param name="IsShownOnSite">Whether the public website offers the course while it is active.</param>
public sealed record CourseListItem(
    Guid Id,
    string Name,
    LicenseCategory Category,
    decimal PriceAmount,
    string PriceCurrency,
    int TheoryHours,
    int PracticeHours,
    int TopicCount,
    bool IsActive,
    bool IsShownOnSite);

/// <summary>A topic of a course curriculum.</summary>
/// <param name="Id">The identifier of the topic.</param>
/// <param name="Position">The one-based position in the curriculum.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The description, if any.</param>
/// <param name="AcademicHours">The academic hours the topic takes; 0 while not planned.</param>
/// <param name="TestTopicIds">The topics its self-study test draws questions from; empty for the topic itself.</param>
/// <param name="MaterialCount">How many materials the topic has.</param>
public sealed record CourseTopicItem(
    Guid Id,
    int Position,
    string Title,
    string? Description,
    int AcademicHours = 0,
    IReadOnlyList<Guid>? TestTopicIds = null,
    int MaterialCount = 0);

/// <summary>A course with its curriculum.</summary>
/// <param name="Id">The identifier of the course.</param>
/// <param name="Name">The name.</param>
/// <param name="Category">The licence category the course prepares for.</param>
/// <param name="PriceAmount">The price.</param>
/// <param name="PriceCurrency">The ISO 4217 code of the price currency.</param>
/// <param name="TheoryHours">The theory hours.</param>
/// <param name="PracticeHours">The practice hours.</param>
/// <param name="Description">The description, if any.</param>
/// <param name="IsActive">Whether new contracts and groups may use the course.</param>
/// <param name="IsShownOnSite">Whether the public website offers the course while it is active.</param>
/// <param name="Topics">The topics in curriculum order.</param>
/// <param name="TheoryPriceAmount">
/// The part of the price that pays for theory, or <see langword="null"/> when theory and driving share the price by
/// their hours.
/// </param>
public sealed record CourseDetails(
    Guid Id,
    string Name,
    LicenseCategory Category,
    decimal PriceAmount,
    string PriceCurrency,
    int TheoryHours,
    int PracticeHours,
    string? Description,
    bool IsActive,
    bool IsShownOnSite,
    IReadOnlyList<CourseTopicItem> Topics,
    decimal? TheoryPriceAmount = null);
