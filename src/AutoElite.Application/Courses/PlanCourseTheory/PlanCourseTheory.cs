namespace AutoElite.Application.Courses.PlanCourseTheory;

/// <summary>Sets the academic hours of a topic and the topics its self-study test draws questions from.</summary>
/// <param name="CourseId">The course.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="AcademicHours">The academic hours the topic takes.</param>
/// <param name="TestTopicIds">The topics of the course the test draws from; empty for the topic itself.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record PlanCourseTopicCommand(Guid CourseId, Guid TopicId, int AcademicHours, IReadOnlyList<Guid>? TestTopicIds) : ICommand;

/// <summary>Handles <see cref="PlanCourseTopicCommand"/>.</summary>
internal sealed class PlanCourseTopicCommandHandler(ICourseRepository courseRepository) : ICommandHandler<PlanCourseTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PlanCourseTopicCommand command, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(command.CourseId, cancellationToken);

        return course is null
            ? Result.Failure(ApplicationErrors.NotFound<Course>())
            : course.PlanTopic(command.TopicId, command.AcademicHours, command.TestTopicIds ?? []);
    }
}

/// <summary>Splits the theory hours of a course evenly among its topics.</summary>
/// <param name="CourseId">The course.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SplitCourseTheoryHoursCommand(Guid CourseId) : ICommand;

/// <summary>Handles <see cref="SplitCourseTheoryHoursCommand"/>.</summary>
internal sealed class SplitCourseTheoryHoursCommandHandler(ICourseRepository courseRepository)
    : ICommandHandler<SplitCourseTheoryHoursCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SplitCourseTheoryHoursCommand command, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(command.CourseId, cancellationToken);

        return course is null ? Result.Failure(ApplicationErrors.NotFound<Course>()) : course.SplitTheoryHours();
    }
}
