namespace AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;

/// <summary>
/// Gives the standard text of the agreement with the name of the school, in the caller's language, for the school to
/// check, change and publish.
/// </summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetDefaultSignatureAgreementQuery : IQuery<string>;
