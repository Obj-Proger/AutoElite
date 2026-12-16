namespace AutoElite.Domain.Tests.Entities;

public class SchoolSettingsSignInTests
{
    private static readonly Currency _rub = Currency.Create("RUB").Value;

    private static Result UpdateSignIn(
        SchoolSettings settings,
        UserRole[]? twoFactorRoles = null,
        int graceSignIns = 3,
        TimeSpan? trustedDeviceLifetime = null,
        int maxFailedSignIns = 5,
        TimeSpan? lockoutDuration = null,
        TimeSpan? sessionIdleLifetime = null,
        int retentionYears = 3) =>
        settings.UpdateSignIn(
            twoFactorRoles ?? [UserRole.Manager],
            graceSignIns,
            trustedDeviceLifetime ?? TimeSpan.FromDays(30),
            maxFailedSignIns,
            lockoutDuration ?? TimeSpan.FromMinutes(15),
            sessionIdleLifetime ?? TimeSpan.FromDays(30),
            retentionYears);

    [Fact]
    public void CreateDefault_AsksManagersForTheCodeAndClosesSignInAfterFiveFailures()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        settings.TwoFactorRoles.Should().Equal(UserRole.Manager);
        settings.TwoFactorGraceSignIns.Should().Be(3);
        settings.TrustedDeviceLifetime.Should().Be(TimeSpan.FromDays(30));
        settings.MaxFailedSignIns.Should().Be(5);
        settings.LockoutDuration.Should().Be(TimeSpan.FromMinutes(15));
        settings.SessionIdleLifetime.Should().Be(TimeSpan.FromDays(30));
        settings.AccessLogRetentionYears.Should().Be(3);
    }

    [Theory]
    [InlineData(new[] { UserRole.Administrator }, true)]
    [InlineData(new[] { UserRole.Manager }, true)]
    [InlineData(new[] { UserRole.Student, UserRole.Manager }, true)]
    [InlineData(new[] { UserRole.Student }, false)]
    [InlineData(new UserRole[0], false)]
    public void RequiresTwoFactor_TheAdministratorAndTheChosenRoles(UserRole[] roles, bool expected)
    {
        SchoolSettings.CreateDefault(_rub).RequiresTwoFactor(roles).Should().Be(expected);
    }

    [Fact]
    public void UpdateSignIn_ValidValues_ReplacesThemAndKeepsTheRolesInOrderWithoutTheAdministrator()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        var result = UpdateSignIn(
            settings,
            [UserRole.DrivingInstructor, UserRole.Administrator, UserRole.Manager, UserRole.Manager],
            graceSignIns: 0,
            trustedDeviceLifetime: TimeSpan.Zero,
            maxFailedSignIns: 3,
            lockoutDuration: TimeSpan.FromHours(1),
            sessionIdleLifetime: TimeSpan.FromDays(7),
            retentionYears: 5);

        result.IsSuccess.Should().BeTrue();
        settings.TwoFactorRoles.Should().Equal(UserRole.Manager, UserRole.DrivingInstructor);
        settings.TwoFactorGraceSignIns.Should().Be(0);
        settings.TrustedDeviceLifetime.Should().Be(TimeSpan.Zero);
        settings.MaxFailedSignIns.Should().Be(3);
        settings.LockoutDuration.Should().Be(TimeSpan.FromHours(1));
        settings.SessionIdleLifetime.Should().Be(TimeSpan.FromDays(7));
        settings.AccessLogRetentionYears.Should().Be(5);
        settings.RequiresTwoFactor([UserRole.Administrator]).Should().BeTrue();
    }

    [Fact]
    public void UpdateSignIn_InvalidValues_ReturnTheirErrorsAndChangeNothing()
    {
        var settings = SchoolSettings.CreateDefault(_rub);

        UpdateSignIn(settings, [(UserRole)99]).Error.Should().Be(DomainErrors.SchoolSettings.TwoFactorRoleNotDefined);
        UpdateSignIn(settings, graceSignIns: -1).Error.Should().Be(DomainErrors.SchoolSettings.GraceSignInsOutOfRange);
        UpdateSignIn(settings, graceSignIns: 11).Error.Should().Be(DomainErrors.SchoolSettings.GraceSignInsOutOfRange);
        UpdateSignIn(settings, trustedDeviceLifetime: TimeSpan.FromDays(91)).Error
            .Should().Be(DomainErrors.SchoolSettings.TrustedDeviceLifetimeOutOfRange);
        UpdateSignIn(settings, trustedDeviceLifetime: TimeSpan.FromDays(-1)).Error
            .Should().Be(DomainErrors.SchoolSettings.TrustedDeviceLifetimeOutOfRange);
        UpdateSignIn(settings, maxFailedSignIns: 2).Error.Should().Be(DomainErrors.SchoolSettings.MaxFailedSignInsOutOfRange);
        UpdateSignIn(settings, maxFailedSignIns: 21).Error.Should().Be(DomainErrors.SchoolSettings.MaxFailedSignInsOutOfRange);
        UpdateSignIn(settings, lockoutDuration: TimeSpan.FromSeconds(30)).Error
            .Should().Be(DomainErrors.SchoolSettings.LockoutDurationOutOfRange);
        UpdateSignIn(settings, lockoutDuration: TimeSpan.FromHours(25)).Error
            .Should().Be(DomainErrors.SchoolSettings.LockoutDurationOutOfRange);
        UpdateSignIn(settings, sessionIdleLifetime: TimeSpan.FromHours(12)).Error
            .Should().Be(DomainErrors.SchoolSettings.SessionIdleLifetimeOutOfRange);
        UpdateSignIn(settings, sessionIdleLifetime: TimeSpan.FromDays(91)).Error
            .Should().Be(DomainErrors.SchoolSettings.SessionIdleLifetimeOutOfRange);
        UpdateSignIn(settings, retentionYears: 0).Error.Should().Be(DomainErrors.SchoolSettings.AccessLogRetentionOutOfRange);
        UpdateSignIn(settings, retentionYears: 11).Error.Should().Be(DomainErrors.SchoolSettings.AccessLogRetentionOutOfRange);

        settings.TwoFactorRoles.Should().Equal(UserRole.Manager);
        settings.MaxFailedSignIns.Should().Be(SchoolSettings.DefaultMaxFailedSignIns);
    }
}
