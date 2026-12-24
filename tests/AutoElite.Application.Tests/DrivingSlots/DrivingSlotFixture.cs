using System.Reflection;
using AutoElite.Application.Analytics;
using AutoElite.Application.Common.Abstractions;
using AutoElite.Application.Contracts;
using AutoElite.Application.Courses;
using AutoElite.Application.Documents;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.DrivingSlots.ContractClosure;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Pay;
using AutoElite.Application.Permissions;
using AutoElite.Application.Pricing;
using AutoElite.Application.Settings;
using AutoElite.Application.Staff;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.Theory;
using AutoElite.Application.TheoryLessons;
using AutoElite.Application.Users;
using AutoElite.Application.Vehicles;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Tests.DrivingSlots;

/// <summary>
/// An instructor with a vehicle and a place, a student with a contract, and the handlers of the driving practice composed
/// as the application composes them, over repositories in memory.
/// </summary>
internal sealed class DrivingSlotFixture
{
    public static readonly DateTime SlotStart = TestData.Now.AddDays(2);

    public DrivingSlotFixture()
    {
        Pay = new FakePayQueries(PayRates, PayAdjustments, PayPeriods);
        Reader = new FakeDrivingPracticeReader(Slots);
        Roles = new FakeUserRoleRepository(Users);
        Vehicles.Seed(Vehicle);
        Places.Seed(Place);
        Courses.Seed(Course);
        Instructor = SeedInstructor("instructor@example.com");
        Contract = SeedContract("student@example.com", Transmission.Manual);
        Student = StudentOf(Contract);
    }

    public FakeDrivingSlotRepository Slots { get; } = new();

    public FakeVehicleRepository Vehicles { get; } = new();

    public FakeVehicleQueries VehicleQueries { get; } = new();

    public FakeVehiclePaperRepository Papers { get; } = new();

    public FakeStaffAbsenceRepository Absences { get; } = new();

    public FakeStaffPaperRepository StaffPapers { get; } = new();

    public FakeStaffTaskRepository Tasks { get; } = new();

    public FakeStaffQueries StaffQueries { get; } = new();

    public FakeTheoryLessonQueries TheoryLessons { get; } = new();

    public FakePayRateRepository PayRates { get; } = new();

    public FakePayAdjustmentRepository PayAdjustments { get; } = new();

    public FakePayPeriodRepository PayPeriods { get; } = new();

    public FakePayQueries Pay { get; }

    public FakeReportRenderer Reports { get; } = new();

    public FakeVehicleEventRepository VehicleEvents { get; } = new();

    public FakeNotificationRepository Notifications { get; } = new();

    public FakeDocumentRepository Documents { get; } = new();

    public InMemoryRepository<Place> Places { get; } = new();

    public InMemoryRepository<Branch> Branches { get; } = new();

    public FakeContractRepository Contracts { get; } = new();

    public FakeCourseRepository Courses { get; } = new();

    public FakeUserRepository Users { get; } = new();

    public FakeUserRoleRepository Roles { get; }

    public FakeSchoolSettingsRepository Settings { get; } = new();

    public FakePracticeProfileRepository Profiles { get; } = new();

    public FakeTypicalWeekRepository Weeks { get; } = new();

    public FakeWaitingListRepository WaitingList { get; } = new();

    public FakeAdditionalServiceRepository Services { get; } = new();

    public FakeListItemRepository Lists { get; } = new();

    public FakeNonWorkingDayRepository NonWorkingDays { get; } = new();

    public FakeRolePermissionRepository Choices { get; } = new();

    public FakeDrivingSlotQueries SlotQueries { get; } = new();

    public FakeDrivingPracticeReader Reader { get; }

    public Course Course { get; } = TestData.NewCourse();

    public Vehicle Vehicle { get; } = CreateVehicle("A123BC66", null);

    public Place Place { get; } = Place.Create(
        "Autodrome", PlaceKind.TrainingGround, Address.Create("Yekaterinburg", "Okruzhnaya 1").Value, null, null, null).Value;

    public FakeCurrentUser Instructor { get; }

    public Contract Contract { get; }

    public FakeCurrentUser Student { get; }

    public static Vehicle CreateVehicle(string plate, Guid? branchId, Transmission transmission = Transmission.Manual) =>
        Vehicle.Register(LicensePlate.Create(plate).Value, "Lada", "Vesta", 2024, LicenseCategory.B, transmission, branchId, TestData.Now)
            .Value;

    public static FakeCurrentUser StudentOf(Contract contract) =>
        new() { UserId = contract.StudentId, Roles = new HashSet<UserRole> { UserRole.Student } };

