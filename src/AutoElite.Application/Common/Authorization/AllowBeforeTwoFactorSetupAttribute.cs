namespace AutoElite.Application.Common.Authorization;

/// <summary>
/// Lets a user who must connect an authenticator app before anything else send the command or query: reading the own
/// profile and connecting the app. Every other request of such a user is refused with
/// <see cref="ApplicationErrors.Auth.TwoFactorSetupRequired"/> until the app is connected.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AllowBeforeTwoFactorSetupAttribute : Attribute;
