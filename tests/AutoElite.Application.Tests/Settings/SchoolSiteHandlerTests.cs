using AutoElite.Application.Branches;
using AutoElite.Application.Settings;
using AutoElite.Application.Settings.GetPublicSchool;
using AutoElite.Application.Settings.UpdateSchoolProfile;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Settings;

public class SchoolSiteHandlerTests
{
    private readonly FakeSchoolSettingsRepository _settings = new();
    private readonly FakeBranchQueries _branches = new();
    private readonly FakeCourseQueries _courses = new();
    private readonly FakePrivacyPolicyRepository _policies = new();

    private Task<Result> Update(UpdateSchoolProfileCommand command) =>
        new UpdateSchoolProfileCommandHandler(new SchoolSettingsProvider(_settings))
            .Handle(command, TestContext.Current.CancellationToken);

    private Task<Result<PublicSchoolDetails>> GetPublic() =>
        new GetPublicSchoolQueryHandler(new SchoolSettingsProvider(_settings), _branches, _courses, _policies)
            .Handle(new GetPublicSchoolQuery(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task UpdateProfile_AppliesEveryValue()
    {
        var result = await Update(
            new UpdateSchoolProfileCommand("Drive", "We teach", "+79991234567", "Info@Example.com", "Asia/Yekaterinburg"));

        result.IsSuccess.Should().BeTrue();
        var settings = _settings.Settings!;
        settings.Name.Should().Be("Drive");
        settings.Description.Should().Be("We teach");
        settings.Phone!.Value.Should().Be("+79991234567");
        settings.Email!.Value.Should().Be("info@example.com");
        settings.TimeZoneId.Should().Be("Asia/Yekaterinburg");
    }

    [Fact]
    public async Task UpdateProfile_EmptyContacts_ClearsThem()
    {
        await Update(new UpdateSchoolProfileCommand("Drive", "We teach", "+79991234567", "info@example.com", "Europe/Moscow"));

        var result = await Update(new UpdateSchoolProfileCommand("Drive", null, " ", "", "Europe/Moscow"));

        result.IsSuccess.Should().BeTrue();
        _settings.Settings!.Description.Should().BeNull();
        _settings.Settings.Phone.Should().BeNull();
        _settings.Settings.Email.Should().BeNull();
    }

    [Fact]
    public async Task UpdateProfile_EmptyName_ReturnsNameEmpty()
    {
        var result = await Update(new UpdateSchoolProfileCommand(" ", null, null, null, "Europe/Moscow"));

        result.Error.Should().Be(DomainErrors.SchoolSettings.NameEmpty);
    }

    [Fact]
    public async Task UpdateProfile_UnknownTimeZone_ReturnsTimeZoneUnknownAndKeepsTheName()
    {
        var result = await Update(new UpdateSchoolProfileCommand("Drive", null, null, null, "Mars/Olympus"));

        result.Error.Should().Be(DomainErrors.SchoolSettings.TimeZoneUnknown);
        _settings.Settings!.Name.Should().Be(SchoolSettings.DefaultName);
    }

    [Fact]
    public void Validator_InvalidPhoneAndEmail_ReportsBoth()
    {
        var result = new UpdateSchoolProfileCommandValidator().Validate(new UpdateSchoolProfileCommand("Drive", null, "12", "mail", "Europe/Moscow"));

        result.Errors.Select(error => error.PropertyName).Should().BeEquivalentTo(["Phone", "Email"]);
    }

    [Fact]
    public async Task GetPublic_NothingSetUp_ReturnsTheDefaultNameWithoutPolicy()
    {
        var result = await GetPublic();

        result.Value.Name.Should().Be(SchoolSettings.DefaultName);
        result.Value.Branches.Should().BeEmpty();
        result.Value.Courses.Should().BeEmpty();
        result.Value.PrivacyPolicyVersion.Should().BeNull();
    }

    [Fact]
    public async Task GetPublic_ReturnsTheProfileActiveBranchesCoursesAndCurrentPolicy()
    {
        await Update(new UpdateSchoolProfileCommand("Drive", "We teach", "+79991234567", null, "Europe/Moscow"));
        var central = new BranchItem(Guid.CreateVersion7(), "Central", "Moscow", "Lenina 1", "+74950000100", "Europe/Moscow", true);
        _branches.Seed(central);
        _branches.Seed(new BranchItem(Guid.CreateVersion7(), "Closed", "Moscow", "Mira 2", null, "Europe/Moscow", false));
        var course = new PublicCourseItem(Guid.CreateVersion7(), "Category B", LicenseCategory.B, 45000m, "RUB", 134, 56, null);
        _courses.OnSite.Add(course);
        _policies.Publish();
        _policies.Publish("Second text");

        var details = (await GetPublic()).Value;

        details.Name.Should().Be("Drive");
        details.Description.Should().Be("We teach");
        details.Phone.Should().Be("+79991234567");
        details.Email.Should().BeNull();
        details.Branches.Should().ContainSingle().Which.Should().Be(
            new PublicBranchItem(central.Id, "Central", "Moscow", "Lenina 1", "+74950000100"));
        details.Courses.Should().Equal(course);
        details.PrivacyPolicyVersion.Should().Be(2);
    }
}
