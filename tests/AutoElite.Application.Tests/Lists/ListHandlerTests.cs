using System.Globalization;
using AutoElite.Application.Lists;
using AutoElite.Application.Lists.AddListItem;
using AutoElite.Application.Lists.DeleteListItem;
using AutoElite.Application.Lists.GetListItems;
using AutoElite.Application.Lists.GetListOptions;
using AutoElite.Application.Lists.GetSchoolLists;
using AutoElite.Application.Lists.HideListItem;
using AutoElite.Application.Lists.RenameListItem;
using AutoElite.Application.Lists.ReorderListItems;
using AutoElite.Application.Lists.ShowListItem;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Lists;

public class ListHandlerTests
{
    private readonly FakeListItemRepository _lists = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Runs the action with the reader's language set to the culture, then restores it.</summary>
    private static async Task<T> InCulture<T>(string culture, Func<Task<T>> action)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return await action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private Task<Result<Guid>> Add(SchoolList list, string? name) =>
        new AddListItemCommandHandler(_lists).Handle(new AddListItemCommand(list, name), Ct);

    private Task<Result> Rename(SchoolList list, Guid itemId, string? name) =>
        new RenameListItemCommandHandler(_lists).Handle(new RenameListItemCommand(list, itemId, name), Ct);

    private Task<Result> Hide(SchoolList list, Guid itemId) =>
        new HideListItemCommandHandler(_lists).Handle(new HideListItemCommand(list, itemId), Ct);

    private Task<Result> Show(SchoolList list, Guid itemId) =>
        new ShowListItemCommandHandler(_lists).Handle(new ShowListItemCommand(list, itemId), Ct);

    private Task<Result> Delete(SchoolList list, Guid itemId) =>
        new DeleteListItemCommandHandler(_lists).Handle(new DeleteListItemCommand(list, itemId), Ct);

    private Task<Result> Reorder(SchoolList list, params Guid[] itemIds) =>
        new ReorderListItemsCommandHandler(_lists).Handle(new ReorderListItemsCommand(list, itemIds), Ct);

    private ListItem Item(Guid id) => _lists.Items.Single(item => item.Id == id);

    private IEnumerable<Guid> IdsInOrder(SchoolList list) =>
        _lists.Items.Where(item => item.List == list).OrderBy(item => item.SortOrder).Select(item => item.Id);

    [Fact]
    public async Task GetSchoolLists_BuiltInItems_CountsEveryList()
    {
        _lists.Of(BuiltInListItems.Advertising).Hide();
        await Add(SchoolList.LeadSources, "Exhibition");

        var result = await new GetSchoolListsQueryHandler(_lists).Handle(new GetSchoolListsQuery(), Ct);

        result.Value.Should().Equal(
            new SchoolListSummary(SchoolList.LeadSources, 7, 1, 1),
            new SchoolListSummary(SchoolList.LostReasons, 6, 0, 0),
            new SchoolListSummary(SchoolList.DrivingSkills, 6, 0, 0),
            new SchoolListSummary(SchoolList.VehiclePapers, 5, 0, 0),
            new SchoolListSummary(SchoolList.VehicleWorks, 7, 0, 0),
            new SchoolListSummary(SchoolList.StaffPapers, 4, 0, 0));
    }

    [Fact]
    public async Task GetListItems_RenamedBuiltInItem_ShowsBothNamesAndTheUses()
    {
        _lists.Of(BuiltInListItems.WalkIn).Rename("Came to the office");
        _lists.Uses[BuiltInListItems.WalkIn.Id] = 4;

        var result = await InCulture("ru", () =>
            new GetListItemsQueryHandler(_lists).Handle(new GetListItemsQuery(SchoolList.LeadSources), Ct));

        var walkIn = result.Value.Single(item => item.Id == BuiltInListItems.WalkIn.Id);
        walkIn.Should().Be(new ListItemDetails(
            BuiltInListItems.WalkIn.Id, "Came to the office", "Визит в офис", true, false, false, 4));
        result.Value.Single(item => item.Id == BuiltInListItems.Website.Id).IsSystem.Should().BeTrue();
    }

