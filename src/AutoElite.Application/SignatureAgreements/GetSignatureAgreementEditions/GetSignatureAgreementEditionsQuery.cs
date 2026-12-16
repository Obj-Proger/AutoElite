namespace AutoElite.Application.SignatureAgreements.GetSignatureAgreementEditions;

/// <summary>Reads every edition of the agreement with how many users accepted it, for the settings.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetSignatureAgreementEditionsQuery : IQuery<SignatureAgreementEditions>;
