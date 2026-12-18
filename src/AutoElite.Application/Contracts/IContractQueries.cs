using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.Contracts;

/// <summary>Reads contracts for queries.</summary>
public interface IContractQueries
{
    /// <summary>
    /// Reads one page of the contracts that match the filter and are inside the scope, the latest start first.
    /// </summary>
    /// <param name="filter">The conditions of the list.</param>
    /// <param name="scope">The branches the caller may see; contracts without a branch are in every scope.</param>
    /// <param name="page">The page to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PagedList<ContractListItem>> GetListAsync(
        ContractListFilter filter, DataScope scope, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Counts the contracts of the list at each stage; the stage of the filter itself is ignored.</summary>
    /// <param name="filter">The conditions of the list.</param>
    /// <param name="scope">The branches the caller may see.</param>
    /// <param name="medicalCertificateEndsBy">The day by which a medical certificate counts as ending.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<ContractStageCounts> GetStageCountsAsync(
        ContractListFilter filter, DataScope scope, DateOnly medicalCertificateEndsBy, CancellationToken cancellationToken = default);

    /// <summary>Reads all contracts of a student, the latest start first; a student has only a few.</summary>
    /// <param name="studentId">The identifier of the student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<ContractListItem>> GetOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Reads the card of a contract.</summary>
    /// <param name="contractId">The identifier of the contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card, or <see langword="null"/> if the contract does not exist.</returns>
    Task<ContractDetails?> GetDetailsAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the current curator of a student: the curator of the student's active contract that started last, or
    /// else of the contract that started last, among the contracts that have one.
    /// </summary>
    /// <param name="studentId">The identifier of the student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The curator, or <see langword="null"/> if no contract of the student has one.</returns>
    Task<ContractCurator?> GetStudentCuratorAsync(Guid studentId, CancellationToken cancellationToken = default);
}
