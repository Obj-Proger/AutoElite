using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>A place where driving lessons start: a closed training ground or a meeting point in the city.</summary>
/// <remarks>A place that is no longer used is deactivated rather than deleted, because past lessons refer to it.</remarks>
public sealed class Place : AuditableEntity
{
    /// <summary>The longest name of a place.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The longest description of a place.</summary>
    public const int MaxDescriptionLength = 2000;

    /// <summary>The longest link to a map.</summary>
    public const int MaxMapLinkLength = 2000;

    /// <summary>Gets the name of the place.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets what the place is.</summary>
    public PlaceKind Kind { get; private set; }

    /// <summary>Gets the address of the place.</summary>
    public Address Address { get; private set; } = null!;

    /// <summary>Gets the link to the place on a map, or <see langword="null"/> to find it by its address.</summary>
    public string? MapLink { get; private set; }

    /// <summary>Gets the description (how to find it, what is available), if any.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the identifier of the branch the place belongs to, or <see langword="null"/> if shared.</summary>
    public Guid? BranchId { get; private set; }

    /// <summary>Gets a value indicating whether the place is in use.</summary>
    public bool IsActive { get; private set; }

    private Place(Guid id) : base(id)
    {
        IsActive = true;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private Place()
    {
    }

    /// <summary>Adds a place.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="kind">What the place is.</param>
    /// <param name="address">The validated address.</param>
    /// <param name="mapLink">A web address of the place on a map, if any.</param>
    /// <param name="description">An optional description.</param>
    /// <param name="branchId">The branch, if any.</param>
    /// <returns>The place, or the first validation failure encountered.</returns>
    public static Result<Place> Create(
        string? name, PlaceKind kind, Address address, string? mapLink, string? description, Guid? branchId)
    {
        var place = new Place(Guid.CreateVersion7());
        var result = place.UpdateDetails(name, kind, address, mapLink, description, branchId);

        return result.IsSuccess ? place : Result.Failure<Place>(result.Error);
    }

    /// <summary>Replaces the details of the place. The rules are the same as in <see cref="Create"/>.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="kind">What the place is.</param>
    /// <param name="address">The validated address.</param>
    /// <param name="mapLink">A web address of the place on a map, if any.</param>
    /// <param name="description">An optional description.</param>
    /// <param name="branchId">The branch, if any.</param>
    /// <returns>A failure if the place is inactive, or the first validation failure encountered.</returns>
    public Result UpdateDetails(
        string? name, PlaceKind kind, Address address, string? mapLink, string? description, Guid? branchId)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (!IsActive)
            return Result.Failure(DomainErrors.Place.CannotModifyInactive);

        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.Place.NameEmpty, DomainErrors.Place.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        var kindResult = Guard.DefinedEnum(kind, DomainErrors.Place.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure(kindResult.Error);

        var linkResult = ValidateMapLink(mapLink);
        if (linkResult.IsFailure)
            return Result.Failure(linkResult.Error);

        var descriptionResult = Guard.OptionalText(description, MaxDescriptionLength, DomainErrors.Place.DescriptionTooLong);
        if (descriptionResult.IsFailure)
            return Result.Failure(descriptionResult.Error);

        if (branchId == Guid.Empty)
            return Result.Failure(DomainErrors.Place.BranchIdEmpty);

        Name = nameResult.Value;
        Kind = kind;
        Address = address;
        MapLink = linkResult.Value;
        Description = descriptionResult.Value;
        BranchId = branchId;

        return Result.Success();
    }

    /// <summary>Stops using the place.</summary>
    /// <returns>A failure if the place is already inactive.</returns>
    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Failure(DomainErrors.Place.AlreadyInactive);

        IsActive = false;

        return Result.Success();
    }

    /// <summary>Starts using the place again.</summary>
    /// <returns>A failure if the place is already active.</returns>
    public Result Reactivate()
    {
        if (IsActive)
            return Result.Failure(DomainErrors.Place.AlreadyActive);

        IsActive = true;

        return Result.Success();
    }

    private static Result<string?> ValidateMapLink(string? link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return Result.Success<string?>(null);

        var trimmed = link.Trim();

        return trimmed.Length <= MaxMapLinkLength
               && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? Result.Success<string?>(trimmed)
            : Result.Failure<string?>(DomainErrors.Place.MapLinkNotValid);
    }
}
