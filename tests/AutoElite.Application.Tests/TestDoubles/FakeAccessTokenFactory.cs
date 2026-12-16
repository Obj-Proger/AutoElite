using AutoElite.Application.Users.Authentication;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeAccessTokenFactory : IAccessTokenFactory
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    /// <summary>Gets the grants of the tokens created, in order.</summary>
    public List<AccessGrant> Grants { get; } = [];

    public IssuedToken Create(User user, IReadOnlyCollection<UserRole> roles, AccessGrant grant, DateTime utcNow)
    {
        Grants.Add(grant);

        return new IssuedToken($"access:{user.Id}:{string.Join(',', roles)}", utcNow + Lifetime);
    }
}
