using AutoElite.Application.Courses;
using AutoElite.Application.Settings;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the course catalog without tracking.</summary>
internal sealed class CourseQueries(AutoEliteDbContext dbContext) : ICourseQueries
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CourseListItem>> GetListAsync(
        LicenseCategory? category, bool? isActive, CancellationToken cancellationToken = default)
    {
        var courses = dbContext.Set<Course>().AsNoTracking();
        if (category is { } wanted)
            courses = courses.Where(course => course.Category == wanted);

        if (isActive is { } active)
            courses = courses.Where(course => course.IsActive == active);

        // Categories are stored by name, so SQL would sort them alphabetically; they are sorted by their order in
        // memory instead, keeping the order of names from the database within a category.
        var rows = await courses
            .OrderBy(course => course.Name)
            .Select(course => new
            {
                course.Id,
                course.Name,
                course.Category,
                course.Price.Amount,
                course.Price.Currency,
                course.TheoryHours,
                course.PracticeHours,
                TopicCount = course.Topics.Count,
                course.IsActive,
                course.IsShownOnSite
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.OrderBy(row => row.Category).Select(row => new CourseListItem(
                row.Id, row.Name, row.Category, row.Amount, row.Currency.Code, row.TheoryHours, row.PracticeHours,
                row.TopicCount, row.IsActive, row.IsShownOnSite))
        ];
    }

    /// <inheritdoc />
    public async Task<CourseDetails?> GetAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Set<Course>().AsNoTracking()
            .Include(found => found.Topics.OrderBy(topic => topic.Position))
            .FirstOrDefaultAsync(found => found.Id == courseId, cancellationToken);

        if (course is null)
            return null;

        var materials = await dbContext.Set<TopicMaterial>().AsNoTracking()
            .Where(material => material.CourseId == courseId)
            .GroupBy(material => material.TopicId)
            .Select(group => new { TopicId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.TopicId, group => group.Count, cancellationToken);

        return new CourseDetails(
            course.Id, course.Name, course.Category, course.Price.Amount, course.Price.Currency.Code, course.TheoryHours,
            course.PracticeHours, course.Description, course.IsActive, course.IsShownOnSite,
            [
                .. course.Topics.Select(topic => new CourseTopicItem(
                    topic.Id, topic.Position, topic.Title, topic.Description, topic.AcademicHours, [.. topic.TestTopicIds],
                    materials.GetValueOrDefault(topic.Id)))
            ],
            course.TheoryPrice?.Amount);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicCourseItem>> GetShownOnSiteAsync(CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.Set<Course>().AsNoTracking()
            .Where(course => course.IsActive && course.IsShownOnSite)
            .OrderBy(course => course.Name)
            .Select(course => new
            {
                course.Id,
                course.Name,
                course.Category,
                course.Price.Amount,
                course.Price.Currency,
                course.TheoryHours,
                course.PracticeHours,
                course.Description
            })
            .ToListAsync(cancellationToken);

        // Sorted by category in memory, for the same reason as the catalog list.
        return
        [
            .. rows.OrderBy(row => row.Category).Select(row => new PublicCourseItem(
                row.Id, row.Name, row.Category, row.Amount, row.Currency.Code, row.TheoryHours, row.PracticeHours,
                row.Description))
        ];
    }
}
