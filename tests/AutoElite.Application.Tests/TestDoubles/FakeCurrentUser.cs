using AutoElite.Application.Common.Abstractions;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; init; }

    public Guid? BranchId { get; init; }

    public IReadOnlySet<UserRole> Roles { get; init; } = new HashSet<UserRole>();

    /// <inheritdoc />
    public Guid? SessionId { get; init; }

    /// <inheritdoc />
    public bool MustSetUpTwoFactor { get; init; }

    public IReadOnlySet<Guid> ZoneBranchIds { get; init; } = new HashSet<Guid>();

    public bool WorksInAllBranches { get; init; }

    public bool IsSystem { get; init; }

    public static FakeCurrentUser Anonymous() => new();

    public static FakeCurrentUser System() => new() { IsSystem = true };

    public static FakeCurrentUser SignedIn(params UserRole[] roles) =>
        new() { UserId = Guid.CreateVersion7(), Roles = roles.ToHashSet() };
}
