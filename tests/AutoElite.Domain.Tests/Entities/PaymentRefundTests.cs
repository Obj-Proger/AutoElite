using static AutoElite.Domain.Tests.Entities.ContractFixture35;

namespace AutoElite.Domain.Tests.Entities;

public class PaymentRefundTests
{
    private static readonly DateTime _later = Now.AddDays(3);

    [Fact]
    public void Record_Part_TakesItOffPaymentAndContract()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m);

        var refund = PaymentRefund.Record(payment, contract, Of(5000m), PaymentMethod.Cash, " Moved away ", "RKO-12", ManagerId, _later).Value;

        refund.Status.Should().Be(RefundStatus.Completed);
        refund.Reason.Should().Be("Moved away");
        refund.ExternalReference.Should().Be("RKO-12");
        payment.RefundedAmount.Should().Be(Of(5000m));
        payment.RefundableAmount.Should().Be(Of(15000m));
        payment.Status.Should().Be(PaymentStatus.Confirmed);
        contract.PaidAmount.Should().Be(Of(15000m));
    }

    [Fact]
    public void Record_Whole_MakesPaymentRefundedAndRaisesEvent()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m);
        payment.ClearDomainEvents();

        PaymentRefund.Record(payment, contract, Of(20000m), PaymentMethod.BankTransfer, "Terminated", null, ManagerId, _later);

        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.RefundedAtUtc.Should().Be(_later);
        payment.DomainEvents.Should().ContainSingle().Which.Should()
            .Be(new PaymentRefundedDomainEvent(payment.Id, contract.Id, contract.StudentId, 20000m, "RUB", _later));
    }

    [Fact]
    public void Record_MoreThanRefundable_FailsWithoutChanges()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m);
        PaymentRefund.Record(payment, contract, Of(15000m), PaymentMethod.Cash, "Part", null, ManagerId, _later);

        var result = PaymentRefund.Record(payment, contract, Of(5000.01m), PaymentMethod.Cash, "Rest", null, ManagerId, _later);

        result.Error.Should().Be(DomainErrors.Payment.RefundExceedsRefundable);
        payment.RefundedAmount.Should().Be(Of(15000m));
        contract.PaidAmount.Should().Be(Of(5000m));
    }

    [Fact]
    public void Record_Invalid_Fails()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m);
        var registered = Payment.Register(contract, Of(100m), PaymentMethod.Cash, "Tuition", null, ManagerId, Now).Value;

        PaymentRefund.Record(payment, contract, Of(100m), PaymentMethod.Online, "x", null, ManagerId, _later)
            .Error.Should().Be(DomainErrors.PaymentRefund.OnlineNeedsService);
        PaymentRefund.Record(payment, contract, Of(100m), PaymentMethod.Cash, " ", null, ManagerId, _later)
            .Error.Should().Be(DomainErrors.Payment.ReasonEmpty);
        PaymentRefund.Record(payment, contract, Of(0m), PaymentMethod.Cash, "x", null, ManagerId, _later)
            .Error.Should().Be(DomainErrors.Payment.AmountNotPositive);
        PaymentRefund.Record(registered, contract, Of(100m), PaymentMethod.Cash, "x", null, ManagerId, _later)
            .Error.Should().Be(DomainErrors.Payment.NotConfirmed);
        PaymentRefund.Record(payment, NewContract(), Of(100m), PaymentMethod.Cash, "x", null, ManagerId, _later)
            .Error.Should().Be(DomainErrors.Payment.ContractMismatch);
    }

    [Fact]
    public void Request_Online_SetsAmountAsideUntilCompleted()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m, PaymentMethod.Online);

        var refund = PaymentRefund.Request(payment, Of(8000m), "Moved away", ManagerId, Now).Value;

        refund.Status.Should().Be(RefundStatus.Pending);
        payment.PendingRefundAmount.Should().Be(Of(8000m));
        payment.RefundableAmount.Should().Be(Of(12000m));
        contract.PaidAmount.Should().Be(Of(20000m));

        refund.SetExternalReference("rf-1").IsSuccess.Should().BeTrue();
        refund.Complete(payment, contract, _later).IsSuccess.Should().BeTrue();

        refund.Status.Should().Be(RefundStatus.Completed);
        payment.PendingRefundAmount.Should().Be(Of(0m));
        payment.RefundedAmount.Should().Be(Of(8000m));
        contract.PaidAmount.Should().Be(Of(12000m));
        refund.Complete(payment, contract, _later).Error.Should().Be(DomainErrors.PaymentRefund.NotPending);
    }

    [Fact]
    public void Fail_GivesAmountBack()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m, PaymentMethod.Online);
        var refund = PaymentRefund.Request(payment, Of(8000m), "Moved away", ManagerId, Now).Value;

        refund.Fail(payment, "  insufficient_funds  ", _later).IsSuccess.Should().BeTrue();

        refund.Status.Should().Be(RefundStatus.Failed);
        refund.FailureReason.Should().Be("insufficient_funds");
        payment.PendingRefundAmount.Should().Be(Of(0m));
        payment.RefundableAmount.Should().Be(Of(20000m));
    }

    [Fact]
    public void Request_PaymentNotOnline_Fails()
    {
        var contract = NewContract(price: 60000m);
        var payment = ConfirmedPayment(contract, 20000m);

        PaymentRefund.Request(payment, Of(100m), "x", ManagerId, Now).Error.Should().Be(DomainErrors.PaymentRefund.PaymentNotOnline);
    }

    [Fact]
    public void Payment_ReceiptNumberAndSettlementReceipt()
    {
        var contract = NewContract(price: 60000m);
        var cash = Payment.Register(contract, Of(100m), PaymentMethod.Cash, "Tuition", null, ManagerId, Now, " 000123 ").Value;
        var online = ConfirmedPayment(contract, 20000m, PaymentMethod.Online);

        cash.ReceiptNumber.Should().Be("000123");
        cash.SetReceiptNumber(null).IsSuccess.Should().BeTrue();
        cash.ReceiptNumber.Should().BeNull();
        cash.StartOnline(PaymentProvider.YooKassa, "x").Error.Should().Be(DomainErrors.Payment.NotOnline);

        online.Provider.Should().Be(PaymentProvider.YooKassa);
        online.ServiceSentReceipt.Should().BeTrue();
        online.RecordSettlementReceipt(_later).IsSuccess.Should().BeTrue();
        online.RecordSettlementReceipt(_later).Error.Should().Be(DomainErrors.Payment.SettlementReceiptSent);
    }

    [Fact]
    public void RecordSettlementReceipt_WithoutServiceReceipt_Fails()
    {
        var contract = NewContract(price: 60000m);
        var payment = Payment.Register(contract, Of(500m), PaymentMethod.Online, "Tuition", null, ManagerId, Now).Value;
        payment.StartOnline(PaymentProvider.Stripe, "cs_test_1").IsSuccess.Should().BeTrue();
        payment.Confirm(contract, Now).IsSuccess.Should().BeTrue();

        payment.ServiceSentReceipt.Should().BeFalse();
        payment.RecordSettlementReceipt(_later).Error.Should().Be(DomainErrors.Payment.NoServiceReceipt);
    }
}
