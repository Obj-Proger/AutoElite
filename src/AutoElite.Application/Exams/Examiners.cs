using AutoElite.Application.Users;

namespace AutoElite.Application.Exams;

/// <summary>An instructor who can conduct an exam.</summary>
/// <param name="Id">The instructor.</param>
/// <param name="Name">The full name.</param>
public sealed record ExaminerItem(Guid Id, string Name);

/// <summary>Checks that a user can conduct an exam: driving instructors conduct practice exams, theory instructors theory ones.</summary>
internal sealed class Examiners(StaffMembers staffMembers)
{
    /// <summary>Returns the role that conducts the exams of a kind.</summary>
    /// <param name="kind">Theory or practice.</param>
    public static UserRole RoleOf(ExamKind kind) =>
        kind == ExamKind.Practice ? UserRole.DrivingInstructor : UserRole.TheoryInstructor;

    /// <summary>Checks that the user is an active instructor of the kind who works with the branch.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="kind">Theory or practice.</param>
    /// <param name="branchId">The branch of the group, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(Guid userId, ExamKind kind, Guid? branchId, CancellationToken cancellationToken) =>
        await staffMembers.CheckAsync(userId, RoleOf(kind), branchId, cancellationToken) == StaffCheck.Suitable
            ? Result.Success()
            : Result.Failure(ApplicationErrors.Exam.ExaminerNotSuitable);
}
