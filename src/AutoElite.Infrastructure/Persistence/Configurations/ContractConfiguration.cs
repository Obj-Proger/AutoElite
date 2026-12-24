using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Contract"/>: the number is unique; the debt is computed from the price and the amount paid and is
/// not stored, while the quality score is, because it depends on the window the school had set when it was computed.
/// </summary>
internal sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    /// <summary>The foreign key of the service lines and the parts of the schedule to the contract.</summary>
    public const string ContractKey = "ContractId";

    /// <summary>The digits of the theory share, from 0 to 1 with <see cref="Contract.TheoryShareDecimals"/> decimals.</summary>
    private const int SharePrecision = 9;

    /// <summary>The digits of practice hours, enough for <see cref="Course.MaxHours"/> with two decimals.</summary>
    private const int HoursPrecision = 7;

    /// <summary>The digits of a grade or the quality score, from 1.00 to 5.00.</summary>
    private const int GradePrecision = 3;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ConfigureAggregateRoot("contracts");

        builder.Property(contract => contract.Number).HasMaxLength(Contract.MaxNumberLength);
        builder.HasIndex(contract => contract.Number).IsUnique();
        builder.Property(contract => contract.TerminationReason).HasMaxLength(Contract.MaxTerminationReasonLength);
        builder.ComplexProperty(contract => contract.Price, price => price.MapMoney());
        builder.ComplexProperty(contract => contract.PaidAmount, paid => paid.MapMoney());
        builder.ComplexProperty(contract => contract.CoursePrice, price => price.MapMoney());
        builder.ComplexProperty(contract => contract.DiscountAmount, discount => discount.MapMoney());
        builder.Property(contract => contract.TheoryShare).HasPrecision(SharePrecision, Contract.TheoryShareDecimals);

        // The discount is a copy of the catalog's at the time it was given; the parties are details read with the
        // contract and never searched by, so each is one JSON column, null when there is none.
        builder.ComplexProperty(contract => contract.Discount, discount =>
        {
            discount.ToJson();
            discount.MapReadOnlyProperties();
            discount.Property(value => value.Kind).HasConversion<string>();
            discount.Property(value => value.Scope).HasConversion<string>();
        });
        builder.ComplexProperty(contract => contract.CustomerPerson, person => person.MapContractPerson());
        builder.ComplexProperty(contract => contract.Representative, person => person.MapContractPerson());
        builder.ComplexProperty(contract => contract.CustomerOrganization, organization =>
        {
            organization.ToJson();
            organization.MapReadOnlyProperties();
        });
        builder.Ignore(contract => contract.LegalRepresentative);
        builder.Property(contract => contract.CompletedPracticeHours).HasPrecision(HoursPrecision, Contract.GradeDecimals);
        builder.Property(contract => contract.BurnedPracticeHours).HasPrecision(HoursPrecision, Contract.GradeDecimals);
        builder.Property(contract => contract.QualityScore).HasPrecision(GradePrecision, Contract.GradeDecimals);
        builder.PrimitiveCollection(contract => contract.RecentGrades)
            .HasField("_recentGrades")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .ElementType(grade => grade.HasPrecision(GradePrecision, Contract.GradeDecimals));

        builder.HasOne<User>().WithMany().HasForeignKey(contract => contract.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(contract => contract.CuratorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(contract => contract.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(contract => contract.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(contract => contract.StartDate);

        // The way to the licence: the list of students filters and counts by the stage; certificate numbers are unique.
        builder.HasIndex(contract => contract.Stage);
        builder.Property(contract => contract.ManualAdmissionReason).HasMaxLength(Contract.MaxAdmissionReasonLength);
        builder.Property(contract => contract.CertificateNumber).HasMaxLength(Contract.MaxCertificateNumberLength);
        builder.HasIndex(contract => contract.CertificateNumber).IsUnique().HasFilter("certificate_number IS NOT NULL");
        builder.HasOne<User>().WithMany().HasForeignKey(contract => contract.ManuallyAdmittedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(contract => contract.CertificateIssuedBy).OnDelete(DeleteBehavior.Restrict);

        // The services and the schedule are small and part of the price, so they are loaded with every contract.
        builder.HasMany(contract => contract.Services).WithOne().HasForeignKey(ContractKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(contract => contract.Services).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        builder.HasMany(contract => contract.Installments).WithOne().HasForeignKey(ContractKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(contract => contract.Installments).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
    }
}

/// <summary>Maps <see cref="ContractServiceLine"/>, an additional service on a contract.</summary>
internal sealed class ContractServiceLineConfiguration : IEntityTypeConfiguration<ContractServiceLine>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContractServiceLine> builder)
    {
        builder.ConfigureChild("contract_services", ContractConfiguration.ContractKey);
        builder.Property(line => line.Name).HasMaxLength(AdditionalService.MaxNameLength);
        builder.ComplexProperty(line => line.UnitPrice, price => price.MapMoney());
        builder.Ignore(line => line.Total);
        builder.HasOne<AdditionalService>().WithMany().HasForeignKey(line => line.ServiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Maps <see cref="ContractInstallment"/>, a part of a contract's payment schedule; the reminder job looks parts up by
/// the day they are due.
/// </summary>
internal sealed class ContractInstallmentConfiguration : IEntityTypeConfiguration<ContractInstallment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContractInstallment> builder)
    {
        builder.ConfigureChild("contract_installments", ContractConfiguration.ContractKey);
        builder.ComplexProperty(part => part.Amount, amount => amount.MapMoney());
        builder.HasIndex(part => part.DueDate);
        builder.HasIndex(ContractConfiguration.ContractKey, nameof(ContractInstallment.Number)).IsUnique();
    }
}

/// <summary>Maps <see cref="ContractNumberCounter"/>, the last contract number given out in each year.</summary>
internal sealed class ContractNumberCounterConfiguration : IEntityTypeConfiguration<ContractNumberCounter>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContractNumberCounter> builder)
    {
        builder.ToTable("contract_number_counters");
        builder.HasKey(counter => counter.Year);
        builder.Property(counter => counter.Year).ValueGeneratedNever();
    }
}
