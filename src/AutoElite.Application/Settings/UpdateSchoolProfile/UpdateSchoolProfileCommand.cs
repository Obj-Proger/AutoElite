namespace AutoElite.Application.Settings.UpdateSchoolProfile;

/// <summary>
/// Replaces the section «School profile» of the settings: what the public website says about the school, its name, a
/// description and its contacts, and the school's time zone.
/// </summary>
/// <param name="Name">The name of the school.</param>
/// <param name="Description">A description of the school for the start page of the website, if any.</param>
/// <param name="Phone">The main phone number in E.164 format, if any; each branch may have its own.</param>
/// <param name="Email">The email address for questions, if any.</param>
/// <param name="TimeZoneId">
/// The IANA identifier of the school's time zone, for example <c>Asia/Yekaterinburg</c>; times of records not tied to
/// a branch are shown in it.
/// </param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateSchoolProfileCommand(
    string? Name, string? Description, string? Phone, string? Email, string? TimeZoneId) : ICommand;
