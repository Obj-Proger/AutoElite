namespace AutoElite.Application.SignatureAgreements.GetSignatureAgreement;

/// <summary>Reads the edition of the agreement on the electronic signature in force, and whether the user accepted it.</summary>
public sealed record GetSignatureAgreementQuery : IQuery<MySignatureAgreement>;
