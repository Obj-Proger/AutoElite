using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Vehicle"/>; the plate, stored normalized, is unique.</summary>
internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ConfigureAggregateRoot("vehicles");

        builder.HasIndex(vehicle => vehicle.Plate).IsUnique();
        builder.Property(vehicle => vehicle.Make).HasMaxLength(Vehicle.MaxMakeLength);
        builder.Property(vehicle => vehicle.Model).HasMaxLength(Vehicle.MaxModelLength);
        builder.HasOne<Branch>().WithMany().HasForeignKey(vehicle => vehicle.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="Place"/>.</summary>
internal sealed class PlaceConfiguration : IEntityTypeConfiguration<Place>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Place> builder)
    {
        builder.ConfigureAggregateRoot("places");

        builder.Property(place => place.Name).HasMaxLength(Place.MaxNameLength);
        builder.Property(place => place.MapLink).HasMaxLength(Place.MaxMapLinkLength);
        builder.Property(place => place.Description).HasMaxLength(Place.MaxDescriptionLength);
        builder.ComplexProperty(place => place.Address, address => address.MapAddress());
        builder.HasOne<Branch>().WithMany().HasForeignKey(place => place.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}
