namespace AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;

/// <summary>
/// Publishes a new edition of the agreement on the electronic signature. Earlier editions stay, and documents signed
/// under them stay signed; every user accepts the new edition at the next sign-in.
/// </summary>
/// <param name="Text">The text, in plain text with blank lines between paragraphs.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record PublishSignatureAgreementCommand(string? Text) : ICommand<int>;
