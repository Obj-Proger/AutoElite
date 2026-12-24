using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Places;
using AutoElite.Application.Places.CreatePlace;
using AutoElite.Application.Places.DeactivatePlace;
using AutoElite.Application.Places.GetPlace;
using AutoElite.Application.Places.GetPlaces;
using AutoElite.Application.Places.ReactivatePlace;
using AutoElite.Application.Places.UpdatePlace;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Places;

public class PlaceHandlerTests
{
    private readonly InMemoryRepository<Place> _places = new();
    private readonly InMemoryRepository<Branch> _branches = new();
    private readonly FakePlaceQueries _queries = new();

    private static FakeCurrentUser DrivingInstructor(Guid? branchId) => new()
    {
        UserId = Guid.CreateVersion7(),
        BranchId = branchId,
        Roles = new HashSet<UserRole> { UserRole.DrivingInstructor }
    };

    private Task<Result<Guid>> Create(Guid? branchId = null, string name = " Autodrome ") =>
        new CreatePlaceCommandHandler(_places, _branches).Handle(
            new CreatePlaceCommand(
                name, PlaceKind.TrainingGround, "Yekaterinburg", "Okruzhnaya 1", "https://yandex.ru/maps/-/abc", "Gate 2", branchId),
            TestContext.Current.CancellationToken);

    private Task<Result> Update(Guid placeId, Guid? branchId = null) =>
        new UpdatePlaceCommandHandler(_places, _branches).Handle(
            new UpdatePlaceCommand(
                placeId, "City start", PlaceKind.MeetingPoint, "Yekaterinburg", "Lenina 50", null, null, branchId),
            TestContext.Current.CancellationToken);

    private Place Seed(Guid? branchId = null)
    {
        var place = Place.Create(
            "Autodrome", PlaceKind.TrainingGround, Address.Create("Yekaterinburg", "Okruzhnaya 1").Value, null, null, branchId).Value;
        _places.Seed(place);

        return place;
    }

    private Branch SeedBranch(bool isActive = true)
    {
        var branch = TestData.NewBranch($"Branch {_branches.Items.Count}");
        if (!isActive)
            branch.Deactivate();

        _branches.Seed(branch);

        return branch;
    }

    private PlaceItem SeedItem(Guid? branchId = null)
    {
        var item = new PlaceItem(
            Guid.CreateVersion7(), "Autodrome", PlaceKind.TrainingGround, "Yekaterinburg", "Okruzhnaya 1", null, null, branchId, null, true,
            LessonsInMonth: 0);
        _queries.Seed(item);

        return item;
    }

