using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>Ready-made domain objects for handler tests.</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    public static FixedTimeProvider Clock() => new(new DateTimeOffset(Now));

    public static User NewUser(
        string email = "ivan@example.com",
        Guid? branchId = null,
        Language language = Language.Russian,
        string firstName = "Ivan")
    {
        var user = User.Create(FullName.Create("Ivanov", firstName).Value, Email.Create(email).Value, null, branchId, Now, language).Value;
        user.SetBirthDate(AdultBirthDate, DateOnly.FromDateTime(Now));
        return user;
    }

    /// <summary>The date of birth test users get: an adult, so contracts can be drawn up for them.</summary>
    public static readonly DateOnly AdultBirthDate = new(2000, 1, 1);

    public static Branch NewBranch(string name = "Central") =>
        Branch.Create(name, Address.Create("Yekaterinburg", "Lenina 1").Value, null, "Asia/Yekaterinburg").Value;

    /// <summary>Creates a fresh copy of a built-in list item, as the migration stores it.</summary>
    public static ListItem Item(BuiltInListItem builtIn) => ListItem.FromBuiltIn(builtIn);

    public static Course NewCourse(string name = "Category B") =>
        Course.Create(name, LicenseCategory.B, Money.Create(45000m, Currency.Create("RUB").Value).Value, 134, 56, null).Value;

    public static FakeCurrentUser Administrator() => FakeCurrentUser.SignedIn(UserRole.Administrator);

    public static FakeCurrentUser Manager(Guid? branchId) => new()
    {
        UserId = Guid.CreateVersion7(),
        BranchId = branchId,
        Roles = new HashSet<UserRole> { UserRole.Manager }
    };
}
