using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Vehicles;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class DrivingResourcePersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>A plate of its own for each vehicle: two letters and digits from a new identifier.</summary>
    private static LicensePlate NewPlate() =>
        LicensePlate.Create("AB" + string.Concat(Guid.NewGuid().ToString("N").Where(char.IsDigit).Take(8))).Value;

    private static Vehicle NewVehicle(
        LicensePlate plate, Guid? branchId = null, Transmission transmission = Transmission.Manual) =>
        Vehicle.Register(plate, "Lada", "Vesta", 2023, LicenseCategory.B, transmission, branchId, FixedClock.Default.UtcNow)
            .Value;

    private static Place NewPlace(string name, Guid? branchId) =>
        Place.Create(
            name, PlaceKind.TrainingGround, Address.Create("Екатеринбург", "ул. Автодромная, 5").Value, null, "Площадка", branchId).Value;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    [Fact]
    public async Task Save_Vehicle_StoresTheNormalizedPlateWhichIsUnique()
    {
        var branch = TrainingRecords.NewBranch();
        var plate = NewPlate();
        var vehicle = NewVehicle(plate, branch.Id, Transmission.Automatic);
        await SaveAsync(branch, vehicle);

        await using (var context = database.CreateContext())
        {
            var vehicles = new VehicleRepository(context);
            var loaded = await vehicles.GetByIdAsync(vehicle.Id, CancellationToken);
            loaded!.Plate.Should().Be(plate);
            loaded.Transmission.Should().Be(Transmission.Automatic);
            (await vehicles.PlateExistsAsync(plate, null, CancellationToken)).Should().BeTrue();
            (await vehicles.PlateExistsAsync(plate, vehicle.Id, CancellationToken)).Should().BeFalse();
            (await new VehicleQueries(context).GetAsync(vehicle.Id, CancellationToken))!.BranchName.Should().Be(branch.Name);
        }

        var save = () => SaveAsync(NewVehicle(plate));

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task VehicleList_FiltersByScopeAndTransmissionAndSortsByPlate()
    {
        var branch = TrainingRecords.NewBranch();
        var otherBranch = TrainingRecords.NewBranch();
        var shared = NewVehicle(NewPlate(), transmission: Transmission.Automatic);
        var ofBranch = NewVehicle(NewPlate(), branch.Id);
        var ofOtherBranch = NewVehicle(NewPlate(), otherBranch.Id);
        await SaveAsync(branch, otherBranch, shared, ofBranch, ofOtherBranch);
        Guid[] mine = [shared.Id, ofBranch.Id, ofOtherBranch.Id];
        await using var context = database.CreateContext();
        var queries = new VehicleQueries(context);

        var scoped = await queries.GetListAsync(
            new VehicleListFilter(null, null, null, null), DataScope.ForBranch(branch.Id), CancellationToken);
        var automatic = await queries.GetListAsync(
            new VehicleListFilter(null, Transmission.Automatic, null, null), DataScope.SchoolWide, CancellationToken);

        scoped.Select(item => item.Id).Where(id => mine.Contains(id))
            .Should().BeEquivalentTo(new[] { shared.Id, ofBranch.Id });
        scoped.Select(item => item.Plate).Should().BeInAscendingOrder(StringComparer.Ordinal);
        automatic.Should().Contain(item => item.Id == shared.Id).And.NotContain(item => item.Id == ofBranch.Id);
    }

    [Fact]
    public async Task Places_AreReadWithTheirAddressBranchAndLessonsOfTheMonth()
    {
        var branch = TrainingRecords.NewBranch();
        var place = NewPlace($"Автодром {Guid.NewGuid():N}", branch.Id);
        await SaveAsync(branch, place);
        await using var context = database.CreateContext();
        var queries = new PlaceQueries(context, TimeProvider.System);

        var item = await queries.GetAsync(place.Id, CancellationToken);
        var ofBranch = await queries.GetListAsync(branch.Id, true, DataScope.SchoolWide, CancellationToken);

        item!.City.Should().Be("Екатеринбург");
        item.Street.Should().Be("ул. Автодромная, 5");
        item.Kind.Should().Be(PlaceKind.TrainingGround);
        item.LessonsInMonth.Should().Be(0);
        item.BranchName.Should().Be(branch.Name);
        ofBranch.Select(found => found.Id).Should().Equal(place.Id);
    }

    [Fact]
    public async Task Fleet_ReadsPapersServicesAndTheJournalOfAVehicle()
    {
        var clock = FixedClock.Default.UtcNow;
        var today = DateOnly.FromDateTime(clock);
        var instructor = TrainingRecords.Person("Фролов");
        var vehicle = NewVehicle(NewPlate());
        vehicle.AssignTo(instructor.Id).IsSuccess.Should().BeTrue();
        vehicle.SendToRepair(today, today.AddDays(2), "Clutch").IsSuccess.Should().BeTrue();
        vehicle.PlanMaintenance(BuiltInListItems.OilChange.Id, new MaintenanceInterval(10_000, 12), today, 30_000, today)
            .IsSuccess.Should().BeTrue();
        var paper = VehiclePaper.Add(
            vehicle.Id, BuiltInListItems.Insurance.Id, new PaperContent("XXX 1", today, today.AddDays(20), null)).Value;
        var service = VehicleEvent.Record(
            vehicle.Id,
            new VehicleEventContent(
                VehicleEventKind.Maintenance, BuiltInListItems.OilChange.Id, today, 40_000,
                Money.Create(4_500, Currency.Create("RUB").Value).Value, "Oil"),
            instructor.Id,
            today).Value;
        var note = VehicleEvent.Record(
            vehicle.Id, new VehicleEventContent(VehicleEventKind.Other, null, today.AddDays(-1), null, null, "Scratch"), instructor.Id, today)
            .Value;
        await SaveAsync(instructor);
        await SaveAsync(vehicle);
        await SaveAsync(paper, service, note);

        await using var context = database.CreateContext();
        var queries = new VehicleQueries(context);
        var row = await queries.GetFleetVehicleAsync(vehicle.Id, clock, CancellationToken);
        var journal = await queries.GetJournalAsync(vehicle.Id, CancellationToken);

        row!.InstructorName.Should().NotBeNullOrEmpty();
        row.Aggregate.RepairReason.Should().Be("Clutch");
        row.Aggregate.MaintenanceRules.Should().ContainSingle().Which.NextKm.Should().Be(40_000);
        row.Papers.Should().ContainSingle().Which.Paper.Number.Should().Be("XXX 1");
        row.BookedStartsUtc.Should().BeEmpty();
        journal.Select(item => item.Entry.Comment).Should().Equal("Oil", "Scratch");
        journal[0].Entry.Cost!.Amount.Should().Be(4_500);
        journal[1].Entry.Cost.Should().BeNull();
        (await new VehicleRepository(context).GetInServiceAsync(CancellationToken))
            .Single(item => item.Id == vehicle.Id).MaintenanceRules.Should().ContainSingle();
    }

    [Fact]
    public async Task EndingPapers_LeavesOutOnesALaterPaperReplaces()
    {
        var today = new DateOnly(2031, 5, 1);
        var first = NewVehicle(NewPlate());
        var second = NewVehicle(NewPlate());
        await SaveAsync(first, second);
        VehiclePaper Insurance(Vehicle vehicle, DateOnly? until) =>
            VehiclePaper.Add(vehicle.Id, BuiltInListItems.Insurance.Id, new PaperContent(null, null, until, null)).Value;
        var ending = Insurance(first, today.AddDays(5));
        await SaveAsync(ending, Insurance(second, today.AddDays(5)), Insurance(second, today.AddDays(300)));

        await using var context = database.CreateContext();
        var papers = await new VehiclePaperRepository(context).GetEndingAsync(today.AddDays(30), CancellationToken);

        papers.Where(paper => paper.VehicleId == first.Id || paper.VehicleId == second.Id).Should().ContainSingle().Which.Id.Should().Be(ending.Id);
    }

    [Fact]
    public async Task Lists_CountTheUsesOfVehicleWorks()
    {
        var today = DateOnly.FromDateTime(FixedClock.Default.UtcNow);
        var vehicle = NewVehicle(NewPlate());
        vehicle.PlanMaintenance(BuiltInListItems.TimingBelt.Id, new MaintenanceInterval(60_000, null), today, 0, today);
        await SaveAsync(vehicle);

        await using var context = database.CreateContext();
        var works = await new ListItemQueries(context).GetItemsAsync(SchoolList.VehicleWorks, CancellationToken);
        var belt = works.Single(item => item.Item.Id == BuiltInListItems.TimingBelt.Id);

        belt.UsageCount.Should().BePositive();
        (await new ListItemRepository(context).CountUsesAsync(belt.Item, CancellationToken)).Should().Be(belt.UsageCount);
    }
}
