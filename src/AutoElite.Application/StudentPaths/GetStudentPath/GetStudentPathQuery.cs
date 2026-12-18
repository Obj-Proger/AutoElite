namespace AutoElite.Application.StudentPaths.GetStudentPath;

/// <summary>
/// Reads a student's way to the licence on a contract: the stage, the admission, the exams, the medical certificate and
/// the certificate. Staff read the contracts of their scope; a student reads their own.
/// </summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
public sealed record GetStudentPathQuery(Guid ContractId) : IQuery<StudentPathDetails>;
