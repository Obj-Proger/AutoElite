using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Lists;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingSlots.CompleteDrivingLesson;

/// <summary>Creates the grades and completes the lesson on the slot and on the contract in one unit of work.</summary>
internal sealed class CompleteDrivingLessonCommandHandler(
    DrivingSlotAccess slotAccess,
    IContractRepository contractRepository,
    DrivingContractAccess contractAccess,
    IListItemRepository listRepository,
    IRepository<Vehicle> vehicleRepository,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider) : ICommandHandler<CompleteDrivingLessonCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(CompleteDrivingLessonCommand command, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadOwnAsync(command.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return slotResult;

        var gradesResult = await CreateGradesAsync(command.Grades ?? [], cancellationToken);
        if (gradesResult.IsFailure)
            return gradesResult;

        var slot = slotResult.Value;
        var contractResult = await BookedContract.LoadAsync(slot, contractRepository, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var settings = await settingsProvider.GetAsync(cancellationToken);

        if (settings.OdometerRequired && command.OdometerKm is null)
            return Result.Failure(ApplicationErrors.DrivingSlot.OdometerRequired);

        var outcome = new LessonOutcome(
            command.ActualHours, gradesResult.Value, command.Note, command.ColleagueNote, command.OdometerKm);
        var result = slot.Complete(
            contractResult.Value, outcome, settings.QualityWindowSize, timeProvider.GetUtcNow().UtcDateTime);

        // The instructor opens grades to the student in the same form that records them.
        if (result.IsSuccess && command.OpenSkillIds is { } openSkillIds)
            (await contractAccess.ProfileAsync(contractResult.Value, cancellationToken)).OpenSkills(openSkillIds);

        return result.IsSuccess && command.OdometerKm is { } odometer
            ? await RecordOdometerAsync(slot, odometer, cancellationToken)
            : result;
    }

    private async Task<Result> RecordOdometerAsync(DrivingSlot slot, int odometerKm, CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(slot.VehicleId, cancellationToken);

        return vehicle?.RecordOdometer(odometerKm, slot.Time.EndUtc) ?? Result.Success();
    }

    private async Task<Result<IReadOnlyList<SkillGrade>>> CreateGradesAsync(
        IReadOnlyList<SkillGradeInput> inputs, CancellationToken cancellationToken)
    {
        // A skill hidden since the form was opened still counts: the lesson may have been recorded without a connection.
        var skills = inputs.Count == 0 ? [] : await listRepository.GetListAsync(SchoolList.DrivingSkills, cancellationToken);
        if (inputs.Any(input => skills.All(skill => skill.Id != input.SkillId)))
            return Result.Failure<IReadOnlyList<SkillGrade>>(ApplicationErrors.NotFound<ListItem>());

        var grades = new List<SkillGrade>(inputs.Count);
        foreach (var input in inputs)
        {
            var gradeResult = SkillGrade.Create(input.SkillId, input.Grade);
            if (gradeResult.IsFailure)
                return Result.Failure<IReadOnlyList<SkillGrade>>(gradeResult.Error);

            grades.Add(gradeResult.Value);
        }

        return grades;
    }
}
