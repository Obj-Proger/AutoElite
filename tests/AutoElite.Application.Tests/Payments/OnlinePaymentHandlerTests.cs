using AutoElite.Application.Contracts;
using AutoElite.Application.Payments.Online;
using AutoElite.Application.Payments.Online.CheckOnlinePayment;
using AutoElite.Application.Payments.Online.HandlePaymentNotification;
using AutoElite.Application.Payments.Online.ReconcileOnlinePayments;
using AutoElite.Application.Payments.Online.StartOnlinePayment;
using AutoElite.Application.Payments.Refunds;
using AutoElite.Application.Payments.Refunds.GetRefundEstimate;
using AutoElite.Application.Payments.Refunds.RefundContract;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoElite.Application.Tests.Payments;

/// <summary>Online payments through the payment service, their reconciliation and refunds of a contract.</summary>
public class OnlinePaymentHandlerTests
{
    private static readonly Currency _rubles = Currency.Create("RUB").Value;

    private readonly FakeContractRepository _contracts = new();
    private readonly FakePaymentRepository _payments;
    private readonly FakePaymentRefundRepository _refunds = new();
    private readonly FakePaymentGatewaySettingsRepository _gatewaySettings = new();
    private readonly FakePaymentGateway _gateway = new();
    private readonly FakeUserRepository _users = new();
    private readonly InMemoryRepository<Course> _courses = new();
    private readonly InMemoryRepository<Branch> _branches = new();
    private readonly FakeSchoolSettingsRepository _schoolSettings = new();
    private readonly FakeRolePermissionRepository _permissions = new();
    private readonly Course _course = TestData.NewCourse();
    private readonly User _student = TestData.NewUser("student@example.com");
    private readonly FakeCurrentUser _manager = TestData.Manager(null);
    private readonly FakeCurrentUser _studentCaller;
    private readonly Contract _contract;

    public OnlinePaymentHandlerTests()
    {
        _payments = new FakePaymentRepository(_contracts);
        _courses.Seed(_course);
        _users.Seed(_student);
        _studentCaller = new FakeCurrentUser { UserId = _student.Id, Roles = new HashSet<UserRole> { UserRole.Student } };
        _contract = Contract.Create(
                "AE-7", _student, _course, _course.Price, Transmission.Manual, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30),
                TestData.Now)
            .Value;
        _contract.SetSchedule(
                [new PlannedInstallment(new DateOnly(2026, 3, 1), Rubles(15_000m)), new PlannedInstallment(new DateOnly(2026, 4, 1), Rubles(30_000m))])
            .IsSuccess.Should().BeTrue();
        _contracts.Seed(_contract);
        SetUpService();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Money Rubles(decimal amount) => Money.Create(amount, _rubles).Value;

    private PaymentGatewaySettings SetUpService(bool receipts = true)
    {
        var settings = PaymentGatewaySettings.CreateDefault();
        settings.Configure(PaymentProvider.YooKassa, "123456", new ProtectedKey("protected(test_secret)", "test_…cret"), null, isTestMode: true)
            .IsSuccess.Should().BeTrue();
        settings.MarkChecked(TestData.Now).IsSuccess.Should().BeTrue();
        settings.SetEnabled(true).IsSuccess.Should().BeTrue();
        settings.UpdateReceipts(receipts, TaxSystem.SimplifiedIncome, VatRate.None, sendSettlementReceipts: true).IsSuccess.Should().BeTrue();
        _gatewaySettings.Settings = settings;

        return settings;
    }

    private OnlinePayments CreateOnlinePayments() =>
        new(
            new PaymentGatewaySettingsProvider(_gatewaySettings), new FakeSecretProtector(), _gateway, _contracts, _payments, _users,
            _courses, TestData.Clock(), NullLogger<OnlinePayments>.Instance);

    private ContractRefunds CreateRefunds(FakeCurrentUser? caller = null) =>
        new(_payments, _refunds, CreateOnlinePayments(), _gateway, caller ?? _manager, TestData.Clock());

