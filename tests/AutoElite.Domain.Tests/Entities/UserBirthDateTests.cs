namespace AutoElite.Domain.Tests.Entities;

public class UserBirthDateTests
{
    private static readonly DateOnly _today = new(2026, 12, 17);

    private static User NewUser() =>
        User.Create(FullName.Create("Ivanov", "Ivan").Value, Email.Create("ivan@example.com").Value, null, null, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Value;

    [Fact]
    public void SetBirthDate_InRange_SetsAndTellsMinority()
    {
        var user = NewUser();

        user.SetBirthDate(new DateOnly(2008, 12, 18), _today).IsSuccess.Should().BeTrue();

        user.IsMinorOn(_today).Should().BeTrue();
        user.IsMinorOn(_today.AddDays(1)).Should().BeFalse();
    }

    [Fact]
    public void SetBirthDate_OutOfRange_Fails()
    {
        var user = NewUser();

        user.SetBirthDate(_today.AddDays(1), _today).Error.Should().Be(DomainErrors.User.BirthDateOutOfRange);
        user.SetBirthDate(_today.AddYears(-121), _today).Error.Should().Be(DomainErrors.User.BirthDateOutOfRange);
    }

    [Fact]
    public void IsMinorOn_UnknownBirthDate_IsFalse()
    {
        NewUser().IsMinorOn(_today).Should().BeFalse();
    }
}
