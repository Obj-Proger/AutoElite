namespace AutoElite.Domain.Tests.Entities;

public class ListItemTests
{
    [Fact]
    public void Create_ValidName_AddsAnItemOfTheSchool()
    {
        var item = ListItem.Create(SchoolList.LeadSources, "  Billboard  ", 8).Value;

        item.Id.Should().NotBeEmpty();
        item.List.Should().Be(SchoolList.LeadSources);
        item.CustomName.Should().Be("Billboard");
        item.Code.Should().BeNull();
        item.IsBuiltIn.Should().BeFalse();
        item.IsSystem.Should().BeFalse();
        item.IsHidden.Should().BeFalse();
        item.SortOrder.Should().Be(8);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Create_EmptyName_ReturnsNameEmptyError(string? name)
    {
        ListItem.Create(SchoolList.LeadSources, name, 1).Error.Should().Be(DomainErrors.ListItem.NameEmpty);
    }

    [Fact]
    public void Create_NameTooLong_ReturnsNameTooLongError()
    {
        ListItem.Create(SchoolList.LeadSources, new string('a', 101), 1).Error.Should().Be(DomainErrors.ListItem.NameTooLong);
    }

    [Fact]
    public void Create_UndefinedList_ReturnsListNotDefinedError()
    {
        ListItem.Create((SchoolList)99, "Billboard", 1).Error.Should().Be(DomainErrors.ListItem.ListNotDefined);
    }

    [Fact]
    public void FromBuiltIn_KeepsTheFixedIdentifierAndTheCode()
    {
        var item = ListItem.FromBuiltIn(BuiltInListItems.Website);

        item.Id.Should().Be(BuiltInListItems.Website.Id);
        item.Code.Should().Be("Website");
        item.CustomName.Should().BeNull();
        item.IsBuiltIn.Should().BeTrue();
        item.IsSystem.Should().BeTrue();
    }

    [Fact]
    public void BuiltInItems_HaveUniqueIdentifiersAndCodesWithinTheirLists()
    {
        BuiltInListItems.All.Select(item => item.Id).Should().OnlyHaveUniqueItems();
        BuiltInListItems.All.Select(item => (item.List, item.Code)).Should().OnlyHaveUniqueItems();
        BuiltInListItems.All.Where(item => item.IsSystem)
            .Should().Equal(BuiltInListItems.Website, BuiltInListItems.Insurance, BuiltInListItems.DrivingLicence);
    }

    [Fact]
    public void Rename_BuiltInItemWithoutAName_ReturnsToTheTranslatedName()
    {
        var item = ListItem.FromBuiltIn(BuiltInListItems.Referral);
        item.Rename("Friends");

        var result = item.Rename("  ");

        result.IsSuccess.Should().BeTrue();
        item.CustomName.Should().BeNull();
    }

    [Fact]
    public void Rename_ItemOfTheSchoolWithoutAName_ReturnsNameEmptyError()
    {
        var item = ListItem.Create(SchoolList.LostReasons, "Moved away", 6).Value;

        item.Rename(null).Error.Should().Be(DomainErrors.ListItem.NameEmpty);
        item.CustomName.Should().Be("Moved away");
    }

    [Fact]
    public void Hide_SystemItem_ReturnsSystemItemError()
    {
        var item = ListItem.FromBuiltIn(BuiltInListItems.Website);

        item.Hide().Error.Should().Be(DomainErrors.ListItem.SystemItem);
        item.IsHidden.Should().BeFalse();
    }

    [Fact]
    public void HideAndShow_ChangeWhetherTheItemIsOffered()
    {
        var item = ListItem.FromBuiltIn(BuiltInListItems.Advertising);

        item.Hide().IsSuccess.Should().BeTrue();
        item.IsHidden.Should().BeTrue();
        item.Show();
        item.IsHidden.Should().BeFalse();
    }

    [Fact]
    public void MoveTo_ChangesThePosition()
    {
        var item = ListItem.FromBuiltIn(BuiltInListItems.Advertising);

        item.MoveTo(2);

        item.SortOrder.Should().Be(2);
    }
}
