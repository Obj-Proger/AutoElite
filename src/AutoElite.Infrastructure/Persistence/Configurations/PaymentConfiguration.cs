using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Payment"/>; the amount is a complex property of an amount and a currency column.</summary>
internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ConfigureAggregateRoot("payments");

        builder.ComplexProperty(payment => payment.Amount, amount => amount.MapMoney());
        builder.Property(payment => payment.Purpose).HasMaxLength(Payment.MaxPurposeLength);
        builder.Property(payment => payment.ExternalReference).HasMaxLength(Payment.MaxExternalReferenceLength);
        builder.Property(payment => payment.Reason).HasMaxLength(Payment.MaxReasonLength);
        builder.Property(payment => payment.ReceiptNumber).HasMaxLength(Payment.MaxReceiptNumberLength);
        builder.ComplexProperty(payment => payment.RefundedAmount, amount => amount.MapMoney());
        builder.ComplexProperty(payment => payment.PendingRefundAmount, amount => amount.MapMoney());
        builder.Ignore(payment => payment.RefundableAmount);
        builder.HasOne<Contract>().WithMany().HasForeignKey(payment => payment.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(payment => payment.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(payment => payment.RegisteredByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(payment => payment.RegisteredAtUtc);
        builder.HasIndex(payment => payment.ExternalReference);
    }
}

/// <summary>Maps <see cref="PaymentRefund"/>; refunds are read by payment and by the reference the service gave them.</summary>
internal sealed class PaymentRefundConfiguration : IEntityTypeConfiguration<PaymentRefund>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PaymentRefund> builder)
    {
        builder.ConfigureAggregateRoot("payment_refunds");

        builder.ComplexProperty(refund => refund.Amount, amount => amount.MapMoney());
        builder.Property(refund => refund.Reason).HasMaxLength(Payment.MaxReasonLength);
        builder.Property(refund => refund.FailureReason).HasMaxLength(Payment.MaxReasonLength);
        builder.Property(refund => refund.ExternalReference).HasMaxLength(Payment.MaxExternalReferenceLength);
        builder.HasOne<Payment>().WithMany().HasForeignKey(refund => refund.PaymentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Contract>().WithMany().HasForeignKey(refund => refund.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(refund => refund.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(refund => refund.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(refund => refund.ExternalReference);
        builder.HasIndex(refund => refund.Status).HasFilter("status = 'Pending'");
    }
}
