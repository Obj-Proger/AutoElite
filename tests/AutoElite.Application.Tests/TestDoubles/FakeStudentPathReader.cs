using AutoElite.Application.StudentPaths;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Returns the records a test sets, the same for every contract, and counts nothing it was not told.</summary>
internal sealed class FakeStudentPathReader : IStudentPathReader
{
    /// <summary>Gets or sets the records of every contract: by default a student with all the training done.</summary>
    public StudentPathRecords Records { get; set; } = new(10, 10, 10, 0, 0m, [true, true, true], null, [], []);

    /// <summary>Gets the number of other results of an exam part, by contract and part, which a test sets.</summary>
    public Dictionary<(Guid ContractId, ExamKind Kind), int> OtherResults { get; } = [];

    /// <summary>Gets or sets the number <see cref="SuggestCertificateNumberAsync"/> returns.</summary>
    public string SuggestedCertificateNumber { get; set; } = "000001";

    /// <summary>Gets the certificate numbers already issued, by contract.</summary>
    public Dictionary<Guid, string> IssuedNumbers { get; } = [];

    /// <summary>Gets the open contracts the job refreshes.</summary>
    public List<Guid> OpenContractIds { get; } = [];

    /// <summary>Gets the students whose medical certificate ends, with the day it ends.</summary>
    public Dictionary<Guid, DateOnly> MedicalCertificatesEnding { get; } = [];

    public Task<StudentPathRecords> ReadAsync(
        Contract contract, TimeZoneInfo timeZone, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(Records);

    public Task<int> CountOtherExamResultsAsync(
        Guid contractId, ExamKind kind, Guid exceptExamId, CancellationToken cancellationToken = default) =>
        Task.FromResult(OtherResults.GetValueOrDefault((contractId, kind)));

    public Task<string> SuggestCertificateNumberAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(SuggestedCertificateNumber);

    public Task<bool> CertificateNumberTakenAsync(string number, Guid exceptContractId, CancellationToken cancellationToken = default) =>
        Task.FromResult(IssuedNumbers.Any(
            pair => pair.Key != exceptContractId && string.Equals(pair.Value, number, StringComparison.Ordinal)));

    public Task<IReadOnlyList<Guid>> GetOpenContractIdsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>([.. OpenContractIds]);

    public Task<IReadOnlyList<Guid>> GetStudentsWithMedicalCertificateEndingAsync(
        DateOnly endsBy, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>([.. MedicalCertificatesEnding.Where(pair => pair.Value <= endsBy).Select(pair => pair.Key)]);

    /// <summary>Gets admission rules that require nothing, so that every student is admitted.</summary>
    public static AdmissionRules NothingRequired { get; } = new(false, 100, false, false, false, 3, false);
}
