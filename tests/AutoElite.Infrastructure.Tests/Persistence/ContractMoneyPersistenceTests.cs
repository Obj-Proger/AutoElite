using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

/// <summary>
/// Checks that the money of a contract (its parties, discount, services and payment schedule), the price catalogs and
/// the online payment settings survive a round trip through the database, and that the migration seeds the built-in
/// schedule templates in the shape the model reads.
/// </summary>
public sealed class ContractMoneyPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _now = FixedClock.Default.UtcNow;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static Money Rubles(decimal amount) => Money.Create(amount, TrainingRecords.Rubles).Value;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    [Fact]
    public async Task Migration_SeedsTheBuiltInScheduleTemplatesWithTheirParts()
    {
        await using var context = database.CreateContext();

        var templates = await new ScheduleTemplateRepository(context).GetAllAsync(CancellationToken);

        var builtIn = templates.Where(template => template.IsBuiltIn).ToList();
        builtIn.Select(template => template.Code)
            .Should().Equal(BuiltInScheduleTemplates.All.Select(template => template.Code));
        foreach (var expected in BuiltInScheduleTemplates.All)
        {
            var loaded = builtIn.Single(template => template.Id == expected.Id);
            loaded.Kind.Should().Be(expected.Kind);
            loaded.IsHidden.Should().Be(expected.IsHidden);
            loaded.SortOrder.Should().Be(expected.SortOrder);
            loaded.Parts.Should().Equal(expected.Parts);
        }
    }

    [Fact]
    public async Task Save_Catalogs_KeepsDiscountsServicesAndCustomTemplates()
    {
        var discount = Discount.Create(
                $"Студентам {Guid.NewGuid():N}", "По студенческому билету", DiscountKind.Percent, 10m, null,
                DiscountScope.Course, new DateOnly(2026, 12, 31))
            .Value;
        var fixedDiscount = Discount.Create(
                $"Акция {Guid.NewGuid():N}", null, DiscountKind.Amount, null, Rubles(5_000m), DiscountScope.Everything, null)
            .Value;
        var service = AdditionalService.Create($"Доп. час {Guid.NewGuid():N}", "Вождение", ServiceUnit.Hour, Rubles(1_800m)).Value;
        var template = PaymentScheduleTemplate.Create(
                $"Три части {Guid.NewGuid():N}", ScheduleTemplateKind.Parts,
                [SchedulePart.Create(20m, 0, 0).Value, SchedulePart.Create(30m, 0, 15).Value, SchedulePart.Create(50m, 2, 0).Value],
                10)
            .Value;
        await SaveAsync(discount, fixedDiscount, service, template);

        await using var context = database.CreateContext();
        var discounts = await new DiscountRepository(context).GetAllAsync(CancellationToken);
        var services = await new AdditionalServiceRepository(context).GetAllAsync(CancellationToken);
        var templates = await new ScheduleTemplateRepository(context).GetAllAsync(CancellationToken);

        var percent = discounts.Single(item => item.Id == discount.Id);
        percent.Kind.Should().Be(DiscountKind.Percent);
        percent.Percent.Should().Be(10m);
        percent.Scope.Should().Be(DiscountScope.Course);
        percent.ValidUntil.Should().Be(new DateOnly(2026, 12, 31));
        percent.Description.Should().Be("По студенческому билету");
        discounts.Single(item => item.Id == fixedDiscount.Id).Amount.Should().Be(Rubles(5_000m));
        var loadedService = services.Single(item => item.Id == service.Id);
        loadedService.Unit.Should().Be(ServiceUnit.Hour);
        loadedService.Price.Should().Be(Rubles(1_800m));
        var loadedTemplate = templates.Single(item => item.Id == template.Id);
        loadedTemplate.Code.Should().BeNull();
        loadedTemplate.CustomName.Should().Be(template.CustomName);
        loadedTemplate.Parts.Should().Equal(template.Parts);
    }

    [Fact]
    public async Task Save_ContractWithAnOrganizationDiscountServicesAndSchedule_ReadsItBack()
    {
        var student = TrainingRecords.Person("Кузнецов");
        student.SetBirthDate(new DateOnly(2000, 5, 1), DateOnly.FromDateTime(_now)).IsSuccess.Should().BeTrue();
        var course = TrainingRecords.NewCourse();
        var discount = Discount.Create(
                $"Скидка {Guid.NewGuid():N}", null, DiscountKind.Percent, 10m, null, DiscountScope.Course, null)
            .Value;
        var service = AdditionalService.Create($"Доп. час {Guid.NewGuid():N}", null, ServiceUnit.Hour, Rubles(2_000m)).Value;
        var organization = ContractOrganization.Create(
                "ООО «Ромашка»", "7701234567", "770101001", "1027700132195", "Москва, ул. Тверская, 1", "40702810900000000001",
                "044525225", "ПАО Сбербанк", "Иванов Иван Иванович", "Генеральный директор", "Устав",
                Email.Create("buh@example.com").Value, PhoneNumber.Create("+74951234567").Value)
            .Value;
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        contract.ChangeParties(new ContractParties(CustomerKind.Organization, Organization: organization), student)
            .IsSuccess.Should().BeTrue();
        contract.ApplyDiscount(ContractDiscount.Of(discount)).IsSuccess.Should().BeTrue();
        var line = contract.AddService(service, 3, _now).Value;
        contract.SetSchedule(
                [
                    new PlannedInstallment(new DateOnly(2026, 2, 1), Rubles(30_000m)),
                    new PlannedInstallment(new DateOnly(2026, 3, 1), contract.Price - Rubles(30_000m))
                ])
            .IsSuccess.Should().BeTrue();
        contract.RecordReminder(contract.Installments[1].Id, new DateOnly(2026, 2, 26)).IsSuccess.Should().BeTrue();
        await SaveAsync(student, course, discount, service, contract);

        await using var context = database.CreateContext();
        var loaded = await new ContractRepository(context).GetByIdAsync(contract.Id, CancellationToken);

        loaded!.CustomerKind.Should().Be(CustomerKind.Organization);
        loaded.CustomerOrganization.Should().Be(organization);
        loaded.CustomerPerson.Should().BeNull();
        loaded.IsStudentMinor.Should().BeFalse();
        loaded.CoursePrice.Should().Be(Rubles(60_000m));
        loaded.Discount.Should().Be(ContractDiscount.Of(discount));
        loaded.DiscountAmount.Should().Be(Rubles(6_000m));
        loaded.TheoryShare.Should().Be(contract.TheoryShare);
        loaded.Services.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { line.Id, ServiceId = service.Id, line.Name, Unit = ServiceUnit.Hour, UnitPrice = Rubles(2_000m), Quantity = 3 });
        loaded.ServicesTotal.Should().Be(Rubles(6_000m));
        loaded.Price.Should().Be(Rubles(60_000m));
        loaded.Installments.Select(part => (part.Number, part.DueDate, part.Amount)).Should().Equal(
            (1, new DateOnly(2026, 2, 1), Rubles(30_000m)), (2, new DateOnly(2026, 3, 1), Rubles(30_000m)));
        loaded.Installments[1].RemindedOn.Should().Be(new DateOnly(2026, 2, 26));
    }

    [Fact]
    public async Task Save_MinorStudentWithAParentAsTheCustomer_KeepsTheParentAndTheMinority()
    {
        var student = TrainingRecords.Person("Соколов");
        student.SetBirthDate(new DateOnly(2010, 9, 1), DateOnly.FromDateTime(_now)).IsSuccess.Should().BeTrue();
        var course = TrainingRecords.NewCourse();
        var parent = ContractPerson.Create(
                FullName.Create("Соколова", "Елена", "Андреевна").Value, PersonRelation.Mother,
                PhoneNumber.Create("+79001234567").Value, Email.Create("parent@example.com").Value, null, "Екатеринбург")
            .Value;
        var contract = Contract.Create(
                TrainingRecords.Number(), student, course, course.Price, Transmission.Manual, null, new DateOnly(2026, 2, 1),
                new DateOnly(2026, 6, 1), _now, new ContractParties(CustomerKind.Person, Person: parent))
            .Value;
        await SaveAsync(student, course, contract);

        await using var context = database.CreateContext();
        var loaded = await new ContractRepository(context).GetByIdAsync(contract.Id, CancellationToken);

        loaded!.CustomerKind.Should().Be(CustomerKind.Person);
        loaded.CustomerPerson.Should().Be(parent);
        loaded.IsStudentMinor.Should().BeTrue();
        loaded.LegalRepresentative.Should().Be(parent);
    }

    [Fact]
    public async Task Save_GatewaySettings_KeepsTheProtectedKeyAndTheReceiptSettings()
    {
        await using (var context = database.CreateContext())
        {
            var repository = new PaymentGatewaySettingsRepository(context);
            var settings = await repository.GetAsync(CancellationToken);
            if (settings is null)
            {
                settings = PaymentGatewaySettings.CreateDefault();
                repository.Add(settings);
            }

            settings.Configure(PaymentProvider.YooKassa, "123456", new ProtectedKey("cipher", "test_…ab12"), null, isTestMode: true)
                .IsSuccess.Should().BeTrue();
            settings.MarkChecked(_now).IsSuccess.Should().BeTrue();
            settings.SetEnabled(true).IsSuccess.Should().BeTrue();
            settings.UpdateReceipts(true, TaxSystem.SimplifiedIncome, VatRate.None, sendSettlementReceipts: false)
                .IsSuccess.Should().BeTrue();
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateContext();
        var loaded = await new PaymentGatewaySettingsRepository(reader).GetAsync(CancellationToken);

        loaded!.Provider.Should().Be(PaymentProvider.YooKassa);
        loaded.AccountId.Should().Be("123456");
        loaded.ProtectedSecretKey.Should().Be("cipher");
        loaded.SecretKeyHint.Should().Be("test_…ab12");
        loaded.IsTestMode.Should().BeTrue();
        loaded.CheckedAtUtc.Should().Be(_now);
        loaded.IsEnabled.Should().BeTrue();
        loaded.ReceiptsEnabled.Should().BeTrue();
        loaded.TaxSystem.Should().Be(TaxSystem.SimplifiedIncome);
        loaded.VatRate.Should().Be(VatRate.None);
        loaded.SendSettlementReceipts.Should().BeFalse();
    }
}
