using AutoElite.Application.Contracts;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeContractRepository : InMemoryRepository<Contract>, IContractRepository
{
    public Task<bool> NumberExistsAsync(string number, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(contract => string.Equals(contract.Number, number, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<Contract>> GetActiveCuratedByAsync(Guid curatorId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Contract>>(
            [.. Items.Where(contract => contract.CuratorId == curatorId && contract.Status == ContractStatus.Active)]);

    public Task<IReadOnlyList<Contract>> GetActiveWithInstallmentsDueAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Contract>>(
            [
                .. Items.Where(contract => contract.Status == ContractStatus.Active
                    && contract.Installments.Any(part => part.DueDate >= from && part.DueDate <= to))
            ]);

    public Task<IReadOnlyList<Contract>> GetOpenOfStudentAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Contract>>(
            [.. Items.Where(contract => contract.StudentId == studentId && contract.Status != ContractStatus.Terminated)]);

    public Task<IReadOnlyList<Contract>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Contract>>([.. Items.Where(item => ids.Contains(item.Id))]);
}
