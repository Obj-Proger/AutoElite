using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A paid service of the school's catalog beyond the course, such as an extra hour of driving, a retake of the internal
/// exam or the car for the exam at the traffic police. Added to a contract, it raises the contract's price.
/// </summary>
/// <remarks>
/// A contract copies the name and price when the service is added (<see cref="ContractServiceLine"/>). A service that
/// contracts use can only be hidden, which the application checks.
/// </remarks>
public sealed class AdditionalService : AuditableEntity
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The longest description.</summary>
    public const int MaxDescriptionLength = 300;

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets what the service includes, if told, such as «With an instructor».</summary>
    public string? Description { get; private set; }

    /// <summary>Gets what one unit of the service is.</summary>
    public ServiceUnit Unit { get; private set; }

    /// <summary>Gets the price of one unit.</summary>
    public Money Price { get; private set; } = null!;

    /// <summary>Gets a value indicating whether the service is no longer offered for contracts.</summary>
    public bool IsHidden { get; private set; }

    private AdditionalService(Guid id) : base(id)
    {
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private AdditionalService()
    {
    }

    /// <summary>Adds a service to the catalog.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="description">What the service includes, if told.</param>
    /// <param name="unit">What one unit is.</param>
    /// <param name="price">The price of one unit, greater than zero.</param>
    /// <returns>The service, or the first validation failure encountered.</returns>
    public static Result<AdditionalService> Create(string? name, string? description, ServiceUnit unit, Money price)
    {
        var service = new AdditionalService(Guid.CreateVersion7());
        var result = service.Update(name, description, unit, price);

        return result.IsFailure ? Result.Failure<AdditionalService>(result.Error) : service;
    }

    /// <summary>Changes the service; contracts that already have it keep the price they got.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="description">What the service includes, if told.</param>
    /// <param name="unit">What one unit is.</param>
    /// <param name="price">The price of one unit, greater than zero.</param>
    /// <returns>Success, or the first validation failure encountered.</returns>
    public Result Update(string? name, string? description, ServiceUnit unit, Money price)
    {
        ArgumentNullException.ThrowIfNull(price);

        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.AdditionalService.NameEmpty, DomainErrors.AdditionalService.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        var descriptionResult = Guard.OptionalText(description, MaxDescriptionLength, DomainErrors.AdditionalService.DescriptionTooLong);
        if (descriptionResult.IsFailure)
            return Result.Failure(descriptionResult.Error);

        var unitResult = Guard.DefinedEnum(unit, DomainErrors.AdditionalService.UnitNotDefined);
        if (unitResult.IsFailure)
            return Result.Failure(unitResult.Error);

        if (!price.IsPositive)
            return Result.Failure(DomainErrors.AdditionalService.PriceNotPositive);

        Name = nameResult.Value;
        Description = descriptionResult.Value;
        Unit = unit;
        Price = price;

        return Result.Success();
    }

    /// <summary>Stops offering the service for contracts; the contracts that have it keep it.</summary>
    public void Hide() => IsHidden = true;

    /// <summary>Offers the service for contracts again.</summary>
    public void Show() => IsHidden = false;
}
