using AutoElite.Application.Users.Sessions;

namespace AutoElite.Application.Users.GetMySessions;

/// <summary>Lists the devices the signed-in user is signed in on: this one first, then the most recently active.</summary>
public sealed record GetMySessionsQuery : IQuery<IReadOnlyList<SessionDetails>>;
