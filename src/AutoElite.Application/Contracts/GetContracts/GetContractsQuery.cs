using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.Contracts.GetContracts;

/// <summary>
/// Reads a page of the contract list for staff, the latest start first. Managers see the contracts of their branch
/// and those without a branch.
/// </summary>
/// <param name="Search">Text to find in the contract number or the student's name or email.</param>
/// <param name="Status">Only contracts in this status.</param>
/// <param name="CourseId">Only contracts for this course.</param>
/// <param name="BranchId">Only contracts of this branch.</param>
/// <param name="StudentId">Only contracts of this student.</param>
/// <param name="HasDebt">Only contracts with, or only without, an amount still owed.</param>
/// <param name="CuratorId">Only contracts this manager curates: the list «My students».</param>
/// <param name="Stage">Only contracts at this stage of the way to the licence.</param>
/// <param name="MedicalCertificateEnding">
/// Only active contracts whose student's medical certificate ends within the reminder days of the school, or has ended.
/// </param>
/// <param name="Page">The page number, starting from 1.</param>
/// <param name="PageSize">The number of contracts per page.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetContractsQuery(
    string? Search = null,
    ContractStatus? Status = null,
    Guid? CourseId = null,
    Guid? BranchId = null,
    Guid? StudentId = null,
    bool? HasDebt = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    Guid? CuratorId = null,
    StudentStage? Stage = null,
    bool MedicalCertificateEnding = false) : IQuery<PagedList<ContractListItem>>, IPagedQuery;
