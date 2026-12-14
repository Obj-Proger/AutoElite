namespace AutoElite.Application.Settings;

/// <summary>What the public website shows about the school: the profile, the branches and the courses on offer.</summary>
/// <param name="Name">The name of the school.</param>
/// <param name="Description">A description of the school, if any.</param>
/// <param name="Phone">The main phone number, if any.</param>
/// <param name="Email">The email address for questions, if any.</param>
/// <param name="Branches">The active branches, sorted by name.</param>
/// <param name="Courses">The active courses the school offers on the website, by category and then by name.</param>
/// <param name="PrivacyPolicyVersion">
/// The current version of the privacy policy, which the request form asks consent to; <see langword="null"/> while the
/// school has published none, and the form cannot be sent.
/// </param>
public sealed record PublicSchoolDetails(
    string Name,
    string? Description,
    string? Phone,
    string? Email,
    IReadOnlyList<PublicBranchItem> Branches,
    IReadOnlyList<PublicCourseItem> Courses,
    int? PrivacyPolicyVersion);

/// <summary>A branch as the website shows it.</summary>
/// <param name="Id">The identifier of the branch, which the request form may name.</param>
/// <param name="Name">The name.</param>
/// <param name="City">The city.</param>
/// <param name="Street">The street and building.</param>
/// <param name="Phone">The phone number of the branch, if any.</param>
public sealed record PublicBranchItem(Guid Id, string Name, string City, string Street, string? Phone);

/// <summary>A course as the website offers it.</summary>
/// <param name="Id">The identifier of the course.</param>
/// <param name="Name">The name.</param>
/// <param name="Category">The licence category the course prepares for.</param>
/// <param name="PriceAmount">The price.</param>
/// <param name="PriceCurrency">The ISO 4217 code of the price currency.</param>
/// <param name="TheoryHours">The theory hours.</param>
/// <param name="PracticeHours">The practice hours.</param>
/// <param name="Description">The description, if any.</param>
public sealed record PublicCourseItem(
    Guid Id,
    string Name,
    LicenseCategory Category,
    decimal PriceAmount,
    string PriceCurrency,
    int TheoryHours,
    int PracticeHours,
    string? Description);
