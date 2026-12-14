namespace AutoElite.Application.Courses.ShowCourseOnSite;

/// <summary>Shows an active course on the public website with its price, or hides it from there.</summary>
/// <param name="CourseId">The identifier of the course.</param>
/// <param name="IsShown">Whether the website offers the course.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ShowCourseOnSiteCommand(Guid CourseId, bool IsShown) : ICommand;