    [Fact]
    public async Task GetListItems_CustomItem_HasNoDefaultName()
    {
        var id = (await Add(SchoolList.LostReasons, "Moved away")).Value;

        var result = await new GetListItemsQueryHandler(_lists).Handle(new GetListItemsQuery(SchoolList.LostReasons), Ct);

        result.Value[^1].Should().Be(new ListItemDetails(id, "Moved away", null, false, false, false, 0));
    }

    [Fact]
    public async Task GetListOptions_TranslatesBuiltInNamesInTheListOrder()
    {
        _lists.Of(BuiltInListItems.NoAnswer).Hide();

        var result = await InCulture("en", () =>
            new GetListOptionsQueryHandler(_lists).Handle(new GetListOptionsQuery(SchoolList.LostReasons), Ct));

        result.Value.Should().Equal(
            new ListItemOption(BuiltInListItems.TooExpensive.Id, "Too expensive", false),
            new ListItemOption(BuiltInListItems.OtherSchool.Id, "Chose another school", false),
            new ListItemOption(BuiltInListItems.NoAnswer.Id, "Stopped answering", true),
            new ListItemOption(BuiltInListItems.ChangedMind.Id, "Changed their mind", false),
            new ListItemOption(BuiltInListItems.ScheduleMismatch.Id, "The schedule did not suit", false),
            new ListItemOption(BuiltInListItems.OtherReason.Id, "Other", false));
    }

    [Fact]
    public async Task Add_NewName_PlacesTheItemLast()
    {
        var result = await Add(SchoolList.LeadSources, " Exhibition ");

        var item = Item(result.Value);
        item.CustomName.Should().Be("Exhibition");
        item.IsBuiltIn.Should().BeFalse();
        IdsInOrder(SchoolList.LeadSources).Last().Should().Be(item.Id);
    }

    [Theory]
    [InlineData("Реклама")]
    [InlineData("advertising")]
    public async Task Add_NameOfABuiltInItemInAnyLanguage_ReturnsNameTaken(string name)
    {
        var result = await Add(SchoolList.LeadSources, name);

        result.Error.Should().Be(ApplicationErrors.Lists.NameTaken);
    }

