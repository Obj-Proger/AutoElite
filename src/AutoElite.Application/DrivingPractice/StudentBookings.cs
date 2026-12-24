using AutoElite.Application.Courses;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>
/// Collects what the limits of booking are checked against. The limits of a day and of a week and the count of active
/// bookings follow the student over all of their contracts; the hours are those of one contract. Days are local to the
/// branch of the contract.
/// </summary>
internal sealed class StudentBookings(
    IDrivingPracticeReader reader,
    IPracticeProfileRepository profileRepository,
    ICourseRepository courseRepository,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    /// <summary>Reads the state of a contract.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<StudentBookingState> LoadAsync(Contract contract, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = await localTimes.TodayAsync(utcNow, contract.BranchId, cancellationToken);
        var course = await courseRepository.GetByIdAsync(contract.CourseId, cancellationToken)
            ?? throw new InvalidOperationException($"The course {contract.CourseId} of the contract {contract.Id} is missing.");
        var profile = await profileRepository.GetOfContractAsync(contract.Id, cancellationToken);
        var lessons = await reader.GetLessonsAsync(contract.StudentId, cancellationToken);

        var counted = new List<CountedLesson>(lessons.Count);
        foreach (var lesson in lessons)
        {
            var day = DateOnly.FromDateTime(await localTimes.ToLocalAsync(lesson.StartUtc, contract.BranchId, cancellationToken));
            counted.Add(new CountedLesson(day, lesson.Hours, lesson.IsActive && lesson.StartUtc > utcNow));
        }

        var booked = lessons.Where(lesson => lesson.IsActive && lesson.ContractId == contract.Id).Sum(lesson => lesson.Hours);
        var ownInstructorId = profile?.InstructorId;

        return new StudentBookingState(
            today,
            counted,
            PracticeHours.Of(contract, course.PracticeHours, booked),
            contract.Price.IsPositive ? contract.PaidAmount.Amount / contract.Price.Amount : 1m,
            contract.OverdueOn(today).IsOverdue,
            ownInstructorId,
            ownInstructorId is { } id && !await reader.HasFreeWindowAsync(
                id, contract, utcNow, utcNow.AddDays(PracticeRules.OwnInstructorDays), cancellationToken));
    }

    /// <summary>Checks a slot against the limits of the school, as for a booking by the student.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="state">The state of the contract, if already read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A failure that names the first limit the booking breaks.</returns>
    public async Task<Result> CheckAsync(
        Contract contract, DrivingSlot slot, StudentBookingState? state, CancellationToken cancellationToken)
    {
        var rules = (await settingsProvider.GetAsync(cancellationToken)).PracticeRules;
        state ??= await LoadAsync(contract, cancellationToken);
        var localStart = await localTimes.ToLocalAsync(slot.Time.StartUtc, contract.BranchId, cancellationToken);

        return DrivingBookingPolicy.Check(rules, state, slot.InstructorId, DateOnly.FromDateTime(localStart), slot.Hours);
    }
}