    /// <summary>Handles a command or a query as the caller at a moment, <see cref="TestData.Now"/> by default.</summary>
    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, ICurrentUser caller, DateTime? now = null)
    {
        await using var provider = Compose(caller, now);
        await using var scope = provider.CreateAsyncScope();
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        var handler = scope.ServiceProvider.GetRequiredService(handlerType);
        var handle = handlerType.GetMethod("Handle", BindingFlags.Public | BindingFlags.Instance)!;

        return await (Task<TResponse>)handle.Invoke(handler, [request, TestContext.Current.CancellationToken])!;
    }

    /// <summary>Hands a domain event to its handlers about bookings, as the outbox does.</summary>
    public async Task Publish(ContractClosedDomainEvent domainEvent)
    {
        await using var provider = Compose(FakeCurrentUser.System(), null);
        await using var scope = provider.CreateAsyncScope();
        await ActivatorUtilities.CreateInstance<CancelBookingsWhenContractClosedHandler>(scope.ServiceProvider)
            .Handle(domainEvent, TestContext.Current.CancellationToken);
    }

    /// <summary>Changes the rules of the practice from the defaults of the school.</summary>
    public void Rules(Func<PracticeRules, PracticeRules> change)
    {
        Settings.Settings ??= SchoolSettings.CreateDefault(Currency.Create("RUB").Value);
        Settings.Settings.UpdatePracticeRules(change(Settings.Settings.PracticeRules)).IsSuccess.Should().BeTrue();
    }

    public FakeCurrentUser SeedInstructor(string email, Guid? branchId = null)
    {
        var user = TestData.NewUser(email, branchId);
        Users.Seed(user);
        Roles.Seed(user.Id, UserRole.DrivingInstructor);

        return new FakeCurrentUser
        {
            UserId = user.Id,
            BranchId = branchId,
            Roles = new HashSet<UserRole> { UserRole.DrivingInstructor }
        };
    }

    public Contract SeedContract(string email, Transmission transmission, Guid? branchId = null)
    {
        var contract = Contract.Create(
                $"AE-{Contracts.Items.Count + 1}", TestData.NewUser(email), Course, Course.Price, transmission, branchId,
                new DateOnly(2026, 2, 1), new DateOnly(2026, 6, 30), TestData.Now)
            .Value;
        Contracts.Seed(contract);

        return contract;
    }

    /// <summary>Makes an instructor the own one of a contract's student.</summary>
    public PracticeProfile SeedOwnInstructor(Contract contract, Guid instructorId)
    {
        var profile = PracticeProfile.Create(contract);
        profile.ChooseInstructor(instructorId, Guid.CreateVersion7(), null, TestData.Now).IsSuccess.Should().BeTrue();
        Profiles.Seed(profile);

        return profile;
    }

    public DrivingSlot SeedSlot(DateTime? start = null, Vehicle? vehicle = null, Guid? instructorId = null, double hours = 2)
    {
        var slotStart = start ?? SlotStart;
        var slot = DrivingSlot.Offer(
                instructorId ?? Instructor.UserId!.Value, vehicle ?? Vehicle, LessonPlace.Unknown,
                TimeInterval.Create(slotStart, slotStart.AddHours(hours)).Value, TestData.Now)
            .Value;
        Slots.Seed(slot);

        return slot;
    }

    public DrivingSlot SeedBookedSlot(DateTime? start = null, Contract? contract = null)
    {
        var slot = SeedSlot(start);
        slot.Book(contract ?? Contract, TestData.Now).IsSuccess.Should().BeTrue();

        return slot;
    }

    private ServiceProvider Compose(ICurrentUser caller, DateTime? now)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(new DateTimeOffset(now ?? TestData.Now)));
        services.AddApplication();
        services.AddSingleton(caller);
        services.AddSingleton<IDrivingSlotRepository>(Slots);
        services.AddSingleton<IDrivingSlotQueries>(SlotQueries);
        services.AddSingleton<IRepository<Vehicle>>(Vehicles);
        services.AddSingleton<IVehicleRepository>(Vehicles);
        services.AddSingleton<IVehicleQueries>(VehicleQueries);
        services.AddSingleton<IVehiclePaperRepository>(Papers);
        services.AddSingleton<IVehicleEventRepository>(VehicleEvents);
        services.AddSingleton<IStaffAbsenceRepository>(Absences);
        services.AddSingleton<IStaffPaperRepository>(StaffPapers);
        services.AddSingleton<IStaffTaskRepository>(Tasks);
        services.AddSingleton<IStaffQueries>(StaffQueries);
        services.AddSingleton<IPayRateRepository>(PayRates);
        services.AddSingleton<IPayAdjustmentRepository>(PayAdjustments);
        services.AddSingleton<IPayPeriodRepository>(PayPeriods);
        services.AddSingleton<IPayQueries>(Pay);
        services.AddSingleton<IReportRenderer>(Reports);
        services.AddSingleton<ITheoryLessonQueries>(TheoryLessons);
        services.AddSingleton<INotificationRepository>(Notifications);
        services.AddSingleton<IRepository<Notification>>(Notifications);
        services.AddSingleton<IDocumentRepository>(Documents);
        services.AddSingleton<IDocumentQueries, FakeDocumentQueries>();
        services.AddSingleton<IRepository<Place>>(Places);
        services.AddSingleton<IRepository<Branch>>(Branches);
        services.AddSingleton<IContractRepository>(Contracts);
        services.AddSingleton<ICourseRepository>(Courses);
        services.AddSingleton<IUserRepository>(Users);
        services.AddSingleton<IUserRoleRepository>(Roles);
        services.AddSingleton<ISchoolSettingsRepository>(Settings);
        services.AddSingleton<IPracticeProfileRepository>(Profiles);
        services.AddSingleton<ITypicalWeekRepository>(Weeks);
        services.AddSingleton<IWaitingListRepository>(WaitingList);
        services.AddSingleton<IAdditionalServiceRepository>(Services);
        services.AddSingleton<IListItemRepository>(Lists);
        services.AddSingleton<IListItemQueries>(Lists);
        services.AddSingleton<INonWorkingDayRepository>(NonWorkingDays);
        services.AddSingleton<IRolePermissionRepository>(Choices);
        services.AddSingleton<IDrivingPracticeReader>(Reader);

        return services.BuildServiceProvider();
    }
}