    [Fact]
    public async Task Add_NameUsedInAnotherList_IsAllowed()
    {
        var result = await Add(SchoolList.LostReasons, "Advertising");

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Rename_BuiltInItem_KeepsItsCodeAndCanBeReset()
    {
        (await Rename(SchoolList.LeadSources, BuiltInListItems.SocialMedia.Id, "Instagram")).IsSuccess.Should().BeTrue();
        Item(BuiltInListItems.SocialMedia.Id).CustomName.Should().Be("Instagram");

        (await Rename(SchoolList.LeadSources, BuiltInListItems.SocialMedia.Id, null)).IsSuccess.Should().BeTrue();

        Item(BuiltInListItems.SocialMedia.Id).CustomName.Should().BeNull();
        Item(BuiltInListItems.SocialMedia.Id).Code.Should().Be(BuiltInListItems.SocialMedia.Code);
    }

    [Fact]
    public async Task Rename_ToItsOwnTranslatedName_IsAllowed()
    {
        var result = await Rename(SchoolList.LeadSources, BuiltInListItems.Referral.Id, "Рекомендация");

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Rename_ToTheNameOfAnotherItem_ReturnsNameTaken()
    {
        var result = await Rename(SchoolList.LeadSources, BuiltInListItems.Referral.Id, "Website");

        result.Error.Should().Be(ApplicationErrors.Lists.NameTaken);
    }

    [Fact]
    public async Task Rename_ItemOfAnotherList_ReturnsListItemNotFound()
    {
        var result = await Rename(SchoolList.LostReasons, BuiltInListItems.Referral.Id, "Friends");

        result.Error.Should().Be(ApplicationErrors.NotFound<ListItem>());
    }

    [Fact]
    public async Task HideAndShow_RegularItem_TogglesIt()
    {
        (await Hide(SchoolList.LostReasons, BuiltInListItems.ChangedMind.Id)).IsSuccess.Should().BeTrue();
        Item(BuiltInListItems.ChangedMind.Id).IsHidden.Should().BeTrue();

        (await Show(SchoolList.LostReasons, BuiltInListItems.ChangedMind.Id)).IsSuccess.Should().BeTrue();
        Item(BuiltInListItems.ChangedMind.Id).IsHidden.Should().BeFalse();
    }

    [Fact]
    public async Task Hide_SystemItem_ReturnsSystemItem()
    {
        var result = await Hide(SchoolList.LeadSources, BuiltInListItems.Website.Id);

        result.Error.Should().Be(DomainErrors.ListItem.SystemItem);
    }

    [Fact]
    public async Task Delete_UnusedItem_RemovesIt()
    {
        var result = await Delete(SchoolList.LeadSources, BuiltInListItems.Advertising.Id);

        result.IsSuccess.Should().BeTrue();
        _lists.Items.Should().NotContain(item => item.Id == BuiltInListItems.Advertising.Id);
    }

    [Fact]
    public async Task Delete_ItemInUse_ReturnsItemInUseAndKeepsIt()
    {
        _lists.Uses[BuiltInListItems.Advertising.Id] = 1;

        var result = await Delete(SchoolList.LeadSources, BuiltInListItems.Advertising.Id);

        result.Error.Should().Be(ApplicationErrors.Lists.ItemInUse);
        _lists.Items.Should().Contain(item => item.Id == BuiltInListItems.Advertising.Id);
    }

    [Fact]
    public async Task Delete_SystemItem_ReturnsSystemItem()
    {
        var result = await Delete(SchoolList.LeadSources, BuiltInListItems.Website.Id);

        result.Error.Should().Be(DomainErrors.ListItem.SystemItem);
    }

    [Fact]
    public async Task Reorder_EveryItem_NumbersThemInTheGivenOrder()
    {
        var order = IdsInOrder(SchoolList.LostReasons).Reverse().ToArray();

        var result = await Reorder(SchoolList.LostReasons, order);

        result.IsSuccess.Should().BeTrue();
        IdsInOrder(SchoolList.LostReasons).Should().Equal(order);
        _lists.Items.Where(item => item.List == SchoolList.LostReasons).Select(item => item.SortOrder).Should()
            .BeEquivalentTo([1, 2, 3, 4, 5, 6]);
    }

    [Fact]
    public async Task Reorder_MissingOrForeignItem_ReturnsOrderMismatch()
    {
        var order = IdsInOrder(SchoolList.LostReasons).ToList();
        order[0] = BuiltInListItems.Website.Id;

        (await Reorder(SchoolList.LostReasons, [.. order])).Error.Should().Be(ApplicationErrors.Lists.OrderMismatch);
        (await Reorder(SchoolList.LostReasons, [.. order.Skip(1)])).Error.Should().Be(ApplicationErrors.Lists.OrderMismatch);
    }

    [Fact]
    public void Validators_InvalidValues_ReportEach()
    {
        new AddListItemCommandValidator().Validate(new AddListItemCommand((SchoolList)99, new string('a', ListItem.MaxNameLength + 1)))
            .Errors.Select(failure => failure.ErrorCode).Should()
            .BeEquivalentTo([DomainErrors.ListItem.ListNotDefined.Code, DomainErrors.ListItem.NameTooLong.Code]);

        new AddListItemCommandValidator().Validate(new AddListItemCommand(SchoolList.LeadSources, " "))
            .Errors.Select(failure => failure.ErrorCode).Should().Equal(DomainErrors.ListItem.NameEmpty.Code);

        var id = Guid.CreateVersion7();
        new ReorderListItemsCommandValidator().Validate(new ReorderListItemsCommand(SchoolList.LeadSources, [id, id]))
            .Errors.Select(failure => failure.ErrorCode).Should().Equal(ApplicationErrors.Lists.OrderMismatch.Code);
    }

    [Fact]
    public void ListItemName_FormatsInTheRequestedCulture()
    {
        var name = ListItemName.Of(_lists.Of(BuiltInListItems.PhoneCall));

        name.In(CultureInfo.GetCultureInfo("ru")).Should().Be("Звонок");
        name.ToString(null, CultureInfo.GetCultureInfo("en")).Should().Be("Phone call");
        ListItemName.Of(ListItem.Create(SchoolList.LeadSources, "Fair", 9).Value).In(CultureInfo.InvariantCulture).Should().Be("Fair");
    }
}
