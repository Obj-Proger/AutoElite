namespace AutoElite.Domain.Tests.Entities;

public class PushDeviceTests
{
    private static readonly DateTime _now = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid _userId = new("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Register_KeepsTheInstallationForTheUser()
    {
        var device = PushDevice.Register(_userId, "installation-1", PushPlatform.Android, _now).Value;

        device.Id.Should().NotBeEmpty();
        device.UserId.Should().Be(_userId);
        device.InstallationId.Should().Be("installation-1");
        device.Platform.Should().Be(PushPlatform.Android);
        device.RegisteredAtUtc.Should().Be(_now);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_NoInstallation_ReturnsInstallationIdEmptyError(string? installationId)
    {
        PushDevice.Register(_userId, installationId, PushPlatform.Android, _now)
            .Error.Should().Be(DomainErrors.PushDevice.InstallationIdEmpty);
    }

    [Fact]
    public void Register_AnInstallationIdTooLong_ReturnsInstallationIdTooLongError()
    {
        var installationId = new string('a', PushDevice.MaxInstallationIdLength + 1);

        PushDevice.Register(_userId, installationId, PushPlatform.Android, _now)
            .Error.Should().Be(DomainErrors.PushDevice.InstallationIdTooLong);
    }

    [Fact]
    public void Register_NoUser_ReturnsUserIdEmptyError()
    {
        PushDevice.Register(Guid.Empty, "installation", PushPlatform.Android, _now).Error.Should().Be(DomainErrors.PushDevice.UserIdEmpty);
    }

    [Fact]
    public void Register_AnUnknownPlatform_ReturnsPlatformNotDefinedError()
    {
        PushDevice.Register(_userId, "installation", (PushPlatform)99, _now).Error.Should().Be(DomainErrors.PushDevice.PlatformNotDefined);
    }

    [Fact]
    public void Reassign_PassesTheDeviceToAnotherUser()
    {
        var device = PushDevice.Register(_userId, "installation", PushPlatform.Android, _now).Value;
        var other = Guid.NewGuid();

        device.Reassign(other, _now.AddDays(1)).IsSuccess.Should().BeTrue();

        device.UserId.Should().Be(other);
        device.RegisteredAtUtc.Should().Be(_now.AddDays(1));
    }

    [Fact]
    public void Reassign_NoUser_ReturnsUserIdEmptyError()
    {
        var device = PushDevice.Register(_userId, "installation", PushPlatform.Android, _now).Value;

        device.Reassign(Guid.Empty, _now).Error.Should().Be(DomainErrors.PushDevice.UserIdEmpty);
        device.UserId.Should().Be(_userId);
    }
}
