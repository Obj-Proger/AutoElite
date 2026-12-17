using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// An additional service on a contract: the service of the catalog with its name, unit and price copied when it was
/// added, how many units, and whether the school has provided it. Part of the contract aggregate.
/// </summary>
public sealed class ContractServiceLine : BaseEntity
{
    /// <summary>The most units of a service on one contract.</summary>
    public const int MaxQuantity = 1000;

    /// <summary>Gets the identifier of the service in the catalog.</summary>
    public Guid ServiceId { get; private set; }

    /// <summary>Gets the name of the service, as it was when added.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets what one unit of the service is.</summary>
    public ServiceUnit Unit { get; private set; }

    /// <summary>Gets the price of one unit, as it was when added.</summary>
    public Money UnitPrice { get; private set; } = null!;

    /// <summary>Gets how many units the contract includes.</summary>
    public int Quantity { get; private set; }

    /// <summary>Gets a value indicating whether the school has provided the service, which a refund takes into account.</summary>
    public bool IsProvided { get; private set; }

    /// <summary>Gets the UTC time the service was added.</summary>
    public DateTime AddedAtUtc { get; private set; }

    /// <summary>Gets the price of the line: the unit price times the quantity.</summary>
    public Money Total => Money.Create(UnitPrice.Amount * Quantity, UnitPrice.Currency).Value;

    private ContractServiceLine(Guid id, AdditionalService service, int quantity, DateTime utcNow) : base(id)
    {
        ServiceId = service.Id;
        Name = service.Name;
        Unit = service.Unit;
        UnitPrice = service.Price;
        Quantity = quantity;
        AddedAtUtc = utcNow;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private ContractServiceLine()
    {
    }

    /// <summary>Validates and creates a line. Called only by <see cref="Contract.AddService"/>.</summary>
    internal static Result<ContractServiceLine> Create(AdditionalService service, int quantity, DateTime utcNow)
    {
        if (quantity is < 1 or > MaxQuantity)
            return Result.Failure<ContractServiceLine>(DomainErrors.Contract.ServiceQuantityOutOfRange);

        return new ContractServiceLine(Guid.CreateVersion7(), service, quantity, utcNow);
    }

    /// <summary>Records whether the service has been provided. Called only by the contract.</summary>
    internal void MarkProvided(bool isProvided) => IsProvided = isProvided;
}
