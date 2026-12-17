using AutoElite.Application.Contracts;
using AutoElite.Application.Notifications;
using AutoElite.Application.Payments.Reminders.RemindContractPayment;
using AutoElite.Application.Payments.Reminders.SendPaymentReminders;
using AutoElite.Application.Settings;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Payments;

/// <summary>Reminders of the parts of a payment schedule, sent every hour and by hand.</summary>
public class PaymentReminderHandlerTests
{
    private static readonly Currency _rubles = Currency.Create("RUB").Value;

    // 08:00 UTC is 13:00 in Yekaterinburg, the branch's time zone.
    private static readonly DateOnly _today = DateOnly.FromDateTime(TestData.Now);

    private readonly FakeContractRepository _contracts = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly InMemoryRepository<Branch> _branches = new();
    private readonly FakeSchoolSettingsRepository _settings = new();
    private readonly Branch _branch = TestData.NewBranch();
    private readonly User _student = TestData.NewUser("student@example.com");
    private readonly User _curator = TestData.NewUser("curator@example.com", firstName: "Olga");
    private readonly Contract _contract;

    public PaymentReminderHandlerTests()
    {
        _branches.Seed(_branch);
        _users.Seed(_student);
        _users.Seed(_curator);
        _settings.Settings = SchoolSettings.CreateDefault(_rubles);
        var course = TestData.NewCourse();
        _contract = Contract.Create(
                "AE-7", _student, course, course.Price, Transmission.Manual, _branch.Id, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30),
                TestData.Now)
            .Value;
        _contract.SetSchedule(
                [
                    new PlannedInstallment(_today.AddDays(-2), Rubles(10_000m)),
                    new PlannedInstallment(_today, Rubles(15_000m)),
                    new PlannedInstallment(_today.AddDays(3), Rubles(20_000m))
                ])
            .IsSuccess.Should().BeTrue();
        _contract.AssignCurator(_curator.Id, null, TestData.Now).IsSuccess.Should().BeTrue();
        _contracts.Seed(_contract);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Money Rubles(decimal amount) => Money.Create(amount, _rubles).Value;

    private IReadOnlyList<Notification> Of(User user) => [.. _notifications.Items.Where(item => item.RecipientId == user.Id)];

    private Task<Result> SendReminders(DateTime? at = null) =>
        new SendPaymentRemindersCommandHandler(
                new SchoolSettingsProvider(_settings), _contracts, _users, new LocalTimes(_branches, _settings),
                new Notifier(_users, _notifications), new FixedTimeProvider(new DateTimeOffset(at ?? TestData.Now)))
            .Handle(new SendPaymentRemindersCommand(), Ct);

    private Task<Result> RemindByHand(FakeCurrentUser? caller = null) =>
        new RemindContractPaymentCommandHandler(
                new ContractAccess(_contracts, caller ?? TestData.Manager(null)), new LocalTimes(_branches, _settings),
                new Notifier(_users, _notifications), TestData.Clock())
            .Handle(new RemindContractPaymentCommand(_contract.Id), Ct);

    [Fact]
    public async Task Send_RemindsOfTheComingAndTheDuePartAndReportsTheOverdueOneToTheCurator()
    {
        await SendReminders();

        var toStudent = Of(_student);
        toStudent.Should().HaveCount(2).And.OnlyContain(item => item.Type == NotificationType.PaymentDue);
        toStudent.Select(item => item.Body).Should().Contain(body => body!.Contains("сегодня", StringComparison.Ordinal));
        var toCurator = Of(_curator).Should().ContainSingle().Which;
        toCurator.Type.Should().Be(NotificationType.PaymentOverdue);
        toCurator.Body.Should().Contain("AE-7").And.Contain(_student.FullName.ToString());
        _contract.Installments.Select(part => part.RemindedOn).Should().Equal(null, _today, _today);
        _contract.Installments[0].OverdueReportedOn.Should().Be(_today);
    }

    [Fact]
    public async Task Send_EveryHour_RemindsOfEachPartOnce()
    {
        await SendReminders();
        await SendReminders(TestData.Now.AddHours(1));
        await SendReminders(TestData.Now.AddHours(2));

        _notifications.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task Send_BeforeNineInTheMorning_WaitsForTheMorning()
    {
        // 02:00 UTC is 07:00 in Yekaterinburg.
        await SendReminders(TestData.Now.AddHours(-6));

        _notifications.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Send_WithTheSchoolsChoices_RemindsOnlyAsChosen()
    {
        _settings.Settings!.UpdatePaymentSchedule(null, 0, remindOnDueDate: false, notifyCuratorOfOverdue: false).IsSuccess.Should().BeTrue();

        await SendReminders();

        _notifications.Items.Should().BeEmpty();
        _contract.Installments[0].OverdueReportedOn.Should().Be(_today, "the part is still marked overdue for the student card");
    }

    [Fact]
    public async Task Send_PaidParts_AreNotReminded()
    {
        var payment = Payment.Register(_contract, Rubles(45_000m), PaymentMethod.Cash, "Tuition", null, null, TestData.Now).Value;
        payment.Confirm(_contract, TestData.Now).IsSuccess.Should().BeTrue();

        await SendReminders();

        _notifications.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task RemindByHand_SendsTheLatePartFirstAndRecordsIt()
    {
        var result = await RemindByHand();

        result.IsSuccess.Should().BeTrue();
        var reminder = Of(_student).Should().ContainSingle().Which;
        reminder.Body.Should().Contain("оплата не поступила");
        _contract.Installments[0].RemindedOn.Should().Be(_today);
    }

    [Fact]
    public async Task RemindByHand_WithoutASchedule_RemindsOfTheDebt()
    {
        var course = TestData.NewCourse();
        var unplanned = Contract.Create(
                "AE-8", _student, course, course.Price, Transmission.Manual, _branch.Id, new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30),
                TestData.Now)
            .Value;
        _contracts.Seed(unplanned);

        await new RemindContractPaymentCommandHandler(
                new ContractAccess(_contracts, TestData.Manager(null)), new LocalTimes(_branches, _settings),
                new Notifier(_users, _notifications), TestData.Clock())
            .Handle(new RemindContractPaymentCommand(unplanned.Id), Ct);

        Of(_student).Should().ContainSingle().Which.Body.Should().Be("По договору AE-8 осталось оплатить 45\u00A0000\u00A0₽.");
    }

    [Fact]
    public async Task RemindByHand_NothingToPay_ReturnsNothingToPay()
    {
        var payment = Payment.Register(_contract, Rubles(45_000m), PaymentMethod.Cash, "Tuition", null, null, TestData.Now).Value;
        payment.Confirm(_contract, TestData.Now).IsSuccess.Should().BeTrue();

        var result = await RemindByHand();

        result.Error.Should().Be(ApplicationErrors.Payment.NothingToPay);
        _notifications.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task RemindByHand_ContractOfAnotherBranch_ReturnsNotFound()
    {
        var result = await RemindByHand(TestData.Manager(Guid.CreateVersion7()));

        result.Error.Should().Be(ApplicationErrors.NotFound<Contract>());
    }
}
