using AutoElite.Application.Settings;
using AutoElite.Application.StudyGroups;

namespace AutoElite.Application.Exams.ScheduleExam;

/// <summary>Checks that the caller is the responsible instructor of the group, loads the template, checks the examiner and schedules the exam.</summary>
internal sealed class ScheduleExamCommandHandler(
    IRepository<Exam> examRepository,
    IStudyGroupRepository groupRepository,
    IRepository<TestTemplate> templateRepository,
    Examiners examiners,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<ScheduleExamCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(ScheduleExamCommand command, CancellationToken cancellationToken)
    {
        var group = await groupRepository.GetByIdAsync(command.GroupId, cancellationToken);
        if (group is null || group.TheoryInstructorId != currentUser.GetRequiredUserId())
            return Result.Failure<Guid>(ApplicationErrors.NotFound<StudyGroup>());

        TestTemplate? template = null;
        if (command.TestTemplateId is { } templateId)
        {
            template = await templateRepository.GetByIdAsync(templateId, cancellationToken);
            if (template is null)
                return Result.Failure<Guid>(ApplicationErrors.NotFound<TestTemplate>());
        }

        var (callerId, utcNow) = (currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
        var duration = command.DurationMinutes ?? (await settingsProvider.GetAsync(cancellationToken)).MinutesOf(command.Kind);
        var examResult = Exam.Schedule(group, command.Kind, template, command.ScheduledAtUtc, utcNow, duration);
        if (examResult.IsFailure)
            return Result.Failure<Guid>(examResult.Error);

        if ((command.ExaminerId ?? (command.Kind == ExamKind.Theory ? callerId : null)) is { } examinerId)
        {
            var examinerResult = await examiners.CheckAsync(examinerId, command.Kind, group.BranchId, cancellationToken);
            if (examinerResult.IsSuccess)
                examinerResult = examResult.Value.AssignExaminer(examinerId, duration, callerId, utcNow);

            if (examinerResult.IsFailure)
                return Result.Failure<Guid>(examinerResult.Error);
        }

        examRepository.Add(examResult.Value);

        return examResult.Value.Id;
    }
}
