namespace AutoElite.Application.Courses.ShowCourseOnSite;

/// <summary>Sets whether the website offers the course.</summary>
internal sealed class ShowCourseOnSiteCommandHandler(ICourseRepository courseRepository) : ICommandHandler<ShowCourseOnSiteCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ShowCourseOnSiteCommand command, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(command.CourseId, cancellationToken);

        return course is null ? Result.Failure(ApplicationErrors.NotFound<Course>()) : course.ShowOnSite(command.IsShown);
    }
}
