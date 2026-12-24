using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Vehicle"/> with its planned services; the plate, stored normalized, is unique.</summary>
internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    /// <summary>The name of the shadow foreign key from a planned service to its vehicle.</summary>
    public const string VehicleKey = "VehicleId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ConfigureAggregateRoot("vehicles");

        builder.HasIndex(vehicle => vehicle.Plate).IsUnique();
        builder.Property(vehicle => vehicle.Make).HasMaxLength(Vehicle.MaxMakeLength);
        builder.Property(vehicle => vehicle.Model).HasMaxLength(Vehicle.MaxModelLength);
        builder.Property(vehicle => vehicle.RepairReason).HasMaxLength(Vehicle.MaxRepairReasonLength);
        builder.HasOne<Branch>().WithMany().HasForeignKey(vehicle => vehicle.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(vehicle => vehicle.InstructorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(vehicle => vehicle.MaintenanceRules).WithOne().HasForeignKey(VehicleKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(vehicle => vehicle.MaintenanceRules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="MaintenanceRule"/>; a vehicle has one plan for each kind of work.</summary>
internal sealed class MaintenanceRuleConfiguration : IEntityTypeConfiguration<MaintenanceRule>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MaintenanceRule> builder)
    {
        builder.ConfigureChild("maintenance_rules", VehicleConfiguration.VehicleKey);

        builder.HasOne<ListItem>().WithMany().HasForeignKey(rule => rule.WorkId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(VehicleConfiguration.VehicleKey, nameof(MaintenanceRule.WorkId)).IsUnique();
    }
}

/// <summary>Maps <see cref="VehiclePaper"/>.</summary>
internal sealed class VehiclePaperConfiguration : IEntityTypeConfiguration<VehiclePaper>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<VehiclePaper> builder)
    {
        builder.ConfigureAggregateRoot("vehicle_papers");

        builder.Property(paper => paper.Number).HasMaxLength(VehiclePaper.MaxNumberLength);
        builder.Property(paper => paper.Note).HasMaxLength(VehiclePaper.MaxNoteLength);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(paper => paper.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ListItem>().WithMany().HasForeignKey(paper => paper.KindId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(paper => new { paper.VehicleId, paper.KindId });
        builder.HasIndex(paper => paper.ValidUntil);
    }
}

/// <summary>Maps <see cref="VehicleEvent"/>.</summary>
internal sealed class VehicleEventConfiguration : IEntityTypeConfiguration<VehicleEvent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<VehicleEvent> builder)
    {
        builder.ConfigureAggregateRoot("vehicle_events");

        builder.ComplexProperty(entry => entry.Cost, cost => cost.MapMoney());
        builder.Property(entry => entry.Comment).HasMaxLength(VehicleEvent.MaxCommentLength);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(entry => entry.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ListItem>().WithMany().HasForeignKey(entry => entry.WorkId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.VehicleId, entry.HappenedOn });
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