    private Task<Result<OnlinePaymentStarted>> Start(decimal? amount = null, FakeCurrentUser? caller = null) =>
        new StartOnlinePaymentCommandHandler(
                _contracts, _payments, _users, CreateOnlinePayments(), _gateway, new FakeClientLinks(), caller ?? _studentCaller,
                new LocalTimes(_branches, _schoolSettings), TestData.Clock())
            .Handle(new StartOnlinePaymentCommand(_contract.Id, amount), Ct);

    private Task<Result<OnlinePaymentState>> Check(Guid paymentId, FakeCurrentUser? caller = null) =>
        new CheckOnlinePaymentCommandHandler(_payments, _contracts, CreateOnlinePayments(), caller ?? _studentCaller)
            .Handle(new CheckOnlinePaymentCommand(paymentId), Ct);

    private Task<Result> Notify(GatewayNotification? notice) =>
        NotifyWith(notice, new HandlePaymentNotificationCommand(PaymentProvider.YooKassa, "{}", null));

    private Task<Result> NotifyWith(GatewayNotification? notice, HandlePaymentNotificationCommand command)
    {
        _gateway.Notification = notice;

        return new HandlePaymentNotificationCommandHandler(CreateOnlinePayments(), _gateway, _payments, _refunds, TestData.Clock())
            .Handle(command, Ct);
    }

    private Task<Result> Reconcile(DateTime? at = null) =>
        new ReconcileOnlinePaymentsCommandHandler(
                CreateOnlinePayments(), new PaymentGatewaySettingsProvider(_gatewaySettings), _gateway, _payments, _refunds, _contracts,
                new FixedTimeProvider(new DateTimeOffset(at ?? TestData.Now.AddHours(1))),
                NullLogger<ReconcileOnlinePaymentsCommandHandler>.Instance)
            .Handle(new ReconcileOnlinePaymentsCommand(), Ct);

    private Task<Result<RefundOutcome>> Refund(
        decimal amount, RefundWay way = RefundWay.SameWay, bool terminate = false, DateOnly? terminatedOn = null, string reason = "Moving away") =>
        new RefundContractCommandHandler(
                new ContractAccess(_contracts, _manager), CreateRefunds(), _permissions.For(_manager), TestData.Clock())
            .Handle(new RefundContractCommand(_contract.Id, amount, way, reason, terminate, terminatedOn), Ct);

    private Payment PaidOnline(decimal amount, string reference = "yk-1")
    {
        var payment = Payment.Register(_contract, Rubles(amount), PaymentMethod.Online, "Tuition", null, _student.Id, TestData.Now).Value;
        payment.StartOnline(PaymentProvider.YooKassa, reference, serviceSendsReceipt: true).IsSuccess.Should().BeTrue();
        payment.Confirm(_contract, TestData.Now).IsSuccess.Should().BeTrue();
        _payments.Seed(payment);

        return payment;
    }

    private Payment PaidInCash(decimal amount)
    {
        var payment = Payment.Register(_contract, Rubles(amount), PaymentMethod.Cash, "Tuition", null, _manager.UserId, TestData.Now.AddMinutes(-5))
            .Value;
        payment.Confirm(_contract, TestData.Now.AddMinutes(-5)).IsSuccess.Should().BeTrue();
        _payments.Seed(payment);

        return payment;
    }

    [Fact]
    public async Task Start_WithoutAnAmount_AsksForTheRestOfTheNextPartWithAReceiptForTheStudent()
    {
        var result = await Start();

        result.Value.Amount.Should().Be(15_000m);
        result.Value.Currency.Should().Be("RUB");
        result.Value.ConfirmationUrl.Should().Be("https://pay.test/pay-1");
        var payment = _payments.Items.Should().ContainSingle().Which;
        payment.Id.Should().Be(result.Value.PaymentId);
        payment.Method.Should().Be(PaymentMethod.Online);
        payment.Status.Should().Be(PaymentStatus.Registered);
        payment.Provider.Should().Be(PaymentProvider.YooKassa);
        payment.ExternalReference.Should().Be("pay-1");
        payment.ServiceSentReceipt.Should().BeTrue();
        var request = _gateway.PaymentRequests.Should().ContainSingle().Which;
        request.PaymentId.Should().Be(payment.Id);
        request.ReturnUrl.Should().Be(new FakeClientLinks().PaymentReturn(payment.Id));
        request.CustomerEmail.Should().Be("student@example.com");
        request.Receipt!.CustomerName.Should().Be(_student.FullName.ToString());
        request.Receipt.TaxSystem.Should().Be(TaxSystem.SimplifiedIncome);
        _gateway.Accounts.Should().ContainSingle().Which.SecretKey.Should().Be("test_secret");
    }

