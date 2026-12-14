namespace AutoElite.Application.PrivacyPolicies.GetPrivacyPolicy;

/// <summary>Reads the current version of the privacy policy, without signing in, for the website to show it.</summary>
[AllowAnonymousRequest]
public sealed record GetPrivacyPolicyQuery : IQuery<PrivacyPolicyDetails>;
