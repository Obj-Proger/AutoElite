namespace AutoElite.Mobile.Pages;

/// <summary>A student to transfer to another group of their course, passed to the page of the transfer.</summary>
/// <param name="ContractId">The contract of the student.</param>
/// <param name="Student">The name of the student.</param>
/// <param name="CourseId">The course, whose groups the student may go to.</param>
/// <param name="GroupName">The name of the current group.</param>
/// <param name="GroupId">The current group.</param>
public sealed record TransferRequest(Guid ContractId, string Student, Guid CourseId, string GroupName, Guid GroupId);