    [Fact]
    public async Task Create_ValidDetails_AddsThePlaceInUse()
    {
        var branch = SeedBranch();

        var result = await Create(branch.Id);

        var place = _places.Items.Should().ContainSingle().Which;
        place.Id.Should().Be(result.Value);
        place.Name.Should().Be("Autodrome");
        place.Address.Should().Be(Address.Create("Yekaterinburg", "Okruzhnaya 1").Value);
        place.Description.Should().Be("Gate 2");
        place.BranchId.Should().Be(branch.Id);
        place.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Create_ClosedBranch_ReturnsBranchInactive()
    {
        var branch = SeedBranch(isActive: false);

        var result = await Create(branch.Id);

        result.Error.Should().Be(ApplicationErrors.Branch.Inactive);
        _places.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsNameEmpty()
    {
        var result = await Create(name: "  ");

        result.Error.Should().Be(DomainErrors.Place.NameEmpty);
    }

    [Fact]
    public async Task Update_NewDetails_AppliesThem()
    {
        var place = Seed();
        var branch = SeedBranch();

        var result = await Update(place.Id, branch.Id);

        result.IsSuccess.Should().BeTrue();
        place.Name.Should().Be("City start");
        place.Address.Street.Should().Be("Lenina 50");
        place.BranchId.Should().Be(branch.Id);
    }

    [Fact]
    public async Task Update_StaysInABranchThatHasClosed_Succeeds()
    {
        var branch = SeedBranch();
        var place = Seed(branch.Id);
        branch.Deactivate();

        var result = await Update(place.Id, branch.Id);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Update_MovesToAClosedBranch_ReturnsBranchInactive()
    {
        var place = Seed();
        var branch = SeedBranch(isActive: false);

        var result = await Update(place.Id, branch.Id);

        result.Error.Should().Be(ApplicationErrors.Branch.Inactive);
    }

    [Fact]
    public async Task Update_InactivePlace_ReturnsCannotModifyInactive()
    {
        var place = Seed();
        place.Deactivate();

        var result = await Update(place.Id);

        result.Error.Should().Be(DomainErrors.Place.CannotModifyInactive);
    }

    [Fact]
    public async Task Deactivate_ThenReactivate_ReturnsThePlaceToUse()
    {
        var place = Seed();

        var deactivated = await new DeactivatePlaceCommandHandler(_places)
            .Handle(new DeactivatePlaceCommand(place.Id), TestContext.Current.CancellationToken);
        var reactivated = await new ReactivatePlaceCommandHandler(_places)
            .Handle(new ReactivatePlaceCommand(place.Id), TestContext.Current.CancellationToken);

        deactivated.IsSuccess.Should().BeTrue();
        reactivated.IsSuccess.Should().BeTrue();
        place.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Deactivate_UnknownPlace_ReturnsPlaceNotFound()
    {
        var result = await new DeactivatePlaceCommandHandler(_places)
            .Handle(new DeactivatePlaceCommand(Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        result.Error.Should().Be(ApplicationErrors.NotFound<Place>());
    }

    [Fact]
    public async Task GetList_InstructorOfABranch_PassesTheFiltersWithTheBranchScope()
    {
        var branchId = Guid.CreateVersion7();

        await new GetPlacesQueryHandler(_queries, DrivingInstructor(branchId))
            .Handle(new GetPlacesQuery(branchId, true), TestContext.Current.CancellationToken);

        _queries.LastListCall.Should().Be(((Guid?)branchId, (bool?)true, DataScope.ForBranch(branchId)));
    }

    [Fact]
    public async Task GetList_InstructorAsksForAnotherBranch_ReturnsAnEmptyListWithoutReading()
    {
        SeedItem();

        var result = await new GetPlacesQueryHandler(_queries, DrivingInstructor(Guid.CreateVersion7()))
            .Handle(new GetPlacesQuery(Guid.CreateVersion7()), TestContext.Current.CancellationToken);

        result.Value.Should().BeEmpty();
        _queries.LastListCall.Should().BeNull();
    }

    [Fact]
    public async Task Get_PlaceOfAnotherBranch_ReturnsPlaceNotFound()
    {
        var item = SeedItem(Guid.CreateVersion7());

        var result = await new GetPlaceQueryHandler(_queries, DrivingInstructor(Guid.CreateVersion7()))
            .Handle(new GetPlaceQuery(item.Id), TestContext.Current.CancellationToken);

        result.Error.Should().Be(ApplicationErrors.NotFound<Place>());
    }

    [Fact]
    public async Task Get_SharedPlace_IsVisibleToAnInstructorOfAnyBranch()
    {
        var item = SeedItem();

        var result = await new GetPlaceQueryHandler(_queries, DrivingInstructor(Guid.CreateVersion7()))
            .Handle(new GetPlaceQuery(item.Id), TestContext.Current.CancellationToken);

        result.Value.Should().Be(item);
    }

    [Fact]
    public void CreateValidator_EmptyCityAndStreet_ReportsBoth()
    {
        var codes = new CreatePlaceCommandValidator()
            .Validate(new CreatePlaceCommand("Autodrome", PlaceKind.TrainingGround, " ", null))
            .Errors.Select(failure => failure.ErrorCode);

        codes.Should().Equal(DomainErrors.Address.CityEmpty.Code, DomainErrors.Address.StreetEmpty.Code);
    }
}