    [Fact]
    public async Task Start_ForAnOrganization_SendsTheReceiptToTheOrganization()
    {
        var organization = ContractOrganization.Create(
                "Romashka LLC", "7701234567", null, null, null, null, null, null, "Ivanov Ivan", "Director", null, Email.Create("buh@example.com").Value, null)
            .Value;
        _contract.ChangeParties(new ContractParties(CustomerKind.Organization, Organization: organization), _student).IsSuccess.Should().BeTrue();

        await Start(1_000m);

        var request = _gateway.PaymentRequests.Single();
        request.Amount.Should().Be(1_000m);
        request.CustomerEmail.Should().Be("buh@example.com");
        request.Receipt!.CustomerName.Should().Be("Romashka LLC");
        request.Receipt.CustomerTaxNumber.Should().Be("7701234567");
    }

    [Fact]
    public async Task Start_WithReceiptsOff_SendsNoReceiptAndExpectsNoSettlement()
    {
        SetUpService(receipts: false);

        await Start();

        _gateway.PaymentRequests.Single().Receipt.Should().BeNull();
        _payments.Items.Single().ServiceSentReceipt.Should().BeFalse();
    }

    [Fact]
    public async Task Start_AmountOverTheDebt_ReturnsAmountOverDebt()
    {
        var result = await Start(45_000.01m);

        result.Error.Should().Be(ApplicationErrors.Payment.AmountOverDebt);
        _gateway.PaymentRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_ServiceNotEnabled_ReturnsOnlineUnavailable()
    {
        _gatewaySettings.Settings!.SetEnabled(false).IsSuccess.Should().BeTrue();

        var result = await Start();

        result.Error.Should().Be(ApplicationErrors.Payment.OnlineUnavailable);
        _payments.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_ContractOfAnotherStudent_ReturnsNotFound()
    {
        var other = new FakeCurrentUser { UserId = Guid.CreateVersion7(), Roles = new HashSet<UserRole> { UserRole.Student } };

        var result = await Start(caller: other);

        result.Error.Should().Be(ApplicationErrors.NotFound<Contract>());
    }

    [Fact]
    public async Task Start_ServiceRefuses_RecordsNothing()
    {
        _gateway.FailNext = ApplicationErrors.PaymentService.Rejected;

        var result = await Start();

        result.Error.Should().Be(ApplicationErrors.PaymentService.Rejected);
        _payments.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Check_AfterThePayerPaid_ConfirmsThePayment()
    {
        var started = await Start();
        _gateway.Settle("pay-1", GatewayState.Succeeded);

        var result = await Check(started.Value.PaymentId);

        result.Value.Status.Should().Be(PaymentStatus.Confirmed);
        result.Value.ContractNumber.Should().Be("AE-7");
        _contract.PaidAmount.Should().Be(Rubles(15_000m));
    }

    [Fact]
    public async Task Check_PayerGaveUp_CancelsThePayment()
    {
        var started = await Start();
        _gateway.Settle("pay-1", GatewayState.Canceled);

        var result = await Check(started.Value.PaymentId);

        result.Value.Status.Should().Be(PaymentStatus.Cancelled);
        result.Value.Reason.Should().NotBeNullOrWhiteSpace();
        _contract.PaidAmount.IsZero.Should().BeTrue();
    }

    [Fact]
    public async Task Check_ServiceUnreachable_ReportsTheStateKnownSoFar()
    {
        var started = await Start();
        _gateway.FailNext = ApplicationErrors.PaymentService.Unreachable;

        var result = await Check(started.Value.PaymentId);

        result.Value.Status.Should().Be(PaymentStatus.Registered);
    }

    [Fact]
    public async Task Check_ServiceReportsAnotherAmount_KeepsThePaymentOpen()
    {
        var started = await Start();
        _gateway.Payments["pay-1"] = _gateway.Payments["pay-1"] with { State = GatewayState.Succeeded, Amount = 1m };

        var result = await Check(started.Value.PaymentId);

        result.Value.Status.Should().Be(PaymentStatus.Registered, "a payment the service reports differently is left for staff to sort out");
        _contract.PaidAmount.IsZero.Should().BeTrue();
    }

    [Fact]
    public async Task Check_PaymentOfAnotherStudent_ReturnsNotFound()
    {
        var started = await Start();
        var other = new FakeCurrentUser { UserId = Guid.CreateVersion7(), Roles = new HashSet<UserRole> { UserRole.Student } };

        var result = await Check(started.Value.PaymentId, other);

        result.Error.Should().Be(ApplicationErrors.NotFound<Payment>());
    }

    [Fact]
    public async Task Notification_OfAPayment_ConfirmsIt()
    {
        await Start();
        _gateway.Settle("pay-1", GatewayState.Succeeded);

        var result = await Notify(new GatewayNotification(GatewayObjectKind.Payment, "pay-1"));

        result.IsSuccess.Should().BeTrue();
        _payments.Items.Single().Status.Should().Be(PaymentStatus.Confirmed);
    }

    [Fact]
    public async Task Notification_OfSomethingUnknown_OrForAServiceNotSetUp_IsIgnored()
    {
        (await Notify(new GatewayNotification(GatewayObjectKind.Payment, "elsewhere"))).IsSuccess.Should().BeTrue();
        (await Notify(null)).IsSuccess.Should().BeTrue();
        (await NotifyWith(null, new HandlePaymentNotificationCommand(PaymentProvider.Stripe, "{}", null))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Notification_NotReadable_IsRefused()
    {
        _gateway.FailNext = ApplicationErrors.PaymentService.InvalidNotification;

        var result = await NotifyWith(null, new HandlePaymentNotificationCommand(PaymentProvider.YooKassa, "junk", null));

        result.Error.Should().Be(ApplicationErrors.PaymentService.InvalidNotification);
    }

    [Fact]
    public async Task Reconcile_ConfirmsPaymentsWhoseNotificationWasLost()
    {
        await Start();
        _gateway.Settle("pay-1", GatewayState.Succeeded);

        await Reconcile(TestData.Now.AddMinutes(1));
        _payments.Items.Single().Status.Should().Be(PaymentStatus.Registered, "a fresh payment waits for its notification first");

        await Reconcile(TestData.Now.AddMinutes(10));
        _payments.Items.Single().Status.Should().Be(PaymentStatus.Confirmed);
    }

    [Fact]
    public async Task Refund_OnlinePaymentTheServiceReturnsAtOnce_CompletesIt()
    {
        var payment = PaidOnline(20_000m);

        var result = await Refund(5_000m);

        result.Value.Should().Be(new RefundOutcome(5_000m, 0m, 0m, "RUB", null));
        var refund = _refunds.Items.Should().ContainSingle().Which;
        refund.Status.Should().Be(RefundStatus.Completed);
        refund.Method.Should().Be(PaymentMethod.Online);
        refund.ExternalReference.Should().Be($"ref-{refund.Id:N}");
        payment.RefundedAmount.Should().Be(Rubles(5_000m));
        _contract.PaidAmount.Should().Be(Rubles(15_000m));
        var request = _gateway.RefundRequests.Single();
        request.PaymentExternalId.Should().Be("yk-1");
        request.Receipt.Should().NotBeNull();
    }

    [Fact]
    public async Task Refund_TheServiceStillProcesses_LeavesItPendingUntilTheServiceReports()
    {
        var payment = PaidOnline(20_000m);
        _gateway.RefundState = GatewayState.Pending;

        var result = await Refund(5_000m);

        result.Value.Should().Be(new RefundOutcome(0m, 5_000m, 0m, "RUB", null));
        var refund = _refunds.Items.Single();
        refund.Status.Should().Be(RefundStatus.Pending);
        payment.PendingRefundAmount.Should().Be(Rubles(5_000m));
        _contract.PaidAmount.Should().Be(Rubles(20_000m));

        _gateway.Refunds[refund.ExternalReference!] = _gateway.Refunds[refund.ExternalReference!] with { State = GatewayState.Succeeded };
        (await Notify(new GatewayNotification(GatewayObjectKind.Refund, refund.ExternalReference!))).IsSuccess.Should().BeTrue();

        refund.Status.Should().Be(RefundStatus.Completed);
        payment.PendingRefundAmount.IsZero.Should().BeTrue();
        _contract.PaidAmount.Should().Be(Rubles(15_000m));
    }

    [Fact]
    public async Task Refund_TheServiceRefuses_FailsTheCommandAndKeepsThePaidAmount()
    {
        var payment = PaidOnline(20_000m);
        _gateway.FailNext = ApplicationErrors.PaymentService.Rejected;

        var result = await Refund(5_000m);

        result.Error.Should().Be(ApplicationErrors.PaymentService.Rejected);
        payment.RefundableAmount.Should().Be(Rubles(20_000m));
        _contract.PaidAmount.Should().Be(Rubles(20_000m));
    }

    [Fact]
    public async Task Refund_TheServiceDoesNotAnswer_KeepsItPendingAndReconciliationAsksAgainWithTheSameKey()
    {
        PaidOnline(20_000m);
        _gateway.FailNext = ApplicationErrors.PaymentService.Unreachable;

        var result = await Refund(5_000m);

        result.Value.Pending.Should().Be(5_000m);
        var refund = _refunds.Items.Single();
        refund.ExternalReference.Should().BeNull();

        await Reconcile();

        _gateway.RefundRequests.Select(request => request.RefundId).Should().Equal(refund.Id, refund.Id);
        refund.Status.Should().Be(RefundStatus.Completed);
        _contract.PaidAmount.Should().Be(Rubles(15_000m));
    }

    [Fact]
    public async Task Refund_OverSeveralPayments_TakesTheNewestFirstAndPaysCashBackByHand()
    {
        var cash = PaidInCash(10_000m);
        var online = PaidOnline(8_000m);

        var result = await Refund(12_000m);

        result.Value.Completed.Should().Be(12_000m);
        online.RefundedAmount.Should().Be(Rubles(8_000m));
        online.Status.Should().Be(PaymentStatus.Refunded);
        cash.RefundedAmount.Should().Be(Rubles(4_000m));
        _refunds.Items.Select(refund => refund.Method).Should().BeEquivalentTo([PaymentMethod.Online, PaymentMethod.Cash]);
        _contract.PaidAmount.Should().Be(Rubles(6_000m));
    }

    [Fact]
    public async Task Refund_ByBankTransfer_RecordsItWithoutTheService()
    {
        PaidOnline(20_000m);

        var result = await Refund(3_000m, RefundWay.BankTransfer);

        result.Value.Completed.Should().Be(3_000m);
        _refunds.Items.Single().Method.Should().Be(PaymentMethod.BankTransfer);
        _gateway.RefundRequests.Should().BeEmpty();
    }

    [Fact]
    public async Task Refund_MoreThanWasPaid_ReturnsExceedsRefundable()
    {
        PaidInCash(10_000m);

        var result = await Refund(10_000.01m);

        result.Error.Should().Be(ApplicationErrors.Refund.ExceedsRefundable);
        _refunds.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Refund_AndTerminate_ClosesTheContract()
    {
        PaidInCash(10_000m);

        var result = await Refund(4_000m, terminate: true, terminatedOn: new DateOnly(2026, 3, 1));

        result.IsSuccess.Should().BeTrue();
        _contract.Status.Should().Be(ContractStatus.Terminated);
        _contract.TerminationReason.Should().Be("Moving away");
    }

    [Fact]
    public async Task Refund_AndTerminateOnADateThatCannotBe_MovesNoMoney()
    {
        PaidOnline(20_000m);

        var future = await Refund(5_000m, terminate: true, terminatedOn: new DateOnly(2026, 5, 1));
        var beforeStart = await Refund(5_000m, terminate: true, terminatedOn: new DateOnly(2026, 1, 1));

        future.Error.Should().Be(ApplicationErrors.Contract.ClosedInFuture);
        beforeStart.Error.Should().Be(DomainErrors.Contract.TerminatedInPastBeforeStart);
        _gateway.RefundRequests.Should().BeEmpty();
        _contract.Status.Should().Be(ContractStatus.Active);
    }

    [Fact]
    public async Task Refund_AndTerminateWithoutThePermission_IsForbidden()
    {
        _permissions.With(UserRole.Manager, Permission.TerminateContract, isGranted: false);
        PaidInCash(10_000m);

        var result = await Refund(4_000m, terminate: true, terminatedOn: new DateOnly(2026, 3, 1));

        result.Error.Should().Be(ApplicationErrors.Auth.PermissionNotGranted);
        _refunds.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Reconcile_CompletedContract_SendsTheSettlementReceiptOnce()
    {
        var payment = PaidOnline(45_000m);
        var refund = PaymentRefund.Record(payment, _contract, Rubles(5_000m), PaymentMethod.Cash, "Partly", null, _manager.UserId!.Value, TestData.Now)
            .Value;
        _refunds.Seed(refund);
        PaidInCash(5_000m);
        _contract.Complete(new DateOnly(2026, 6, 30), TestData.Now).IsSuccess.Should().BeTrue();

        await Reconcile();
        await Reconcile();

        var request = _gateway.SettlementRequests.Should().ContainSingle().Which;
        request.PaymentExternalId.Should().Be("yk-1");
        request.Amount.Should().Be(40_000m);
        request.Receipt.CustomerEmail.Should().Be("student@example.com");
        payment.SettlementReceiptSentAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Reconcile_SettlementReceiptsSwitchedOff_SendsNone()
    {
        PaidOnline(45_000m);
        _gatewaySettings.Settings!.UpdateReceipts(true, TaxSystem.SimplifiedIncome, VatRate.None, sendSettlementReceipts: false)
            .IsSuccess.Should().BeTrue();
        _contract.Complete(new DateOnly(2026, 6, 30), TestData.Now).IsSuccess.Should().BeTrue();

        await Reconcile();

        _gateway.SettlementRequests.Should().BeEmpty();
    }
    [Fact]
    public async Task Estimate_TakesWhatWasUsedOffWhatWasPaid()
    {
        var course = Course.Create("Category B, theory priced", LicenseCategory.B, Rubles(45_000m), 134, 56, null, Rubles(18_000m)).Value;
        _courses.Seed(course);
        var contract = Contract.Create(
                "AE-9", _student, course, course.Price, Transmission.Manual, null, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30),
                TestData.Now)
            .Value;
        _contracts.Seed(contract);
        for (var lesson = 0; lesson < 10; lesson++)
            contract.RecordTheoryAttendance().IsSuccess.Should().BeTrue();

        var payment = Payment.Register(contract, Rubles(20_000m), PaymentMethod.Cash, "Tuition", null, null, TestData.Now).Value;
        payment.Confirm(contract, TestData.Now).IsSuccess.Should().BeTrue();
        _payments.Seed(payment);

        var result = await new GetRefundEstimateQueryHandler(
                new ContractAccess(_contracts, _manager), _courses, new PlannedTheoryLessons(40), CreateRefunds())
            .Handle(new GetRefundEstimateQuery(contract.Id), Ct);

        var estimate = result.Value;
        estimate.Paid.Should().Be(20_000m);
        estimate.Theory.Should().Be(new RefundEstimatePartDetails(18_000m, 10m, 40m, 4_500m));
        estimate.Practice.Should().Be(new RefundEstimatePartDetails(27_000m, 0m, 56m, 0m));
        estimate.Suggested.Should().Be(15_500m);
        estimate.Refundable.Should().Be(20_000m);
        estimate.CanTerminate.Should().BeTrue();
        estimate.Payments.Should().ContainSingle().Which.PaymentId.Should().Be(payment.Id);
    }

    private sealed class PlannedTheoryLessons(int count) : IRefundQueries
    {
        public Task<int> CountPlannedTheoryLessonsAsync(Guid contractId, CancellationToken cancellationToken = default) =>
            Task.FromResult(count);
    }
}
