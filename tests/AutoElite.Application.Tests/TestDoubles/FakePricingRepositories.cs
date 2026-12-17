using AutoElite.Application.Pricing;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeDiscountRepository : InMemoryRepository<Discount>, IDiscountRepository
{
    public Task<IReadOnlyList<Discount>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Discount>>([.. Items.OrderBy(discount => discount.Name, StringComparer.Ordinal)]);
}

internal sealed class FakeAdditionalServiceRepository : InMemoryRepository<AdditionalService>, IAdditionalServiceRepository
{
    public Task<IReadOnlyList<AdditionalService>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AdditionalService>>([.. Items.OrderBy(service => service.Name, StringComparer.Ordinal)]);
}

internal sealed class FakeScheduleTemplateRepository : InMemoryRepository<PaymentScheduleTemplate>, IScheduleTemplateRepository
{
    /// <summary>Creates the catalog with the built-in templates, as the database migration does.</summary>
    public static FakeScheduleTemplateRepository WithBuiltIns()
    {
        var repository = new FakeScheduleTemplateRepository();
        foreach (var builtIn in BuiltInScheduleTemplates.All)
            repository.Seed(PaymentScheduleTemplate.FromBuiltIn(builtIn));

        return repository;
    }

    public Task<IReadOnlyList<PaymentScheduleTemplate>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PaymentScheduleTemplate>>([.. Items.OrderBy(template => template.SortOrder)]);
}
