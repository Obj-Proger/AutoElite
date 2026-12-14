namespace AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;

/// <summary>
/// Publishes a new version of the privacy policy of the school. Earlier versions stay, so that every recorded consent
/// still refers to the text the person saw; the website forms ask for consent to the new version from now on.
/// </summary>
/// <param name="Text">The text of the policy, in plain text with blank lines between paragraphs.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record PublishPrivacyPolicyCommand(string? Text) : ICommand<int>;
