using AutoElite.Application.Contracts;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds contracts.</summary>
internal sealed class ContractRepository(AutoEliteDbContext dbContext) : Repository<Contract>(dbContext), IContractRepository
{
    /// <inheritdoc />
    public Task<bool> NumberExistsAsync(string number, CancellationToken cancellationToken = default) =>
        Aggregates.AnyAsync(contract => contract.Number == number, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Contract>> GetActiveCuratedByAsync(Guid curatorId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(contract => contract.CuratorId == curatorId && contract.Status == ContractStatus.Active)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Contract>> GetActiveWithInstallmentsDueAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(contract => contract.Status == ContractStatus.Active
                && contract.Installments.Any(part => part.DueDate >= from && part.DueDate <= to))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Contract>> GetOpenOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await Aggregates
            .Where(contract => contract.StudentId == studentId && contract.Status != ContractStatus.Terminated)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Contract>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(contract => ids.Contains(contract.Id)).AsSplitQuery().ToListAsync(cancellationToken);
}
